using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using FloodGame.Dev.GameState;

[Category("WaterLifecycle")]
public sealed class WaterLifecyclePlayModeTests : WaterPlayModeFixture
{
    [UnityTest]
    public IEnumerator GameStateCrisisClock_IsTheOnlySourceOfLiveWaterTime()
    {
        foreach (WaterConfigurationMode mode in new[]
                 {
                     WaterConfigurationMode.DevDefaultsWithWarnings, WaterConfigurationMode.Production
                 })
        {
            WaterControllerFixture fixture = CreateControllerFixture(mode, initialize: false,
                continuousSources: new[] { Rainfall(2f) });
            SetSerializedField(fixture.Controller, "stepMode", WaterStepMode.Automatic);
            SetSerializedField(fixture.Controller, "autoStepInterval", 0.05f);
            SetSerializedField(fixture.Controller, "initializeOnStart", true);
            SetSerializedField(fixture.Controller, "startOnPlay", true);
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(water: fixture.Coordinator));
            var schedule = mode == WaterConfigurationMode.DevDefaultsWithWarnings
                ? new Dev_CrisisSchedule(TimeSpan.Zero, 2, 1)
                : new Dev_CrisisSchedule(TimeSpan.Zero, 2, 1, 3);
            double waterRate = schedule.WaterSimulationSecondsPerGameHour;
            int steps = 0;
            fixture.Controller.OnWaterSimulationStepped += _ => steps++;
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(game.TryBeginScenarioInitialization(new Dev_WaterScenarioConfiguration(
                "clock", fixture.Map, fixture.Scenario, PreparationSchedule(1), schedule)).Succeeded, Is.True);
            Assert.That(game.TryAdvancePreparationTurn(game.GetOpenPreparationDecisionWindow().Value).Succeeded, Is.True);
            Assert.That(game.TryAdvanceCrisisTime(0.5f).Succeeded, Is.False);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.Zero);
            Assert.That(steps, Is.Zero);
            Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(fixture.Controller.StepSimulation(), Is.False);
            Assert.That(steps, Is.Zero);
            Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.Zero.Within(Tolerance));
            Assert.That(game.TryPause().Succeeded, Is.True);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(steps, Is.Zero);
            Assert.That(game.TryAdvanceCrisisTime(0.5f).Succeeded, Is.False);
            Assert.That(game.TryResume().Succeeded, Is.True);
            Assert.That(game.TryAdvanceCrisisTime(0.5f).Succeeded, Is.True);
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(0.5d));
            Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.EqualTo(waterRate).Within(Tolerance));
            Assert.That(steps, Is.GreaterThan(0));
            Assert.That(game.TryAdvanceCrisisTime(10f).Succeeded, Is.True);
            Assert.That(game.GetGamePhase(), Is.EqualTo(GamePhase.Scoring));
            Assert.That(game.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(2d));
            Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.EqualTo(4d * waterRate).Within(Tolerance));
            Assert.That(fixture.Controller.IsSimulationRunning, Is.False);
            int finalSteps = steps;
            Assert.That(game.TryAdvanceCrisisTime(1f).Succeeded, Is.False);
            Assert.That(steps, Is.EqualTo(finalSteps));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
        }
    }

    [UnityTest]
    public IEnumerator CrisisWaterTime_PreservesAClockAdvanceShorterThanTheStandaloneMinimumStep()
    {
        WaterControllerFixture fixture = CreateControllerFixture(initialize: false,
            continuousSources: new[] { Rainfall(2f) });
        var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(water: fixture.Coordinator));
        var schedule = new Dev_CrisisSchedule(TimeSpan.Zero, 1, 1, 0.00005);
        Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
        Assert.That(game.TryBeginScenarioInitialization(new Dev_WaterScenarioConfiguration(
            "short-water-tick", fixture.Map, fixture.Scenario, PreparationSchedule(1), schedule)).Succeeded, Is.True);
        Assert.That(game.TryAdvancePreparationTurn(game.GetOpenPreparationDecisionWindow().Value).Succeeded, Is.True);
        Assert.That(game.TryAcknowledgeCrisisStart().Succeeded, Is.True);

        Assert.That(game.TryAdvanceCrisisTime(1f).Succeeded, Is.True);

        Assert.That(game.GetGamePhase(), Is.EqualTo(GamePhase.Scoring));
        Assert.That(fixture.Controller.GetLastStepSummary().DeltaTime, Is.EqualTo(0.00005f).Within(0.00000001f));
        Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.EqualTo(0.0001f).Within(0.00000001f));
        yield return null;
    }

    [UnityTest]
    public IEnumerator ScenarioInitialization_RejectsWaterTimeBeyondTheCrisisStepBudget()
    {
        WaterControllerFixture fixture = CreateControllerFixture(initialize: false);
        var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(water: fixture.Coordinator));
        var schedule = new Dev_CrisisSchedule(TimeSpan.Zero, 24, 1, 100000);
        Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);

        var result = game.TryBeginScenarioInitialization(new Dev_WaterScenarioConfiguration(
            "large-water-tick", fixture.Map, fixture.Scenario, PreparationSchedule(1), schedule));

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Message, Does.Contain("Crisis Water duration"));
        Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
        Assert.That(fixture.Controller.IsInitialized, Is.False);
        yield return null;
    }

    [UnityTest]
    public IEnumerator SuccessfulStartsAndRunIdentity_FollowSuccessfulResetOnly()
    {
        WaterControllerFixture fixture = CreateControllerFixture(initialize: false);
        WaterController controller = fixture.Controller;
        int starts = 0;
        controller.OnWaterSimulationStarted += publisher => { Assert.That(publisher, Is.SameAs(controller)); starts++; };
        ulong initialRun = controller.SimulationRunId;
        Assert.That(controller.InitializeRuntimeState(), Is.True);
        Assert.That(controller.SimulationRunId, Is.EqualTo(initialRun));
        Assert.That(controller.HasStartedSimulationThisRun, Is.False);
        Assert.That(controller.BeginSimulation(), Is.True);
        Assert.That(controller.BeginSimulation(), Is.False);
        controller.PauseSimulation();
        Assert.That(controller.ResumeSimulation(), Is.True);
        Assert.That(starts, Is.EqualTo(1));
        Assert.That(controller.HasStartedSimulationThisRun, Is.True);
        Assert.That(controller.ResetSimulation(), Is.True);
        Assert.That(controller.SimulationRunId, Is.Not.EqualTo(initialRun));
        Assert.That(controller.HasStartedSimulationThisRun, Is.False);
        Assert.That(starts, Is.EqualTo(1));
        Assert.That(controller.BeginSimulation(), Is.True);
        Assert.That(starts, Is.EqualTo(2));
        yield return null;
    }

    [UnityTest]
    public IEnumerator FailedStartAndReset_DoNotPublishStartOrAdvanceRun()
    {
        WaterControllerFixture fixture = CreateControllerFixture(
            WaterConfigurationMode.Production, includeScenario: false, initialize: false);
        WaterController controller = fixture.Controller;
        int starts = 0;
        controller.OnWaterSimulationStarted += _ => starts++;
        ulong run = controller.SimulationRunId;
        LogAssert.Expect(LogType.Error, "[WaterController] Production Crisis simulation must start through its lifecycle coordinator.");
        Assert.That(controller.BeginSimulation(), Is.False);
        LogAssert.Expect(LogType.Error, "[WaterController] Production configuration rejected scenario data: scenario definition is missing");
        Assert.That(controller.ResetSimulation(), Is.False);
        Assert.That(controller.SimulationRunId, Is.EqualTo(run));
        Assert.That(controller.HasStartedSimulationThisRun, Is.False);
        Assert.That(starts, Is.Zero);
        yield return null;
    }

    // Tests: configuration and initialization

    [UnityTest]
    public IEnumerator TryGetWaterDepth_ReportsAvailabilityAndPreservesDryZero()
    {
        WaterControllerFixture fixture = CreateControllerFixture(
            initialize: false,
            initialDepths: new[] { 0f, 0f, 0.75f },
            mapOrigin: new Vector2Int(10, -4),
            existingCells: new[] { true, false, true });

        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Controller.TryGetWaterDepth(new Vector2Int(10, -4), out float coldDepth), Is.False);
            Assert.That(coldDepth, Is.Zero);
            Assert.That(fixture.Controller.IsInitialized, Is.False);
        });

        Assert.That(fixture.Controller.InitializeRuntimeState(), Is.True);
        WaterAssert.Multiple(() =>
        {
            Assert.That(fixture.Controller.TryGetWaterDepth(new Vector2Int(10, -4), out float dryDepth), Is.True);
            Assert.That(dryDepth, Is.Zero.Within(Tolerance));
            Assert.That(fixture.Controller.TryGetWaterDepth(new Vector2Int(11, -4), out float missingDepth), Is.False);
            Assert.That(missingDepth, Is.Zero);
            Assert.That(fixture.Controller.TryGetWaterDepth(new Vector2Int(12, -4), out float wetDepth), Is.True);
            Assert.That(wetDepth, Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(fixture.Controller.TryGetWaterDepth(new Vector2Int(13, -4), out float outsideDepth), Is.False);
            Assert.That(outsideDepth, Is.Zero);
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator Initialization_ProductionWithoutScenario_RejectsConfiguration()
    {
        // Arrange
        LogAssert.Expect(
            LogType.Error,
            "[WaterController] Production configuration rejected scenario data: scenario definition is missing");
        WaterControllerFixture fixture = CreateControllerFixture(
            WaterConfigurationMode.Production,
            includeScenario: false,
            initialize: false);

        // Act
        bool initialized = fixture.Controller.InitializeRuntimeState();

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(initialized, Is.False);
            Assert.That(fixture.Controller.IsInitialized, Is.False);
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator Initialization_DevelopmentWithoutScenario_UsesDefaultsWithWarning()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(
            includeScenario: false,
            initialize: false);

        // Act
        bool initialized = fixture.Controller.InitializeRuntimeState();

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(initialized, Is.True);
            Assert.That(fixture.Controller.IsInitialized, Is.True);
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Baseline));
        });
        yield return null;
    }

    // TODO(Game State): Re-enable and adapt this test after ScenarioInitialized exists.
    // Initialization completion is now coordinated through explicit results rather than
    // an OnWaterInitialized acknowledgement event.
    /*
    [UnityTest]
    public IEnumerator Initialization_RepeatedCalls_RebuildsState()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(initialize: false);
        // TODO(Game State): Adapt initialization-completion coverage after Game State integration.
        // The OnWaterInitialized event was removed; required initialization should be coordinated
        // through explicit bool/result-returning calls and ScenarioInitialized.
        // int initializedEvents = 0;
        // Action<WaterController> handler = _ => initializedEvents++;
        // fixture.Controller.OnWaterInitialized += handler;

        // Act
        bool first = fixture.Controller.InitializeRuntimeState();
        fixture.Controller.TrySetWaterDepth(Vector2Int.zero, 5f);
        bool second = fixture.Controller.InitializeRuntimeState();

        // Assert
        // fixture.Controller.OnWaterInitialized -= handler;
        WaterAssert.Multiple(() =>
        {
            Assert.That(first, Is.True);
            Assert.That(second, Is.True);
            // Assert.That(initializedEvents, Is.EqualTo(2));
            Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.Zero.Within(Tolerance));
        });
        yield return null;
    }
    */

    // Tests: start, pause, resume, reset, and lifecycle gating

    // TODO(Game State): Re-enable and adapt this test after Game Flow/Phase events exist.
    // Water no longer mirrors Game State with Started/Paused events.
    /*
    [UnityTest]
    public IEnumerator Simulation_BeginPauseResumeRepeatedCalls_PreservesStateTransitions()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        // TODO(Game State): Adapt lifecycle notification coverage after Game State integration.
        // Water no longer mirrors Game State with Started/Paused events.
        // int startedEvents = 0;
        // int pausedEvents = 0;
        // Action<WaterController> started = _ => startedEvents++;
        // Action<WaterController> paused = _ => pausedEvents++;
        // fixture.Controller.OnWaterSimulationStarted += started;
        // fixture.Controller.OnWaterSimulationPaused += paused;

        // Act
        bool began = fixture.Controller.BeginSimulation();
        bool repeatedBegin = fixture.Controller.BeginSimulation();
        fixture.Controller.PauseSimulation();
        fixture.Controller.PauseSimulation();
        bool resumed = fixture.Controller.ResumeSimulation();

        // Assert
        // fixture.Controller.OnWaterSimulationStarted -= started;
        // fixture.Controller.OnWaterSimulationPaused -= paused;
        WaterAssert.Multiple(() =>
        {
            Assert.That(began, Is.True);
            Assert.That(repeatedBegin, Is.False);
            Assert.That(resumed, Is.True);
            Assert.That(fixture.Controller.IsSimulationRunning, Is.True);
            // Assert.That(startedEvents, Is.EqualTo(2));
            // Assert.That(pausedEvents, Is.EqualTo(1));
        });
        yield return null;
    }
    */

    [UnityTest]
    public IEnumerator Simulation_Reset_RebuildsBaselineStateAndRaisesResetOnce()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        fixture.Controller.TrySetWaterDepth(Vector2Int.zero, 5f);
        int resetEvents = 0;
        Action<WaterController> handler = _ => resetEvents++;
        fixture.Controller.OnWaterSimulationReset += handler;

        // Act
        bool reset = fixture.Controller.ResetSimulation();

        // Assert
        fixture.Controller.OnWaterSimulationReset -= handler;
        WaterAssert.Multiple(() =>
        {
            Assert.That(reset, Is.True);
            Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.Zero.Within(Tolerance));
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Baseline));
            Assert.That(fixture.Controller.IsSimulationRunning, Is.False);
            Assert.That(resetEvents, Is.EqualTo(1));
        });
        yield return null;
    }

    // TODO(Game State): Re-enable and adapt this test after TimeProfileChanged exists.
    // Profile transitions are now coordinated by Game State, including explicit forecast invalidation.
    /*
    [UnityTest]
    public IEnumerator Lifecycle_GameplayCrisisAndPause_ControlsProductionSteppingAndProfile()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(WaterConfigurationMode.Production);
        // TODO(Game State): Adapt time/profile notification coverage after Game State integration.
        // Game State will notify forecast consumers explicitly after coordinating the transition.
        // int profileEvents = 0;
        // Action<WaterProfileStage> handler = _ => profileEvents++;
        // fixture.Controller.OnWaterProfileChanged += handler;

        // Act
        fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Gameplay);
        GameStateResult phaseChanged = fixture.Coordinator.NotifyGamePhaseChanged(GamePhase.Crisis);
        fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Pause);

        // Assert
        // fixture.Controller.OnWaterProfileChanged -= handler;
        WaterAssert.Multiple(() =>
        {
            Assert.That(phaseChanged.Succeeded, Is.True);
            Assert.That(fixture.Controller.GamePhase, Is.EqualTo(GamePhase.Crisis));
            Assert.That(fixture.Controller.GameFlow, Is.EqualTo(GameFlow.Pause));
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Crisis));
            Assert.That(fixture.Controller.IsSimulationRunning, Is.False);
            // Assert.That(profileEvents, Is.EqualTo(1));
        });
        yield return null;
    }
    */

    [UnityTest]
    public IEnumerator CrisisTransition_MissingProductionProfile_DoesNotCommitPhase()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(includeCrisisProfile: false);
        ConfigureControllerMode(fixture.Controller, WaterConfigurationMode.Production);
        LogAssert.Expect(
            LogType.Error,
            "[WaterController] Production configuration rejected Crisis profile: The Crisis water profile is missing.");

        // Act
        GameStateResult changed = fixture.Coordinator.NotifyGamePhaseChanged(GamePhase.Crisis);

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(changed.Succeeded, Is.False);
            Assert.That(fixture.Controller.GamePhase, Is.EqualTo(GamePhase.Preparation));
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Baseline));
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator CrisisSimulation_AdvancesOnlyThroughExplicitTimeHandoff()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(
            WaterConfigurationMode.Production, addProjectionController: true);
        int steppedEvents = 0;
        Action<WaterStepSummary> stepped = _ => steppedEvents++;
        fixture.Controller.OnWaterSimulationStepped += stepped;

        // Act
        GameStateResult gameplay = fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Gameplay);
        GameStateResult crisis = fixture.Coordinator.NotifyGamePhaseChanged(GamePhase.Crisis);
        Assert.That(fixture.ProjectionController.CurrentForecast.ProfileStage, Is.EqualTo(WaterProfileStage.Crisis));
        Assert.That(fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Pause).Succeeded, Is.True);
        Assert.That(fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Gameplay).Succeeded, Is.True);
        yield return null;

        // Assert no wall-clock step begins when Crisis is announced.
        WaterAssert.Multiple(() =>
        {
            Assert.That(gameplay.Succeeded, Is.True);
            Assert.That(crisis.Succeeded, Is.True);
            Assert.That(fixture.Controller.IsSimulationRunning, Is.False);
            Assert.That(steppedEvents, Is.Zero);
        });

        GameStateResult started = fixture.Coordinator.NotifyCrisisTimeStarted();
        Assert.That(fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Pause).Succeeded, Is.True);
        Assert.That(fixture.Coordinator.NotifyCrisisTimeAdvanced(0.5f).Succeeded, Is.False);
        Assert.That(fixture.Coordinator.NotifyGameFlowChanged(GameFlow.Gameplay).Succeeded, Is.True);
        Assert.That(fixture.Controller.IsSimulationRunning, Is.True);
        Assert.That(steppedEvents, Is.Zero);
        GameStateResult advanced = fixture.Coordinator.NotifyCrisisTimeAdvanced(0.5f);
        GameStateResult stopped = fixture.Coordinator.NotifyCrisisTimeStopped();
        fixture.Controller.OnWaterSimulationStepped -= stepped;

        WaterAssert.Multiple(() =>
        {
            Assert.That(started.Succeeded, Is.True);
            Assert.That(advanced.Succeeded, Is.True);
            Assert.That(advanced.Changed, Is.True);
            Assert.That(steppedEvents, Is.GreaterThan(0));
            Assert.That(stopped.Succeeded, Is.True);
            Assert.That(fixture.Controller.IsSimulationRunning, Is.False);
        });
    }

    [UnityTest]
    public IEnumerator PublicSetters_InvalidValues_RejectWithoutMutatingState()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        float before = fixture.Controller.GetWaterDepth(Vector2Int.zero);

        // Act
        bool waterChanged = fixture.Controller.TrySetWaterDepth(Vector2Int.zero, float.NaN);
        bool terrainChanged = fixture.Controller.TrySetTerrainElevation(Vector2Int.zero, -1f);
        bool outsideChanged = fixture.Controller.TrySetWaterDepth(new Vector2Int(99, 99), 1f);

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(waterChanged, Is.False);
            Assert.That(terrainChanged, Is.False);
            Assert.That(outsideChanged, Is.False);
            Assert.That(fixture.Controller.GetWaterDepth(Vector2Int.zero), Is.EqualTo(before).Within(Tolerance));
        });
        yield return null;
    }

    // Tests: preliminary flooding

    [UnityTest]
    public IEnumerator GameStateTurnAtThresholdCommitsBarrierBeforeFloodAndOpensNextWindow()
    {
        WaterControllerFixture fixture = CreateControllerFixture(initialize: false);
        var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(water: fixture.Coordinator));
        Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
        Assert.That(game.TryBeginScenarioInitialization(
            new Dev_WaterScenarioConfiguration("threshold", fixture.Map, fixture.Scenario, PreparationSchedule(3), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)))
            .Succeeded, Is.True);
        Assert.That(game.TrySchedulePreparationWork("barrier", 2, () =>
            fixture.Controller.TryCommitBarrierBatch(new[] { new WaterBarrierEdge(true, Vector2Int.right, 8f, 0f) })
                ? GameStateResult.Success(true)
                : GameStateResult.Failure(GameStateFailureCode.InvalidArgument, "Barrier commit failed.")).Succeeded,
            Is.True);

        int floods = 0;
        void OnFlood()
        {
            floods++;
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(game.GetPreparationTime().Value.CompletedTurns, Is.EqualTo(1));
            Assert.That(fixture.Controller.TryGetBarrierX(Vector2Int.right, out float height, out _), Is.True);
            Assert.That(height, Is.EqualTo(8f));
        }

        fixture.Coordinator.OnPreliminaryFloodingApplied += OnFlood;
        try
        {
            Assert.That(game.TryAdvancePreparationTurn(1).Succeeded, Is.True);
            Assert.That(floods, Is.Zero);
            Assert.That(game.TryAdvancePreparationTurn(2).Succeeded, Is.True);
            Assert.That(floods, Is.EqualTo(1));
            Assert.That(game.GetOpenPreparationDecisionWindow(), Is.EqualTo(3));
            Assert.That(game.TryAdvancePreparationTurn(3).Succeeded, Is.True);
            Assert.That(floods, Is.EqualTo(1));
        }
        finally
        {
            fixture.Coordinator.OnPreliminaryFloodingApplied -= OnFlood;
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator PreliminaryFlooding_ConfiguredThreshold_CommitsExactlyOnce()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        int appliedEvents = 0;
        Action handler = () => appliedEvents++;
        fixture.Coordinator.OnPreliminaryFloodingApplied += handler;

        // Act
        GameStateResult beforeThreshold = fixture.Coordinator.NotifyCompletedPreparationTurn(1);
        GameStateResult atThreshold = fixture.Coordinator.NotifyCompletedPreparationTurn(2);
        GameStateResult repeated = fixture.Coordinator.NotifyCompletedPreparationTurn(3);

        // Assert
        fixture.Coordinator.OnPreliminaryFloodingApplied -= handler;
        WaterAssert.Multiple(() =>
        {
            Assert.That(beforeThreshold.Succeeded, Is.True);
            Assert.That(beforeThreshold.Changed, Is.False);
            Assert.That(atThreshold.Succeeded, Is.True);
            Assert.That(atThreshold.Changed, Is.True);
            Assert.That(repeated.Succeeded, Is.True);
            Assert.That(repeated.Changed, Is.False);
            Assert.That(fixture.Coordinator.HasAppliedPreliminaryFlooding, Is.True);
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Preliminary));
            Assert.That(appliedEvents, Is.EqualTo(1));
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator PreliminaryFlooding_ReentrantNotification_IsRejectedDuringTransaction()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        GameStateResult reentrantResult = null;
        fixture.Provider.OnResolve = () =>
            reentrantResult = fixture.Coordinator.NotifyCompletedPreparationTurn(2);

        // Act
        GameStateResult applied = fixture.Coordinator.NotifyCompletedPreparationTurn(2);

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(applied.Succeeded, Is.True);
            Assert.That(applied.Changed, Is.True);
            Assert.That(reentrantResult.Succeeded, Is.True);
            Assert.That(reentrantResult.Changed, Is.False);
            Assert.That(fixture.Coordinator.HasAppliedPreliminaryFlooding, Is.True);
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator PreliminaryFlooding_ModifierFailure_IsTransactionalAndRetryable()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        ConfigureControllerMode(fixture.Controller, WaterConfigurationMode.Production);
        fixture.Provider.FailOnCall = fixture.Provider.CallCount + 2;
        float before = fixture.Controller.GetWaterDepth(Vector2Int.zero);
        LogAssert.Expect(
            LogType.Error,
            "[WaterController] Production simulation requires a resolved modifier provider: intentional test failure");

        // Act
        bool failed = fixture.Controller.RunPreliminaryFlooding(0.5f);
        float afterFailure = fixture.Controller.GetWaterDepth(Vector2Int.zero);
        WaterProfileStage stageAfterFailure = fixture.Controller.ActiveProfileStage;
        fixture.Provider.FailOnCall = 0;
        bool retried = fixture.Controller.RunPreliminaryFlooding(0.5f);

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(failed, Is.False);
            Assert.That(retried, Is.True);
            Assert.That(afterFailure, Is.EqualTo(before).Within(Tolerance));
            Assert.That(stageAfterFailure, Is.EqualTo(WaterProfileStage.Baseline));
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Preliminary));
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator PreliminaryFlooding_NewRun_ClearsLifecycleMarkerAndRestoresBaseline()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture();
        Assert.That(
            fixture.Coordinator.NotifyCompletedPreparationTurn(2).Changed,
            Is.True);

        // Act
        GameStateResult reset = fixture.Coordinator.NotifyNewRun();
        Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Preliminary));
        Assert.That(fixture.Coordinator.NotifyLoadingCompleted().Succeeded, Is.True);

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(reset.Succeeded, Is.True);
            Assert.That(fixture.Coordinator.HasAppliedPreliminaryFlooding, Is.False);
            Assert.That(fixture.Controller.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Baseline));
        });
        yield return null;
    }

    // Tests: projection

    [UnityTest]
    public IEnumerator ScenarioInitialization_ResolvesProductionModifiersOnlyInOrderedWaterInitialization()
    {
        WaterControllerFixture fixture = CreateControllerFixture(
            WaterConfigurationMode.Production, initialize: false);
        SetSerializedField(fixture.Controller, "initializeOnStart", true);
        SetSerializedField(fixture.Controller, "startOnPlay", true);
        yield return null;
        Assert.That(fixture.Provider.CallCount, Is.Zero);

        int resetEvents = 0;
        fixture.Controller.OnWaterSimulationReset += _ => resetEvents++;
        Dev_GameStateController gameState = new Dev_GameStateController(new Dev_ScenarioInitializerSet(
            modifiers: new ModifierInitializer(() => Assert.That(fixture.Provider.CallCount, Is.Zero)),
            water: fixture.Coordinator));

        Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);
        ScenarioInitializationResult result = gameState.TryBeginScenarioInitialization(
            new Dev_WaterScenarioConfiguration("scenario", fixture.Map, fixture.Scenario, PreparationSchedule(1), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));

        Assert.That(result.Succeeded, Is.True, result.Message);
        Assert.That(fixture.Provider.CallCount, Is.EqualTo(1));
        Assert.That(resetEvents, Is.EqualTo(1));
        Assert.That(fixture.Controller.SimulationRunId, Is.EqualTo(1UL));
    }

    [UnityTest]
    public IEnumerator ScenarioInitialization_BindsEachSelectionAndDiscardsPriorRunBarriers()
    {
        WaterControllerFixture water = CreateControllerFixture(WaterConfigurationMode.Production, initialize: false);
        WaterControllerFixture first = CreateControllerFixture(
            initialize: false, continuousSources: new[] { Rainfall(2f) });
        WaterControllerFixture second = CreateControllerFixture(
            initialize: false, continuousSources: new[] { Rainfall(6f) }, initialDepths: new[] { 0f, 0f, 3f });
        Dev_GameStateController gameState = new Dev_GameStateController(
            new Dev_ScenarioInitializerSet(water: water.Coordinator));
        Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);

        ScenarioInitializationResult missingWater = gameState.TryBeginScenarioInitialization(
            new Dev_ScenarioConfiguration("no-water-data", PreparationSchedule(1), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));
        Assert.That(missingWater.Succeeded, Is.False);
        Assert.That(missingWater.FailedInitializer, Is.EqualTo("Water"));
        Assert.That(water.Controller.IsInitialized, Is.False);

        Assert.That(gameState.TryBeginScenarioInitialization(
            new Dev_WaterScenarioConfiguration("first", first.Map, first.Scenario, PreparationSchedule(1), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded, Is.True);
        Vector2Int thirdCell = new Vector2Int(2, 0);
        Assert.That(water.Controller.TryGetWaterDepth(thirdCell, out _), Is.False);
        Assert.That(water.Controller.TryCommitBarrierBatch(new[]
        {
            new WaterBarrierEdge(true, Vector2Int.right, 8f, 0f)
        }), Is.True);
        Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value).Succeeded, Is.True);
        Assert.That(gameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
        Assert.That(water.Coordinator.NotifyCrisisTimeAdvanced(0.25f).Succeeded, Is.True);
        Assert.That(water.Controller.GetWaterDepth(Vector2Int.zero), Is.EqualTo(0.5f).Within(Tolerance));
        Assert.That(gameState.TryEndScenario().Succeeded, Is.True);
        Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);

        Assert.That(gameState.TryBeginScenarioInitialization(
            new Dev_WaterScenarioConfiguration("second", second.Map, second.Scenario, PreparationSchedule(1), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1))).Succeeded, Is.True);
        Assert.That(water.Controller.TryGetWaterDepth(thirdCell, out float initialDepth), Is.True);
        Assert.That(initialDepth, Is.EqualTo(3f).Within(Tolerance));
        Assert.That(water.Controller.TryGetBarrierX(Vector2Int.right, out float height, out float seepage), Is.True);
        Assert.That(height, Is.Zero);
        Assert.That(seepage, Is.Zero);
        Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value).Succeeded, Is.True);
        Assert.That(gameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
        Assert.That(water.Coordinator.NotifyCrisisTimeAdvanced(0.25f).Succeeded, Is.True);
        Assert.That(water.Controller.GetWaterDepth(Vector2Int.zero), Is.EqualTo(1.5f).Within(Tolerance));
        yield return null;
    }

    private static Dev_PreparationSchedule PreparationSchedule(int turns)
    {
        var start = new DateTime(2030, 1, 1);
        return new Dev_PreparationSchedule(start, start.AddDays(turns), turns);
    }

    private static WaterSourceSpec Rainfall(float depthPerSecond)
    {
        return new WaterSourceSpec
        {
            kind = WaterSourceKind.Rainfall,
            continuousDepthPerSecond = depthPerSecond,
            scaleByExternalWaterLoad = false
        };
    }

    private sealed class ModifierInitializer : IDevScenarioInitializer
    {
        private readonly Action _initialize;

        public ModifierInitializer(Action initialize)
        {
            _initialize = initialize;
        }

        public string Name => "Modifiers";

        public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
        {
            _initialize();
            return GameStateResult.Success();
        }

        public GameStateResult Teardown() => GameStateResult.Success();
    }

    [UnityTest]
    public IEnumerator Projection_BuildAndLaterLiveMutation_LeavesLiveAndPriorProjectionIndependent()
    {
        // Arrange
        WaterSourceSpec rainfall = new WaterSourceSpec
        {
            kind = WaterSourceKind.Rainfall,
            continuousDepthPerSecond = 1f,
            scaleByExternalWaterLoad = false
        };
        WaterControllerFixture fixture = CreateControllerFixture(continuousSources: new[] { rainfall });
        fixture.Controller.TrySetWaterDepth(Vector2Int.zero, 2f);

        // Act
        bool built = fixture.Controller.TryBuildProjection(1f, out WaterProjection projection);
        float liveAfterProjection = fixture.Controller.GetWaterDepth(Vector2Int.zero);
        fixture.Controller.TrySetWaterDepth(Vector2Int.zero, 7f);

        // Assert
        WaterAssert.Multiple(() =>
        {
            Assert.That(built, Is.True);
            Assert.That(liveAfterProjection, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(projection.GetWaterDepth(Vector2Int.zero), Is.EqualTo(3f).Within(Tolerance));
            Assert.That(projection.GetWaterDepth(Vector2Int.zero), Is.Not.EqualTo(7f));
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator ProjectionController_Transaction_CoalescesMultipleInvalidationsIntoOneEvent()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(addProjectionController: true);
        int replacedEvents = 0;
        Action<WaterProjection> handler = _ => replacedEvents++;
        fixture.ProjectionController.OnForecastReplaced += handler;

        // Act
        fixture.ProjectionController.BeginForecastChangeTransaction();
        fixture.ProjectionController.NotifyGameTimeAdvanced();
        fixture.ProjectionController.NotifyTimeProfileChanged();
        fixture.ProjectionController.NotifyCompletedDefenseChanged();
        fixture.ProjectionController.NotifyWaterAffectingModifierChanged();
        fixture.ProjectionController.EndForecastChangeTransaction();

        // Assert
        fixture.ProjectionController.OnForecastReplaced -= handler;
        WaterAssert.Multiple(() =>
        {
            Assert.That(replacedEvents, Is.EqualTo(1));
            Assert.That(fixture.ProjectionController.CurrentForecast, Is.Not.Null);
            Assert.That(fixture.ProjectionController.CurrentForecast.SimulatedDuration, Is.EqualTo(1f).Within(Tolerance));
        });
        yield return null;
    }

    [UnityTest]
    public IEnumerator ProjectionController_InvalidDuration_DoesNotReplaceForecast()
    {
        // Arrange
        WaterControllerFixture fixture = CreateControllerFixture(addProjectionController: true);
        WaterProjection before = fixture.ProjectionController.CurrentForecast;
        int replacedEvents = 0;
        Action<WaterProjection> handler = _ => replacedEvents++;
        fixture.ProjectionController.OnForecastReplaced += handler;

        // Act
        fixture.ProjectionController.SetForecastSimulatedDuration(float.NaN);

        // Assert
        fixture.ProjectionController.OnForecastReplaced -= handler;
        WaterAssert.Multiple(() =>
        {
            Assert.That(replacedEvents, Is.Zero);
            Assert.That(fixture.ProjectionController.CurrentForecast, Is.SameAs(before));
        });
        yield return null;
    }
}
