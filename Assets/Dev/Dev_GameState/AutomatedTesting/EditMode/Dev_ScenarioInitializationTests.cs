using System.Collections.Generic;
using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    [TestFixture]
    public sealed class Dev_ScenarioInitializationTests
    {
        [Test]
        public void Initialization_UsesDocumentedOrderAndPublishesOnlyAfterGameplay()
        {
            List<string> calls = new List<string>();
            Dev_ScenarioInitializerSet initializers = CreateInitializerSet(calls);
            Dev_GameStateController controller = new Dev_GameStateController(initializers);
            List<string> events = new List<string>();
            controller.OnGameFlowChanged += args => events.Add(args.Current.ToString());
            controller.OnScenarioInitialized += _ => events.Add("ScenarioInitialized");

            Assert.That(controller.TryEnterCampaignSelect().Succeeded, Is.True);
            ScenarioInitializationResult result = controller.TryBeginScenarioInitialization(
                new Dev_ScenarioConfiguration("scenario", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(calls, Is.EqualTo(new[]
            {
                "Modifiers.Initialize",
                "Resources.Initialize",
                "Preparation Actions.Initialize",
                "LLM.Initialize",
                "Water.Initialize",
                "Risk Overlay.Initialize"
            }));
            Assert.That(events, Is.EqualTo(new[]
            {
                GameFlow.CampaignSelect.ToString(),
                GameFlow.Loading.ToString(),
                GameFlow.Gameplay.ToString(),
                "ScenarioInitialized"
            }));
        }

        [Test]
        public void InitializationFailure_TearsDownInReverseAndReturnsToCampaignSelect()
        {
            List<string> calls = new List<string>();
            Dev_ScenarioInitializerSet initializers = CreateInitializerSet(calls, "Water");
            Dev_GameStateController controller = new Dev_GameStateController(initializers);
            int initializedEvents = 0;
            ScenarioInitializationFailedEventArgs failureEvent = null;
            controller.OnScenarioInitialized += _ => initializedEvents++;
            controller.OnScenarioInitializationFailed += args => failureEvent = args;

            Assert.That(controller.TryEnterCampaignSelect().Succeeded, Is.True);
            ScenarioInitializationResult result = controller.TryBeginScenarioInitialization(
                new Dev_ScenarioConfiguration("scenario", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.FailedInitializer, Is.EqualTo("Water"));
            Assert.That(controller.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
            Assert.That(initializedEvents, Is.Zero);
            Assert.That(failureEvent, Is.Not.Null);
            Assert.That(calls, Is.EqualTo(new[]
            {
                "Modifiers.Initialize",
                "Resources.Initialize",
                "Preparation Actions.Initialize",
                "LLM.Initialize",
                "Water.Initialize",
                "Water.Teardown",
                "LLM.Teardown",
                "Preparation Actions.Teardown",
                "Resources.Teardown",
                "Modifiers.Teardown"
            }));
        }

        [Test]
        public void InvalidScenario_IsRejectedWithoutRunningInitializers()
        {
            List<string> calls = new List<string>();
            Dev_GameStateController controller = new Dev_GameStateController(
                CreateInitializerSet(calls));
            Assert.That(controller.TryEnterCampaignSelect().Succeeded, Is.True);

            ScenarioInitializationResult result = controller.TryBeginScenarioInitialization(
                new InvalidScenarioConfiguration());

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.FailedInitializer, Is.Null);
            Assert.That(calls, Is.Empty);
            Assert.That(controller.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
        }

        private static Dev_ScenarioInitializerSet CreateInitializerSet(
            List<string> calls,
            string failureName = null)
        {
            return new Dev_ScenarioInitializerSet(
                new FakeInitializer("Modifiers", calls, failureName),
                new FakeInitializer("Resources", calls, failureName),
                new FakeInitializer("Preparation Actions", calls, failureName),
                new FakeInitializer("LLM", calls, failureName),
                new FakeWaterInitializer("Water", calls, failureName),
                new FakeInitializer("Risk Overlay", calls, failureName));
        }

        [Test]
        public void InitializationFailure_WaterFlowFailureStillPublishesCampaignSelect()
        {
            List<string> calls = new List<string>();
            FakeWaterInitializer water = new FakeWaterInitializer("Water", calls, "Water");
            Dev_GameStateController controller = new Dev_GameStateController(
                new Dev_ScenarioInitializerSet(water: water));
            Assert.That(controller.TryEnterCampaignSelect().Succeeded, Is.True);
            water.RejectedFlow = GameFlow.CampaignSelect;
            List<string> events = new List<string>();
            controller.OnGameFlowChanged += args => events.Add(args.Current.ToString());
            controller.OnScenarioInitializationFailed += args => events.Add("Failed:" + args.State.GameFlow);

            ScenarioInitializationResult result = controller.TryBeginScenarioInitialization(
                new Dev_ScenarioConfiguration("scenario", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));

            Assert.That(result.FailedInitializer, Is.EqualTo("Water"));
            Assert.That(result.TeardownErrors, Has.Count.EqualTo(1));
            Assert.That(events, Is.EqualTo(new[] { "Loading", "CampaignSelect", "Failed:CampaignSelect" }));

            water.RejectedFlow = null;
            water.FailInitialization = false;
            Assert.That(controller.TryBeginScenarioInitialization(
                new Dev_ScenarioConfiguration("retry", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded, Is.True);
        }

        [Test]
        public void EndingScenario_TeardownErrorsStillClearScenarioAndPublishMainMenu()
        {
            List<string> calls = new List<string>();
            FakeWaterInitializer water = new FakeWaterInitializer("Water", calls, null)
            {
                FailTeardown = true,
                RejectedFlow = GameFlow.MainMenu
            };
            Dev_GameStateController controller = new Dev_GameStateController(
                new Dev_ScenarioInitializerSet(
                    modifiers: new FakeInitializer("Modifiers", calls, null),
                    water: water));
            Assert.That(controller.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(controller.TryBeginScenarioInitialization(
                new Dev_ScenarioConfiguration("scenario", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded, Is.True);
            calls.Clear();
            List<GameFlow> flows = new List<GameFlow>();
            controller.OnGameFlowChanged += args => flows.Add(args.Current);

            GameStateResult result = controller.TryEndScenario();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Changed, Is.True);
            Assert.That(result.FailureCode, Is.EqualTo(GameStateFailureCode.TeardownFailed));
            Assert.That(result.Message, Does.Contain("Water teardown failed").And.Contain("Water Main Menu transition failed"));
            Assert.That(controller.GetScenarioId(), Is.Null);
            Assert.That(controller.TryEndScenario().FailureCode, Is.EqualTo(GameStateFailureCode.InvalidTransition));
            Assert.That(calls, Is.EqualTo(new[] { "Water.Teardown", "Modifiers.Teardown" }));
            Assert.That(flows, Is.EqualTo(new[] { GameFlow.MainMenu }));
        }

        private sealed class InvalidScenarioConfiguration : IScenarioConfiguration
        {
            public string ScenarioId => "invalid";
            public Dev_PreparationSchedule PreparationSchedule => null;
            public Dev_CrisisSchedule CrisisSchedule => null;

            public bool TryValidate(out string error)
            {
                error = "invalid scenario";
                return false;
            }
        }

        private class FakeInitializer : IDevScenarioInitializer
        {
            private readonly List<string> _calls;

            public FakeInitializer(string name, List<string> calls, string failureName)
            {
                Name = name;
                _calls = calls;
                FailInitialization = name == failureName;
            }

            public string Name { get; }
            public bool FailInitialization { get; set; }
            public bool FailTeardown { get; set; }

            public virtual GameStateResult Initialize(Dev_ScenarioInitializationContext context)
            {
                _calls.Add(Name + ".Initialize");
                return FailInitialization
                    ? GameStateResult.Failure(GameStateFailureCode.InitializerFailed, "intentional failure")
                    : GameStateResult.Success();
            }

            public virtual GameStateResult Teardown()
            {
                _calls.Add(Name + ".Teardown");
                return FailTeardown
                    ? GameStateResult.Failure(GameStateFailureCode.TeardownFailed, "intentional failure")
                    : GameStateResult.Success();
            }
        }

        private sealed class FakeWaterInitializer : FakeInitializer, IDevGameStateWaterAdapter
        {
            public FakeWaterInitializer(string name, List<string> calls, string failureName)
                : base(name, calls, failureName)
            {
            }

            public GameStateResult NotifyNewRun() => GameStateResult.Success();
            public GameFlow? RejectedFlow { get; set; }
            public GameStateResult NotifyGameFlowChanged(GameFlow gameFlow) =>
                gameFlow == RejectedFlow
                    ? GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed, "intentional failure")
                    : GameStateResult.Success();
            public GameStateResult NotifyGamePhaseChanged(GamePhase gamePhase) => GameStateResult.Success();
            public GameStateResult NotifyCompletedPreparationTurn(int completedPreparationTurns) => GameStateResult.Success();
            public GameStateResult NotifyCrisisTimeStarted() => GameStateResult.Success();
            public GameStateResult NotifyCrisisTimeAdvanced(float simulatedDuration) => GameStateResult.Success();
            public GameStateResult NotifyCrisisTimeStopped() => GameStateResult.Success();
        }
    }
}
