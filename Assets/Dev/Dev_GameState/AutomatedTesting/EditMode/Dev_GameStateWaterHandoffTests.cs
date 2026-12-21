using System.Collections.Generic;
using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    [TestFixture]
    public sealed class Dev_GameStateWaterHandoffTests
    {
        [Test]
        public void FailedWaterHandoffRetriesWithoutReplayingCompletedWork()
        {
            var water = new RecordingWaterAdapter { FailPreparation = true };
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(water: water));
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("scenario",
                new Dev_PreparationSchedule(new System.DateTime(2030, 1, 1), new System.DateTime(2030, 1, 11), 3), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)))
                .Succeeded, Is.True);
            int window = game.GetOpenPreparationDecisionWindow().Value;
            water.Calls.Clear();
            game.OnPreparationTurnAdvanced += time =>
            {
                Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
                Assert.That(time.Date, Is.EqualTo(new System.DateTime(2030, 1, 4)));
                water.Calls.Add("Publish");
            };
            Assert.That(game.TrySchedulePreparationWork("barrier", 1, () =>
            {
                Assert.That(game.TryPause().Succeeded, Is.False);
                water.Calls.Add("Commit barrier");
                return GameStateResult.Success(true);
            }).Succeeded, Is.True);

            Assert.That(game.TryAdvancePreparationTurn(window).Succeeded, Is.False);
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(game.GetPreparationTime().Value.CompletedTurns, Is.Zero);
            Assert.That(game.TryAdvancePreparationTurn(window).Succeeded, Is.False);

            water.FailPreparation = false;
            Assert.That(game.TryRetryPreparationTurn(window).Succeeded, Is.True);
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.EqualTo(window + 1));
            Assert.That(water.Calls, Is.EqualTo(new[]
            {
                "Commit barrier", "NotifyCompletedPreparationTurn:1", "NotifyCompletedPreparationTurn:1", "Publish"
            }));
        }

        [Test]
        public void FailedItemHoldsWaterAndRetryResumesAtThatItem()
        {
            var water = new RecordingWaterAdapter();
            var game = StartScenario(water);
            var calls = new List<string>();
            bool fail = true;
            GameStateResult Schedule(string id) => game.TrySchedulePreparationWork(id, 1, () =>
            {
                calls.Add(id);
                return id == "second" && fail
                    ? GameStateResult.Failure(GameStateFailureCode.InvalidArgument, "Barrier rejected.")
                    : GameStateResult.Success(true);
            });
            Assert.That(Schedule("first").Succeeded, Is.True);
            Assert.That(Schedule("second").Succeeded, Is.True);
            Assert.That(Schedule("third").Succeeded, Is.True);
            int window = game.GetOpenPreparationDecisionWindow().Value;

            GameStateResult failed = game.TryAdvancePreparationTurn(window);
            Assert.That(failed.FailureCode, Is.EqualTo(GameStateFailureCode.PreparationWorkFailed));
            Assert.That(failed.Message, Does.Contain("second").And.Contain("Barrier rejected."));
            Assert.That(calls, Is.EqualTo(new[] { "first", "second" }));
            Assert.That(water.Calls, Is.Empty);
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(game.GetPreparationTime().Value.CompletedTurns, Is.Zero);
            Assert.That(game.TryCancelPreparationWork("second").Succeeded, Is.False);
            Assert.That(game.TryRetryPreparationTurn(window + 1).Changed, Is.False);

            fail = false;
            Assert.That(game.TryRetryPreparationTurn(window).Succeeded, Is.True);
            Assert.That(calls, Is.EqualTo(new[] { "first", "second", "second", "third" }));
            Assert.That(water.Calls, Is.EqualTo(new[] { "NotifyCompletedPreparationTurn:1", "NotifyGamePhaseChanged:Crisis" }));
        }

        [Test]
        public void FinalTurnPublishesBeforeCrisisAndOnlyTheTransitionCanBeRetried()
        {
            var water = new RecordingWaterAdapter { FailCrisis = true };
            var game = StartScenario(water);
            game.OnPreparationTurnAdvanced += _ =>
            {
                Assert.That(game.GetGamePhase(), Is.EqualTo(GamePhase.Preparation));
                Assert.That(game.TryRetryPreparationTurn(1).Succeeded, Is.False);
                water.Calls.Add("Publish");
            };
            int window = game.GetOpenPreparationDecisionWindow().Value;
            GameStateResult failed = game.TryAdvancePreparationTurn(window);
            Assert.That(failed.Succeeded, Is.False);
            Assert.That(failed.Changed, Is.True);
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(game.GetPreparationTime().Value.CompletedTurns, Is.EqualTo(1));
            Assert.That(game.TryRetryPreparationTurn(window).Succeeded, Is.False);

            water.FailCrisis = false;
            Assert.That(game.TryBeginCrisis().Succeeded, Is.True);
            Assert.That(water.Calls, Is.EqualTo(new[]
            {
                "NotifyCompletedPreparationTurn:1", "Publish",
                "NotifyGamePhaseChanged:Crisis", "NotifyGamePhaseChanged:Crisis"
            }));
        }

        [Test]
        public void WaterAdapter_ReceivesLifecycleAndCrisisTimeCallsInOrder()
        {
            RecordingWaterAdapter water = new RecordingWaterAdapter();
            Dev_GameStateController controller = new Dev_GameStateController(
                new Dev_ScenarioInitializerSet(water: water));

            Assert.That(controller.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(
                controller.TryBeginScenarioInitialization(
                    new Dev_ScenarioConfiguration("scenario", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded,
                Is.True);
            Assert.That(controller.TryAdvancePreparationTurn(controller.GetOpenPreparationDecisionWindow().Value).Succeeded, Is.True);
            Assert.That(water.Calls, Does.Not.Contain("NotifyCrisisTimeStarted"));
            int callsBeforeExpiry = water.Calls.Count;
            Assert.That(controller.TryAdvanceCrisisTime(24f).FailureCode,
                Is.EqualTo(GameStateFailureCode.InvalidTransition));
            Assert.That(water.Calls.Count, Is.EqualTo(callsBeforeExpiry));
            Assert.That(controller.IsCrisisAwaitingAcknowledgement(), Is.True);
            Assert.That(controller.GetGamePhase(), Is.EqualTo(GamePhase.Crisis));

            Assert.That(controller.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            Assert.That(controller.TryAdvanceCrisisTime(24f).Succeeded, Is.True);

            Assert.That(water.Calls, Is.EqualTo(new[]
            {
                "NotifyGameFlowChanged:CampaignSelect",
                "NotifyGameFlowChanged:Loading",
                "NotifyNewRun",
                "Initialize",
                "NotifyGameFlowChanged:Gameplay",
                "NotifyCompletedPreparationTurn:1",
                "NotifyGamePhaseChanged:Crisis",
                "NotifyCrisisTimeStarted",
                "NotifyCrisisTimeAdvanced:24",
                "NotifyCrisisTimeStopped",
                "NotifyGamePhaseChanged:Scoring"
            }));
        }

        private static Dev_GameStateController StartScenario(RecordingWaterAdapter water)
        {
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(water: water));
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("scenario",
                Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded, Is.True);
            water.Calls.Clear();
            return game;
        }

        [Test]
        public void RejectedWaterAdvanceLeavesClockUntouchedAndShutdownFailureCannotDelayScoring()
        {
            var water = new RecordingWaterAdapter { FailCrisisAdvance = true };
            var game = StartScenario(water);
            Assert.That(game.TryAdvancePreparationTurn(game.GetOpenPreparationDecisionWindow().Value).Succeeded, Is.True);
            Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            int advances = 0;
            int expiries = 0;
            game.OnCrisisTimeAdvanced += _ => advances++;
            game.OnCrisisDurationElapsed += _ => expiries++;

            var rejected = game.TryAdvanceCrisisTime(24);
            Assert.That(rejected.FailureCode, Is.EqualTo(GameStateFailureCode.WaterAdapterFailed));
            Assert.That(rejected.Changed, Is.False);
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.Zero);
            Assert.That(advances, Is.Zero);
            Assert.That(expiries, Is.Zero);

            water.FailCrisisAdvance = false;
            water.FailCrisisStop = true;
            var elapsed = game.TryAdvanceCrisisTime(24);
            Assert.That(elapsed.FailureCode, Is.EqualTo(GameStateFailureCode.WaterAdapterFailed));
            Assert.That(elapsed.Changed, Is.True);
            Assert.That(game.GetGamePhase(), Is.EqualTo(GamePhase.Scoring));
            Assert.That(water.Calls, Does.Contain("NotifyGamePhaseChanged:Scoring"));
            Assert.That(game.TryAdvanceCrisisTime(24).Succeeded, Is.False);
            Assert.That(advances, Is.EqualTo(1));
            Assert.That(expiries, Is.EqualTo(1));
        }

        private sealed class RecordingWaterAdapter : IDevGameStateWaterAdapter
        {
            public List<string> Calls { get; } = new List<string>();
            public bool FailPreparation { get; set; }
            public bool FailCrisis { get; set; }
            public bool FailCrisisAdvance { get; set; }
            public bool FailCrisisStop { get; set; }

            public string Name => "Water";

            public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
            {
                Calls.Add("Initialize");
                return GameStateResult.Success();
            }

            public GameStateResult Teardown()
            {
                Calls.Add("Teardown");
                return GameStateResult.Success();
            }

            public GameStateResult NotifyNewRun()
            {
                Calls.Add("NotifyNewRun");
                return GameStateResult.Success();
            }

            public GameStateResult NotifyGameFlowChanged(GameFlow gameFlow)
            {
                Calls.Add("NotifyGameFlowChanged:" + gameFlow);
                return GameStateResult.Success();
            }

            public GameStateResult NotifyGamePhaseChanged(GamePhase gamePhase)
            {
                Calls.Add("NotifyGamePhaseChanged:" + gamePhase);
                return FailCrisis && gamePhase == GamePhase.Crisis
                    ? GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed, "Test Crisis failure.")
                    : GameStateResult.Success();
            }

            public GameStateResult NotifyCompletedPreparationTurn(int completedPreparationTurns)
            {
                Calls.Add("NotifyCompletedPreparationTurn:" + completedPreparationTurns);
                return FailPreparation
                    ? GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed, "Test Water failure.")
                    : GameStateResult.Success();
            }

            public GameStateResult NotifyCrisisTimeStarted()
            {
                Calls.Add("NotifyCrisisTimeStarted");
                return GameStateResult.Success();
            }

            public GameStateResult NotifyCrisisTimeAdvanced(float simulatedDuration)
            {
                Calls.Add("NotifyCrisisTimeAdvanced:" + simulatedDuration);
                return FailCrisisAdvance
                    ? GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed, "Test advance failure.")
                    : GameStateResult.Success();
            }

            public GameStateResult NotifyCrisisTimeStopped()
            {
                Calls.Add("NotifyCrisisTimeStopped");
                return FailCrisisStop
                    ? GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed, "Test stop failure.")
                    : GameStateResult.Success();
            }
        }
    }
}
