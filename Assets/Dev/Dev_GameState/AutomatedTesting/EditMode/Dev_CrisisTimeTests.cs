using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    public sealed class Dev_CrisisTimeTests
    {
        [Test]
        public void CrisisWaitsForAcknowledgementAndExpiresAtTheConfiguredTime()
        {
            var game = new Dev_GameStateController();
            StartScenario(game, new Dev_CrisisSchedule(new TimeSpan(23, 0, 0), 2, 4));
            Assert.That(game.GetCrisisDurationHours(), Is.EqualTo(2));
            Assert.That(game.GetCrisisTime(), Is.Null);

            var events = new List<string>();
            game.OnCrisisPresentationRequested += _ => events.Add("announcement");
            game.OnCrisisTimeAdvanced += advance =>
            {
                events.Add("advance");
                Assert.That(advance.Current.ClockTime, Is.EqualTo(TimeSpan.FromHours(1)));
                Assert.That(advance.DeltaHours, Is.EqualTo(2));
            };
            game.OnGamePhaseChanged += change =>
            {
                if (change.Current == GamePhase.Scoring)
                {
                    events.Add("scoring");
                    Assert.That(game.GetToolState(), Is.EqualTo(ToolState.Normal));
                    Assert.That(game.IsCrisisTimeAdvancing(), Is.False);
                }
            };
            game.OnCrisisDurationElapsed += _ => events.Add("elapsed");

            EnterCrisis(game);
            Assert.That(game.IsCrisisAwaitingAcknowledgement(), Is.True);
            Assert.That(game.IsCrisisTimeAdvancing(), Is.False);
            Assert.That(game.TryAdvanceCrisisTime(8).Succeeded, Is.False);
            Assert.That(game.GetCrisisTime().Value.ClockTime, Is.EqualTo(TimeSpan.FromHours(23)));
            Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.False);
            Assert.That(game.IsCrisisTimeAdvancing(), Is.True);
            Assert.That(game.TrySetToolState(ToolState.Placement, "barrier").Succeeded, Is.True);
            Assert.That(game.TryAdvanceCrisisTime(60).Succeeded, Is.True);
            Assert.That(game.TryAdvanceCrisisTime(60).Succeeded, Is.False);

            Assert.That(game.GetGamePhase(), Is.EqualTo(GamePhase.Scoring));
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(2));
            Assert.That(events, Is.EqualTo(new[] { "announcement", "scoring", "advance", "elapsed" }));
        }

        [TestCase(null, 24, 1, 1)]
        [TestCase(-1, 24, 1, 1)]
        [TestCase(24, 24, 1, 1)]
        [TestCase(0, 0, 1, 1)]
        [TestCase(0, double.NaN, 1, 1)]
        [TestCase(0, 24, -1, 1)]
        [TestCase(0, 24, double.PositiveInfinity, 1)]
        [TestCase(0, 24, 1, 0)]
        [TestCase(0, 24, 1, double.NaN)]
        public void InvalidCrisisScheduleIsRejectedBeforeInitialization(int? startHour, double duration,
            double realSecondsPerHour, double waterSecondsPerHour)
        {
            var initializer = new InitializationCounter();
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(preparationActions: initializer));
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            var start = startHour.HasValue ? TimeSpan.FromHours(startHour.Value) : (TimeSpan?)null;
            var schedule = new Dev_CrisisSchedule(start, duration, realSecondsPerHour, waterSecondsPerHour);

            var result = game.TryBeginScenarioInitialization(CreateScenario(schedule));

            Assert.That(result.FailureCode, Is.EqualTo(GameStateFailureCode.InvalidScenario));
            Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
            Assert.That(initializer.Calls, Is.Zero);
            Assert.That(game.GetCrisisDurationHours(), Is.Null);
            Assert.That(game.GetCrisisTime(), Is.Null);
        }

        [Test]
        public void PacingChangesApplyToTheNextTickAndPauseDoesNotAccumulateTime()
        {
            var modifiers = new Dev_ModifierController();
            var definitions = Array.ConvertAll((Dev_ModifierKey[])Enum.GetValues(typeof(Dev_ModifierKey)), key =>
                new Dev_ModifierDefinition(key, key.ToString(), Dev_ModifierCategory.Scenario, 0, 100, 1,
                    Dev_ModifierComposition.Multiplicative));
            var initializer = new Dev_ModifierInitializer(modifiers, _ =>
                new Dev_ModifierScenarioValues(definitions, new Dictionary<Dev_ModifierKey, float>()));
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(modifiers: initializer));
            StartScenario(game, new Dev_CrisisSchedule(TimeSpan.Zero, 24, 4, 3));
            EnterCrisis(game);
            Assert.That(game.TryPause().Succeeded, Is.True);
            Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.False);
            Assert.That(game.IsCrisisAwaitingAcknowledgement(), Is.True);
            Assert.That(game.TryResume().Succeeded, Is.True);
            Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            var advances = new List<Dev_CrisisTimeAdvance>();
            game.OnCrisisTimeAdvanced += advances.Add;
            Assert.That(game.TryAdvanceCrisisTime(float.NaN).Succeeded, Is.False);
            Assert.That(game.TryAdvanceCrisisTime(4).Succeeded, Is.True);

            Assert.That(game.TryPause().Succeeded, Is.True);
            Assert.That(game.IsCrisisTimeAdvancing(), Is.False);
            Assert.That(game.TryAdvanceCrisisTime(1000).Succeeded, Is.False);
            Assert.That(modifiers.TrySetModifierContributions("storm", new[]
            {
                new Dev_ModifierContribution(Dev_ModifierKey.EventPacing, 2)
            }).Succeeded, Is.True);
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(1));
            Assert.That(game.TryResume().Succeeded, Is.True);
            Assert.That(game.TryAdvanceCrisisTime(4).Succeeded, Is.True);

            Assert.That(advances.Count, Is.EqualTo(2));
            Assert.That(advances[0].WaterSimulationSeconds, Is.EqualTo(3));
            Assert.That(advances[1].WaterSimulationSeconds, Is.EqualTo(6));
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(3));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Assert.That(game.GetCrisisTime(), Is.Null);
            StartScenario(game, new Dev_CrisisSchedule(TimeSpan.FromHours(4), 1, 1));
            EnterCrisis(game);
            Assert.That(game.GetCrisisTime().Value.ClockTime, Is.EqualTo(TimeSpan.FromHours(4)));
            Assert.That(game.IsCrisisAwaitingAcknowledgement(), Is.True);
        }

        private static void StartScenario(Dev_GameStateController game, Dev_CrisisSchedule crisis)
        {
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            var result = game.TryBeginScenarioInitialization(CreateScenario(crisis));
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        private static Dev_ScenarioConfiguration CreateScenario(Dev_CrisisSchedule crisis)
        {
            var date = new DateTime(2030, 1, 1);
            return new Dev_ScenarioConfiguration("crisis", new Dev_PreparationSchedule(date, date, 1), crisis);
        }

        private static void EnterCrisis(Dev_GameStateController game)
        {
            Assert.That(game.TryAdvancePreparationTurn(game.GetOpenPreparationDecisionWindow().Value).Succeeded,
                Is.True);
        }

        private sealed class InitializationCounter : IDevScenarioInitializer
        {
            public int Calls { get; private set; }
            public string Name => "Preparation";
            public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
            {
                Calls++;
                return GameStateResult.Success();
            }

            public GameStateResult Teardown() => GameStateResult.Success();
        }
    }
}
