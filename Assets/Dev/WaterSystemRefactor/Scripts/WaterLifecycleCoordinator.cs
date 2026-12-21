using System;
using UnityEngine;
using FloodGame.Dev.GameState;

/// <summary>
/// Game State seam for water lifecycle events. Game State owns when completed preparation
/// effects are committed, then calls this coordinator at the turn boundary.
/// </summary>
public sealed class WaterLifecycleCoordinator : MonoBehaviour, IDevGameStateWaterAdapter
{
    [SerializeField] private WaterController waterController;
    [SerializeField] private ProjectionController projectionController;

    private bool _hasAppliedPreliminaryFlooding;
    private bool _preliminaryFloodingInProgress;
    private bool _resumeCrisisSimulationOnGameplay;

    public event Action OnPreliminaryFloodingApplied;

    public bool HasAppliedPreliminaryFlooding => _hasAppliedPreliminaryFlooding;

    public string Name => "Water";

    public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        if (!(context.Scenario is Dev_WaterScenarioConfiguration scenario))
        {
            return GameStateResult.Failure(
                GameStateFailureCode.InvalidScenario,
                "The selected scenario does not supply Water definitions.");
        }

        return waterController.InitializeScenario(scenario)
            ? GameStateResult.Success(true)
            : GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller could not initialize the selected scenario.");
    }

    public GameStateResult Teardown()
    {
        _resumeCrisisSimulationOnGameplay = false;
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        return waterController.TeardownRuntimeState()
            ? GameStateResult.Success(true)
            : GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller could not release runtime state.");
    }

    public GameStateResult NotifyNewRun()
    {
        _hasAppliedPreliminaryFlooding = false;
        _preliminaryFloodingInProgress = false;
        _resumeCrisisSimulationOnGameplay = false;
        return GameStateResult.Success(true);
    }

    public GameStateResult NotifyLoadingCompleted()
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        waterController.SetGamePhase(GamePhase.Preparation);
        return waterController.ResetSimulation()
            ? GameStateResult.Success(true)
            : GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller could not initialize runtime state.");
    }

    public GameStateResult NotifyGameFlowChanged(GameFlow gameFlow)
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        waterController.SetGameFlow(gameFlow);
        if (gameFlow == GameFlow.Gameplay && _resumeCrisisSimulationOnGameplay)
        {
            if (!waterController.BeginCrisisSimulation())
            {
                waterController.SetGameFlow(GameFlow.Pause);
                return GameStateResult.Failure(
                    GameStateFailureCode.WaterAdapterFailed,
                    "Water Controller could not resume Crisis simulation.");
            }

            _resumeCrisisSimulationOnGameplay = false;
        }

        if (gameFlow != GameFlow.Gameplay)
        {
            _resumeCrisisSimulationOnGameplay = gameFlow == GameFlow.Pause &&
                waterController.GamePhase == GamePhase.Crisis &&
                waterController.IsSimulationRunning;
            waterController.PauseSimulation();
        }

        return GameStateResult.Success(true);
    }

    public GameStateResult NotifyGamePhaseChanged(GamePhase gamePhase)
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        WaterProfileStage previousProfile = waterController.ActiveProfileStage;
        if (!waterController.SetGamePhase(gamePhase))
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller rejected the Game Phase transition.");
        }

        if (gamePhase != GamePhase.Crisis)
        {
            _resumeCrisisSimulationOnGameplay = false;
            waterController.EndCrisisSimulation();
        }

        if (waterController.ActiveProfileStage != previousProfile)
            projectionController?.NotifyTimeProfileChanged();

        return GameStateResult.Success(true);
    }

    /// <summary>
    /// Must be called only after Game State has committed completed action, terrain, modifier,
    /// and explicit barrier changes. This method does not advance turn or construction state.
    /// </summary>
    public GameStateResult NotifyCompletedPreparationTurn(int completedPreparationTurns)
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        if (_hasAppliedPreliminaryFlooding || _preliminaryFloodingInProgress ||
            !waterController.TryGetPreliminaryFlooding(out WaterPreliminaryFloodingConfig flooding))
            return GameStateResult.Success();

        if (completedPreparationTurns < flooding.CompletedPreparationTurnThreshold)
            return GameStateResult.Success();

        _preliminaryFloodingInProgress = true;
        bool applied;
        try
        {
            applied = waterController.RunPreliminaryFlooding(flooding.SimulatedDuration);
        }
        finally
        {
            _preliminaryFloodingInProgress = false;
        }

        if (!applied)
        {
            Debug.LogError("[WaterLifecycleCoordinator] Preliminary flooding failed; the lifecycle marker was not committed.");
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Preliminary flooding failed and remains retryable.");
        }

        _hasAppliedPreliminaryFlooding = true;
        OnPreliminaryFloodingApplied?.Invoke();
        return GameStateResult.Success(true);
    }

    public GameStateResult NotifyCrisisTimeStarted()
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        if (!waterController.CanAdvanceCrisis)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.InvalidTransition,
                "Crisis simulation requires Gameplay and Crisis states.");
        }

        return waterController.BeginCrisisSimulation()
            ? GameStateResult.Success(true)
            : GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller could not start Crisis simulation.");
    }

    public GameStateResult NotifyCrisisTimeAdvanced(float simulatedDuration)
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        if (float.IsNaN(simulatedDuration) || float.IsInfinity(simulatedDuration) || simulatedDuration <= 0f)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.InvalidArgument,
                "Crisis simulation duration must be finite and positive.");
        }

        if (!waterController.IsSimulationRunning || !waterController.CanAdvanceCrisis)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.InvalidTransition,
                "Water can advance only during started Crisis Gameplay.");
        }

        return waterController.TryAdvanceCrisisSimulation(simulatedDuration)
            ? GameStateResult.Success(true)
            : GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller could not advance Crisis simulation.");
    }

    public GameStateResult NotifyCrisisTimeStopped()
    {
        if (waterController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.WaterAdapterFailed,
                "Water Controller is not assigned.");
        }

        _resumeCrisisSimulationOnGameplay = false;
        bool wasRunning = waterController.IsSimulationRunning;
        waterController.EndCrisisSimulation();
        return GameStateResult.Success(wasRunning);
    }
}
