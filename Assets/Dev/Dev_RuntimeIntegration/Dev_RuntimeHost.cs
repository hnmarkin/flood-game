using System;
using System.Collections;
using System.Linq;
using FloodGame.Dev.GameState;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Dev_CrisisClockDriver))]
public sealed class Dev_RuntimeHost : MonoBehaviour
{
    private const string PreparationActionSource = "crisis-drill";
    private const string GrantSource = "turn-two-grant";
    private static readonly Dev_ModifierContribution[] DrillEffect =
        { new Dev_ModifierContribution(Dev_ModifierKey.EventPacing, 1.25f) };
    private static readonly Dev_ResourceDelta[] DrillCost =
        { new Dev_ResourceDelta(Dev_ResourceKey.Money, -20) };
    private static readonly Dev_ResourceDelta[] Grant =
        { new Dev_ResourceDelta(Dev_ResourceKey.Money, 10) };

    [SerializeField] private Dev_RuntimeScenario scenario;
    [SerializeField] private InputActionAsset mapActions;
    [SerializeField] private Dev_RuntimeHud hud;
    [SerializeField] private Dev_WeatherSequenceController weather;
    [SerializeField] private GameObject lightningStrikePrefab;

    private Dev_GameStateController game;
    private Dev_PreparationTransactionController transactions;
    private Dev_RuntimeScenario selectedScenario;
    private Dev_RuntimeMap mountedMap;
    private Scene scenarioScene;
    private AsyncOperation scenarioUnload;
    private int nextActionId;
    private int? pendingTurn;
    private bool pendingCrisis;
    private bool starting;

    public IDevGameState GameState => game;
    public Dev_ModifierController Modifiers { get; private set; }
    public Dev_ResourceController Resources { get; private set; }
    public Dev_RuntimeScenario Scenario => selectedScenario != null ? selectedScenario : scenario;
    public Dev_RuntimeMap MountedMap => mountedMap;
    public Dev_WeatherSequenceController Weather => weather;

    public void BindWeatherEffects(ParticleSystem dedicatedRainfall, Dev_LightningController dedicatedLightning)
    {
        if (weather == null)
            weather = GetComponent<Dev_WeatherSequenceController>();
        if (weather == null)
        {
            Debug.LogWarning("[Dev_RuntimeHost] Assign a Dev_WeatherSequenceController before binding scenario effects.", this);
            return;
        }
        weather.BindEffects(dedicatedRainfall, dedicatedLightning);
        if (game != null)
            weather.BindGameState(game);
    }

    public bool CanStartScenario
    {
        get
        {
            return !starting && mountedMap == null && scenarioUnload == null &&
                game != null && game.GetGameFlow() == GameFlow.CampaignSelect;
        }
    }

    public bool CanRetry => pendingTurn.HasValue || pendingCrisis;

    private void Awake()
    {
        Modifiers = new Dev_ModifierController();
        Resources = new Dev_ResourceController();
        game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(
            new Dev_ModifierInitializer(Modifiers, _ => selectedScenario?.Ledger == null
                ? null : selectedScenario.Ledger.CreateModifierValues()),
            new Dev_ResourceInitializer(Resources, _ => selectedScenario?.Ledger == null
                ? null : selectedScenario.Ledger.CreateResourceValues()),
            new PreparationInitializer(Resources),
            water: new MountedWater(() => mountedMap)));
        EnsureWeatherFixture();
        weather.BindGameState(game);
        transactions = new Dev_PreparationTransactionController(game, Modifiers, Resources);
        GetComponent<Dev_CrisisClockDriver>().Bind(game);
        if (hud != null)
            hud.Bind(this);
    }

    private void EnsureWeatherFixture()
    {
        if (weather != null) return;

        var effectsRoot = new GameObject("Dev Runtime Weather Effects");
        effectsRoot.transform.SetParent(transform, false);
        var rainObject = new GameObject("Dedicated Scenario Rain Emitter");
        rainObject.transform.SetParent(effectsRoot.transform, false);
        ParticleSystem rain = rainObject.AddComponent<ParticleSystem>();
        var main = rain.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startSpeedMultiplier = 4f;
        var emission = rain.emission;
        emission.enabled = true;
        emission.rateOverTimeMultiplier = 17f;
        emission.rateOverDistanceMultiplier = 3f;
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var lightningObject = new GameObject("Dedicated Scenario Lightning");
        lightningObject.transform.SetParent(effectsRoot.transform, false);
        Dev_LightningController lightning = lightningObject.AddComponent<Dev_LightningController>();
        lightning.ConfigureWeatherStrikes(lightningStrikePrefab);
        lightning.enabled = false;

        weather = effectsRoot.AddComponent<Dev_WeatherSequenceController>();
        weather.BindEffects(rain, lightning);
    }

    public GameStateResult TryEnterCampaignSelect() => game.TryEnterCampaignSelect();

    public GameStateResult TryPause() => game.TryPause();

    public GameStateResult TryResume() => game.TryResume();

    public void NotifyRiskInspectionAccepted() => weather?.AcceptRiskInspection();

    public void RequestStartScenario() => StartCoroutine(StartDefaultScenario());

    private IEnumerator StartDefaultScenario()
    {
        if (!CanStartScenario)
            yield break;

        starting = true;
        hud?.ShowLoading();
        yield return null;
        starting = false;
        TryStartScenario(scenario);
    }

    public GameStateResult TryStartScenario(Dev_RuntimeScenario selection)
    {
        if (!CanStartScenario)
            return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                "Wait for the current scenario to finish unloading and enter Campaign Select.");

        starting = true;
        hud?.ClearError();
        hud?.ShowLoading();
        selectedScenario = selection;
        nextActionId = 0;
        pendingTurn = null;
        pendingCrisis = false;

        try
        {
            StageScenario(selection);
        }
        catch (Exception exception)
        {
            ReleaseScenario();
            starting = false;
            string message = "Scenario staging failed: " + exception.Message;
            hud?.ShowError(message);
            hud?.RefreshNow();
            return GameStateResult.Failure(GameStateFailureCode.InvalidScenario, message);
        }

        try
        {
            ScenarioInitializationResult result = game.TryBeginScenarioInitialization(
                selection == null ? null : selection.CreateConfiguration());
            if (!result.Succeeded)
            {
                hud?.ShowError(result);
                ReleaseScenario();
                return ToGameStateResult(result);
            }

            hud?.ClearError();
            return GameStateResult.Success(true);
        }
        finally
        {
            starting = false;
            hud?.RefreshNow();
        }
    }

    private void StageScenario(Dev_RuntimeScenario selection)
    {
        if (selection == null || selection.MapPrefab == null)
            return;

        scenarioScene = SceneManager.CreateScene("Dev Runtime Scenario");
        mountedMap = Instantiate(selection.MapPrefab);
        if (mountedMap == null)
            throw new InvalidOperationException("The selected map prefab could not be instantiated.");
        SceneManager.MoveGameObjectToScene(mountedMap.gameObject, scenarioScene);
        mountedMap.Bind(game, Modifiers, mapActions, hud != null ? hud.BlocksMapAt : null, selection.Map);
        mountedMap.gameObject.SetActive(true);
    }

    private static GameStateResult ToGameStateResult(ScenarioInitializationResult result)
    {
        if (result.Succeeded)
            return GameStateResult.Success(true);

        string detail = result.FailedInitializer == null
            ? result.Message
            : result.FailedInitializer + ": " + result.Message;
        if (result.TeardownErrors.Count > 0)
            detail += " Cleanup: " + string.Join(" ", result.TeardownErrors);
        return GameStateResult.Failure(result.FailureCode, detail);
    }

    public GameStateResult TryEndScenario()
    {
        GameStateResult result = game.TryEndScenario();
        if (game.GetGameFlow() == GameFlow.MainMenu)
            ReleaseScenario();
        return result;
    }

    public GameStateResult TryActivateShelter() =>
        mountedMap == null || game.IsCrisisAwaitingAcknowledgement()
            ? GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                "Shelter placement is unavailable.")
            : mountedMap.TryActivateShelter();

    public Dev_LedgerResult TryApplyDrill() =>
        transactions.TryApplyPreparationAction(
            $"drill-{++nextActionId}", PreparationActionSource, DrillEffect, DrillCost);

    public bool CanApplyDrill() => transactions.CanApplyPreparationAction(
        $"drill-{nextActionId + 1}", PreparationActionSource, DrillEffect, DrillCost).Succeeded;

    public bool CanUndoDrill() => LatestDrillId() is string id &&
        transactions.CanUndoPreparationAction(id).Succeeded;

    public Dev_LedgerResult TryUndoDrill() => LatestDrillId() is string id
        ? transactions.TryUndoPreparationAction(id)
        : Dev_LedgerResult.Failure(Dev_LedgerError.UnknownAction, "There is no drill to undo.");

    private string LatestDrillId() => Resources.GetHistory().LastOrDefault(entry =>
        entry.IsApplied && entry.WindowId == game.GetOpenPreparationDecisionWindow() &&
        entry.SourceId == PreparationActionSource)?.ActionId;

    public GameStateResult TryAdvancePreparation()
    {
        int? window = game.GetOpenPreparationDecisionWindow();
        if (!window.HasValue)
            return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                "No Preparation turn is open.");
        return CompleteTurn(window.Value, game.TryAdvancePreparationTurn(window.Value));
    }

    public GameStateResult TryRetryPreparation()
    {
        if (pendingTurn is int window)
            return CompleteTurn(window, game.TryRetryPreparationTurn(window));
        if (pendingCrisis)
        {
            GameStateResult result = game.TryBeginCrisis();
            pendingCrisis = !result.Succeeded;
            return result;
        }
        return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
            "No Preparation transition is pending.");
    }

    private GameStateResult CompleteTurn(int window, GameStateResult result)
    {
        if (result.Succeeded)
        {
            pendingTurn = null;
            pendingCrisis = false;
        }
        else if (game.GetGameFlow() == GameFlow.Gameplay && game.GetGamePhase() == GamePhase.Preparation)
        {
            Dev_PreparationTime? time = game.GetPreparationTime();
            pendingCrisis = time.HasValue && time.Value.CompletedTurns == time.Value.TotalTurns;
            pendingTurn = pendingCrisis ? null : window;
        }
        return result;
    }

    private void ReleaseScenario()
    {
        if (mountedMap != null)
        {
            mountedMap.Unbind();
            mountedMap.gameObject.SetActive(false);
            mountedMap = null;
        }
        selectedScenario = null;
        pendingTurn = null;
        pendingCrisis = false;

        if (scenarioScene.IsValid() && scenarioScene.isLoaded && scenarioUnload == null)
        {
            scenarioUnload = SceneManager.UnloadSceneAsync(scenarioScene);
            if (scenarioUnload == null)
                scenarioScene = default;
            else
            {
                scenarioUnload.completed += OnScenarioUnloadCompleted;
                if (scenarioUnload.isDone)
                    OnScenarioUnloadCompleted(scenarioUnload);
            }
        }
        else if (!scenarioScene.IsValid() || !scenarioScene.isLoaded)
        {
            scenarioScene = default;
        }
    }

    private void OnScenarioUnloadCompleted(AsyncOperation operation)
    {
        if (scenarioUnload != operation)
            return;
        scenarioUnload = null;
        scenarioScene = default;
        hud?.RefreshNow();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        starting = false;
        if (game == null)
            return;

        if (game.GetGameFlow() == GameFlow.Gameplay || game.GetGameFlow() == GameFlow.Pause)
            TryEndScenario();
        else if (mountedMap != null || scenarioScene.IsValid())
            ReleaseScenario();
    }

    private sealed class PreparationInitializer : IDevScenarioInitializer
    {
        private readonly Dev_ResourceController resources;

        public PreparationInitializer(Dev_ResourceController resources) => this.resources = resources;
        public string Name => "Preparation Actions";

        public GameStateResult Initialize(Dev_ScenarioInitializationContext context) =>
            context.TrySchedulePreparationWork(GrantSource, 2, ApplyGrant);

        public GameStateResult Teardown() => GameStateResult.Success();

        private GameStateResult ApplyGrant()
        {
            Dev_LedgerResult result = resources.TrySetResourceDeltas(GrantSource, Grant);
            return result.Succeeded ? GameStateResult.Success(true)
                : GameStateResult.Failure(GameStateFailureCode.InvalidArgument, result.Message);
        }
    }

    private sealed class MountedWater : IDevGameStateWaterAdapter
    {
        private readonly Func<Dev_RuntimeMap> getMap;

        public MountedWater(Func<Dev_RuntimeMap> getMap) => this.getMap = getMap;
        public string Name => "Water";

        public GameStateResult Initialize(Dev_ScenarioInitializationContext context) =>
            getMap()?.Initialize(context) ?? GameStateResult.Failure(
                GameStateFailureCode.InvalidScenario,
                "The selected scenario map prefab is missing.");

        public GameStateResult Teardown() => getMap()?.WaterLifecycle?.Teardown() ?? GameStateResult.Success();
        public GameStateResult NotifyNewRun() => getMap()?.WaterLifecycle?.NotifyNewRun() ?? GameStateResult.Success();
        public GameStateResult NotifyGameFlowChanged(GameFlow flow) =>
            getMap()?.WaterLifecycle?.NotifyGameFlowChanged(flow) ?? GameStateResult.Success();
        public GameStateResult NotifyGamePhaseChanged(GamePhase phase) =>
            getMap()?.WaterLifecycle?.NotifyGamePhaseChanged(phase) ?? GameStateResult.Success();
        public GameStateResult NotifyCompletedPreparationTurn(int turns) =>
            getMap()?.WaterLifecycle?.NotifyCompletedPreparationTurn(turns) ?? GameStateResult.Success();
        public GameStateResult NotifyCrisisTimeStarted() =>
            getMap()?.WaterLifecycle?.NotifyCrisisTimeStarted() ?? GameStateResult.Success();
        public GameStateResult NotifyCrisisTimeAdvanced(float duration) =>
            getMap()?.WaterLifecycle?.NotifyCrisisTimeAdvanced(duration) ?? GameStateResult.Success();
        public GameStateResult NotifyCrisisTimeStopped() =>
            getMap()?.WaterLifecycle?.NotifyCrisisTimeStopped() ?? GameStateResult.Success();
    }
}
