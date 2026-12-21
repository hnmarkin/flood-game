using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    [TestFixture]
    public sealed class Dev_PreparationDecisionWindowTests
    {
        private static readonly DateTime Start = new DateTime(2030, 1, 28);
        internal static Dev_PreparationSchedule OneTurnSchedule { get; } = new Dev_PreparationSchedule(Start, Start, 1);

        [TestCase(10, 3, 3, 6)]
        [TestCase(1, 3, 0, 0)]
        public void CalendarDistributesWholeDaysAndReachesAuthoredEnd(int days, int turns, int first, int second)
        {
            var game = StartScenario(new Dev_PreparationSchedule(Start, Start.AddDays(days), turns));
            Assert.That(game.GetPreparationTime().Value.Date, Is.EqualTo(Start));
            Assert.That(game.GetPreparationTime().Value.CurrentTurn, Is.EqualTo(1));
            Assert.That(game.GetPreparationTime().Value.TotalTurns, Is.EqualTo(turns));
            Assert.That(game.TryBeginCrisis().Succeeded, Is.False);

            var dates = new List<DateTime>();
            game.OnPreparationTurnAdvanced += time => dates.Add(time.Date);
            for (int turn = 1; turn <= turns; turn++)
            {
                Assert.That(game.TryAdvancePreparationTurn(turn).Succeeded, Is.True);
                Assert.That(game.TryAdvancePreparationTurn(turn).Succeeded, Is.False);
            }

            Assert.That(dates, Is.EqualTo(new[] { Start.AddDays(first), Start.AddDays(second), Start.AddDays(days) }));
            Assert.That(game.GetPreparationTime().Value.CompletedTurns, Is.EqualTo(turns));
            Assert.That(game.GetPreparationTime().Value.CurrentTurn, Is.EqualTo(turns));
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(game.GetGamePhase(), Is.EqualTo(GamePhase.Crisis));
        }

        [TestCase(0, 1, false)]
        [TestCase(-1, 1, true)]
        [TestCase(0, 0, true)]
        public void InvalidCalendarFailsBeforeInitializers(int days, int turns, bool startProvided)
        {
            var initializer = new ScenarioWorkInitializer(null);
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(preparationActions: initializer));
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            var schedule = new Dev_PreparationSchedule(startProvided ? Start : (DateTime?)null, Start.AddDays(days), turns);
            Assert.That(game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("test", schedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).FailureCode,
                Is.EqualTo(GameStateFailureCode.InvalidScenario));
            Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
            Assert.That(game.GetPreparationTime(), Is.Null);
        }

        [Test]
        public void TurnWorkRunsInDueOrderWithInitializationCancellationAndRunReset()
        {
            var calls = new List<string>();
            GameStateResult Record(string id)
            {
                calls.Add(id);
                return GameStateResult.Success();
            }

            var initializer = new ScenarioWorkInitializer(() => Record("authored"));
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(preparationActions: initializer));
            var schedule = new Dev_PreparationSchedule(Start, Start.AddDays(10), 3);
            StartScenario(schedule, game);
            Assert.That(initializer.Context.TrySchedulePreparationWork("late", 1, () => Record("late")).Succeeded, Is.False);
            Assert.That(game.TrySchedulePreparationWork("later", 2, () => Record("later")).Succeeded, Is.True);
            Assert.That(game.TrySchedulePreparationWork("cancel", 1, () => Record("cancel")).Succeeded, Is.True);
            Assert.That(game.TryCancelPreparationWork("cancel").Succeeded, Is.True);
            Assert.That(game.TrySchedulePreparationWork("same turn", 1, () => Record("same turn")).Succeeded, Is.True);
            Assert.That(game.TrySchedulePreparationWork("later", 1, () => Record("duplicate")).Succeeded, Is.False);
            Assert.That(game.TrySchedulePreparationWork("out of range", 4, () => Record("invalid")).Succeeded, Is.False);

            Assert.That(game.TryPause().Succeeded, Is.True);
            Assert.That(game.TryAdvancePreparationTurn(1).Succeeded, Is.False);
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(game.TryResume().Succeeded, Is.True);
            Assert.That(game.TryAdvancePreparationTurn(1).Succeeded, Is.True);
            Assert.That(game.TryCancelPreparationWork("authored").Succeeded, Is.False);
            Assert.That(calls, Is.EqualTo(new[] { "authored", "same turn" }));
            Assert.That(game.TryAdvancePreparationTurn(2).Succeeded, Is.True);
            Assert.That(calls, Is.EqualTo(new[] { "authored", "same turn", "later" }));

            Assert.That(game.TrySchedulePreparationWork("abandoned", 3, () => Record("abandoned")).Succeeded, Is.True);
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Assert.That(game.GetPreparationTime(), Is.Null);
            StartScenario(schedule, game);
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.EqualTo(1));
            Assert.That(game.TryAdvancePreparationTurn(1).Succeeded, Is.True);
            Assert.That(game.TryAdvancePreparationTurn(2).Succeeded, Is.True);
            Assert.That(game.TryAdvancePreparationTurn(3).Succeeded, Is.True);
            Assert.That(calls, Is.EqualTo(new[] { "authored", "same turn", "later", "authored" }));
        }

        private static Dev_GameStateController StartScenario(Dev_PreparationSchedule schedule,
            Dev_GameStateController game = null)
        {
            game ??= new Dev_GameStateController();
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("test", schedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded,
                Is.True);
            return game;
        }

        private sealed class ScenarioWorkInitializer : IDevScenarioInitializer
        {
            private readonly Func<GameStateResult> _complete;

            internal ScenarioWorkInitializer(Func<GameStateResult> complete)
            {
                _complete = complete;
            }

            public string Name => "Scenario work";
            internal Dev_ScenarioInitializationContext Context { get; private set; }

            public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
            {
                if (_complete == null)
                    throw new AssertionException("Initializer ran.");
                Context = context;
                return context.TrySchedulePreparationWork("authored", 1, _complete);
            }

            public GameStateResult Teardown() => GameStateResult.Success();
        }
    }
}
