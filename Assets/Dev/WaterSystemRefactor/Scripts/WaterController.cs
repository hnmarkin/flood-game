using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using FloodGame.Dev.GameState;

/// <summary>
/// Public interface for live Dev water. It owns runtime state, profile transitions,
/// simulated-time stepping, modifier resolution, and immutable projection inputs.
/// </summary>
public class WaterController : MonoBehaviour
{
    [Header("Map Definition")]
    [FormerlySerializedAs("mapData")]
    [SerializeField] private MapDef mapDef;

    [Header("Scenario Definition")]
    [FormerlySerializedAs("scenarioConfig")]
    [SerializeField] private ScenarioDef scenarioDef;
    [SerializeField] private WaterConfigurationMode configurationMode = WaterConfigurationMode.DevDefaultsWithWarnings;

    [Header("Modifier Contract")]
    [Tooltip("Must implement IWaterModifierProvider. Production refuses defaults.")]
    [SerializeField] private MonoBehaviour modifierProviderBehaviour;

    [Header("Rendering")]
    [SerializeField] private WaterRenderer waterRenderer;

    [Header("Lifecycle")]
    [SerializeField] private bool initializeOnStart = true;
    [SerializeField] private bool startOnPlay;

    [Header("Simulation Stepping")]
    [SerializeField] private WaterStepMode stepMode = WaterStepMode.Automatic;
    [Min(0.05f)] [SerializeField] private float autoStepInterval = 0.5f;
    [Tooltip("Dev-only test input until the project input system exists.")]
    [SerializeField] private bool spaceKeyStepsWhenManual = true;

    [Header("Storm Intensity")]
    [SerializeField, Range(0f, 100f)] private float startingStormPercent = 70f;
    [SerializeField] private bool stormCanOnlyIncrease = true;
    [SerializeField, Min(0.01f)] private float maxWaterHeightForFullStorm = 1.0f;
    [SerializeField, Min(0f)] private float floodedTileWaterThreshold = 0.01f;

    private MapAccessor _mapAccessor;
    private Dev_WaterScenarioConfiguration _selectedScenario;
    private WaterState _runtimeState;
    private WaterPhysics _engine;
    private WaterPhysicsBarrier _barrierGrid;
    private readonly Dictionary<BarrierEdgeKey, WaterBarrierEdge> _committedBarrierEdges = new Dictionary<BarrierEdgeKey, WaterBarrierEdge>();
    private WaterSimulationSettings _resolvedSettings;
    private WaterSourceSpec[] _resolvedContinuousSources = Array.Empty<WaterSourceSpec>();
    private WaterProfileStage _activeProfileStage;
    private GameFlow _gameFlow = GameFlow.Loading;
    private GamePhase _gamePhase = GamePhase.Preparation;
    private float _autoStepTimer;
    private double _pendingCrisisSeconds;
    private bool _initialized;
    private bool _simulationRunning;
    private bool _hasStartedSimulationThisRun;
    private ulong _simulationRunId;
    private WaterStepSummary _lastSummary;
    private float _stormIntensityPercent = 70f;

    public event Action<WaterController> OnWaterSimulationReset;
    public event Action<WaterController> OnWaterSimulationStarted;
    public event Action<WaterStepSummary> OnWaterSimulationStepped;
    public event Action<float> OnStormIntensityChanged;

    public bool IsInitialized => _initialized;
    public bool IsSimulationRunning => _simulationRunning;
    public bool HasStartedSimulationThisRun => _hasStartedSimulationThisRun;
    /// <summary>Changes only after a successful new-run reset, including while listeners are disabled.</summary>
    public ulong SimulationRunId => _simulationRunId;
    public WaterProfileStage ActiveProfileStage => _activeProfileStage;
    public GamePhase GamePhase => _gamePhase;
    internal bool CanAdvanceCrisis => _gameFlow == GameFlow.Gameplay && _gamePhase == GamePhase.Crisis;
    public float StormIntensityPercent => _stormIntensityPercent;
    private ScenarioDef BoundScenario => _selectedScenario == null ? scenarioDef : _selectedScenario.WaterScenario;

    private void Start()
    {
        if (!SupportsStandaloneStepping)
            return;

        if (initializeOnStart)
            InitializeRuntimeState();

        if (startOnPlay)
            BeginSimulation();
    }

    private void Update()
    {
        if (!SupportsStandaloneStepping)
            return;

        if (!_simulationRunning)
            return;

        if (stepMode == WaterStepMode.Manual)
        {
            if (spaceKeyStepsWhenManual && Input.GetKeyDown(KeyCode.Space))
                StepSimulation();
            return;
        }

        _autoStepTimer += Time.deltaTime;
        if (_autoStepTimer < autoStepInterval)
            return;

        _autoStepTimer = 0f;
        StepSimulation();
    }

    private void OnValidate()
    {
        autoStepInterval = Mathf.Max(0.05f, autoStepInterval);
        startingStormPercent = Mathf.Clamp(startingStormPercent, 0f, 100f);
        maxWaterHeightForFullStorm = Mathf.Max(0.01f, maxWaterHeightForFullStorm);
        floodedTileWaterThreshold = Mathf.Max(0f, floodedTileWaterThreshold);
    }

    public bool CanStartSimulation()
    {
        MapDef map = _selectedScenario == null ? mapDef : _selectedScenario.Map;
        return map != null && (BoundScenario != null || configurationMode == WaterConfigurationMode.DevDefaultsWithWarnings);
    }

    private bool SupportsStandaloneStepping =>
        configurationMode != WaterConfigurationMode.Production && _selectedScenario == null;

    /// <summary>Starts standalone Dev simulation.</summary>
    public bool BeginSimulation()
    {
        if (configurationMode == WaterConfigurationMode.Production)
        {
            Debug.LogError("[WaterController] Production Crisis simulation must start through its lifecycle coordinator.");
            return false;
        }

        return SupportsStandaloneStepping && EnsureInitialized() && StartSimulation();
    }

    internal bool BeginCrisisSimulation()
    {
        return CanAdvanceCrisis && _initialized && StartSimulation();
    }

    private bool StartSimulation()
    {
        if (_simulationRunning)
            return false;

        _simulationRunning = true;
        _autoStepTimer = 0f;
        if (!_hasStartedSimulationThisRun)
        {
            _hasStartedSimulationThisRun = true;
            OnWaterSimulationStarted?.Invoke(this);
        }

        return true;
    }

    public void PauseSimulation()
    {
        if (!_simulationRunning)
            return;

        _simulationRunning = false;
    }

    public bool ResumeSimulation()
    {
        return BeginSimulation();
    }

    internal void EndCrisisSimulation()
    {
        PauseSimulation();
        _pendingCrisisSeconds = 0;
    }

    public bool ResetSimulation()
    {
        _simulationRunning = false;
        _autoStepTimer = 0f;
        _pendingCrisisSeconds = 0;

        bool initialized = InitializeRuntimeState(_selectedScenario, resetStartedRun: true);
        return initialized;
    }

    /// <summary>Releases live scenario state so a Game State teardown cannot retain a prior run.</summary>
    public bool TeardownRuntimeState()
    {
        _simulationRunning = false;
        _autoStepTimer = 0f;
        _pendingCrisisSeconds = 0;
        _initialized = false;
        waterRenderer?.Initialize(null, null);
        _selectedScenario = null;
        _mapAccessor = null;
        _runtimeState = null;
        _engine = null;
        _barrierGrid = null;
        _committedBarrierEdges.Clear();
        _resolvedSettings = null;
        _resolvedContinuousSources = Array.Empty<WaterSourceSpec>();
        _activeProfileStage = WaterProfileStage.Baseline;
        _gameFlow = GameFlow.MainMenu;
        _gamePhase = GamePhase.Preparation;
        _lastSummary = default;
        return true;
    }

    /// <summary>Receives Game Flow changes; it does not create or own the Game Flow state machine.</summary>
    public void SetGameFlow(GameFlow gameFlow)
    {
        _gameFlow = gameFlow;
    }

    /// <summary>Receives Game Phase changes; it does not create or own the Game Phase state machine.</summary>
    public bool SetGamePhase(GamePhase gamePhase)
    {
        if (gamePhase == GamePhase.Crisis && _activeProfileStage != WaterProfileStage.Crisis)
        {
            if (!TryApplyProfile(WaterProfileStage.Crisis))
                return false;
        }

        _gamePhase = gamePhase;
        return true;
    }

    /// <summary>Runs normal physics for an explicit amount of simulated time using the preliminary profile.</summary>
    public bool RunPreliminaryFlooding(float simulatedDuration)
    {
        if (_selectedScenario != null && _gamePhase != GamePhase.Preparation)
            return false;

        if (!IsFinitePositive(simulatedDuration))
        {
            Debug.LogError("[WaterController] Preliminary flooding requires a finite positive simulated duration.");
            return false;
        }

        if (!EnsureInitialized() ||
            !TryResolveProfile(BoundScenario, WaterProfileStage.Preliminary, out WaterSimulationSettings settings,
                out WaterSourceSpec[] sources))
            return false;

        WaterState projectionState = _runtimeState.Clone();
        WaterPhysicsBarrier projectionBarrier = _barrierGrid.Clone();
        WaterPhysics projectionEngine = _engine.CloneForState(projectionState, projectionBarrier);
        projectionEngine.Reconfigure(settings);

        List<WaterStepSummary> summaries = new List<WaterStepSummary>();
        if (!RunSimulationForDuration(projectionEngine, sources, simulatedDuration, summaries))
            return false;

        _runtimeState = projectionState;
        _barrierGrid = projectionBarrier;
        _engine = projectionEngine;
        _resolvedSettings = settings;
        _resolvedContinuousSources = sources;
        _activeProfileStage = WaterProfileStage.Preliminary;
        RefreshStormIntensity();

        if (summaries.Count > 0)
        {
            _lastSummary = summaries[summaries.Count - 1];
            OnWaterSimulationStepped?.Invoke(_lastSummary);
        }

        waterRenderer?.Initialize(_runtimeState, _mapAccessor);

        return true;
    }

    public bool TryGetPreliminaryFlooding(out WaterPreliminaryFloodingConfig configuration)
    {
        configuration = null;
        ScenarioDef scenario = BoundScenario;
        return scenario != null && scenario.TryGetPreliminaryFlooding(out configuration, out _);
    }

    /// <summary>Runs complete normal microsteps without changing Game State turn or action progress.</summary>
    internal bool TryAdvanceCrisisSimulation(float simulatedDuration)
    {
        if (!_simulationRunning || !_initialized || _engine == null || !CanAdvanceCrisis ||
            !IsFinitePositive(simulatedDuration) || !TryResolveModifiers(out WaterModifierSnapshot modifiers))
            return false;

        WaterModifierSnapshot stepModifiers = modifiers;
        stepModifiers.EventPacing = 1f;
        float stepSize = _engine.GetSimulationStepDuration(stepModifiers);
        if (!IsFinitePositive(stepSize))
            return false;

        // WaterPhysics clamps its timestep to this minimum. Carry smaller clock deltas between ticks.
        const float minimumStep = 0.0001f;
        double remaining = _pendingCrisisSeconds + simulatedDuration;
        if (remaining < minimumStep)
        {
            _pendingCrisisSeconds = remaining;
            return true;
        }

        double stepCount = Math.Ceiling(remaining / stepSize);
        if (stepCount > 100000)
            return false;

        _pendingCrisisSeconds = 0;
        int steps = (int)stepCount;
        for (int i = 0; i < steps; i++)
        {
            float delta = (float)(remaining / (steps - i));
            StepSimulation(delta, modifiers);
            remaining -= delta;
        }
        return true;
    }

    public bool StepSimulation()
    {
        if (!SupportsStandaloneStepping || !EnsureInitialized())
            return false;

        if (!TryResolveModifiers(out WaterModifierSnapshot modifiers))
            return false;

        return StepSimulation(_engine.GetSimulationStepDuration(modifiers), modifiers);
    }

    public WaterStepSummary GetLastStepSummary()
    {
        return _lastSummary;
    }

    public float GetWaterDepth(Vector2Int tileCell)
    {
        return _runtimeState != null ? _runtimeState.GetWaterDepth(tileCell) : 0f;
    }

    /// <summary>
    /// Reads water depth for an existing absolute map cell without initializing
    /// the simulation. A successful zero depth is a valid dry-cell sample.
    /// </summary>
    public bool TryGetWaterDepth(Vector2Int tileCell, out float depth)
    {
        depth = 0f;
        if (!_initialized || _runtimeState == null ||
            !_runtimeState.TryTileToSim(tileCell, out int simX, out int simY) ||
            !_runtimeState.HasMapCellAtSim(simX, simY))
            return false;

        depth = _runtimeState.Water[simX, simY];
        return true;
    }

    public bool TrySetWaterDepth(Vector2Int tileCell, float depth)
    {
        if (_runtimeState == null || !IsFiniteNonNegative(depth))
            return false;

        float clampedDepth = _resolvedSettings != null && _resolvedSettings.maxWaterDepth > 0f
            ? Mathf.Min(depth, _resolvedSettings.maxWaterDepth)
            : depth;

        if (!_runtimeState.TrySetWaterDepth(tileCell, clampedDepth))
            return false;

        waterRenderer?.ApplyDirty();
        RefreshStormIntensity();
        return true;
    }

    public bool TrySetTerrainElevation(Vector2Int tileCell, float elevation)
    {
        if (_runtimeState == null || !IsFiniteNonNegative(elevation) ||
            !_runtimeState.TryTileToSim(tileCell, out int simX, out int simY) ||
            !_runtimeState.HasMapCellAtSim(simX, simY))
            return false;

        _runtimeState.Terrain[simX, simY] = elevation;
        _runtimeState.MarkDirtyBySim(simX, simY);
        waterRenderer?.ApplyDirty();
        return true;
    }

    public bool TrySetBarrierX(Vector2Int rightTileCell, float height, float seepage = 0f)
    {
        return _runtimeState != null && _runtimeState.TryTileToSim(rightTileCell, out int simX, out int simY) &&
               _barrierGrid.TrySetBarrierX(simX, simY, height, seepage);
    }

    public bool TrySetBarrierY(Vector2Int upperTileCell, float height, float seepage = 0f)
    {
        return _runtimeState != null && _runtimeState.TryTileToSim(upperTileCell, out int simX, out int simY) &&
               _barrierGrid.TrySetBarrierY(simX, simY, height, seepage);
    }

    /// <summary>Atomically commits a complete placement batch and retains it across runtime rebuilds.</summary>
    public bool TryCommitBarrierBatch(IReadOnlyList<WaterBarrierEdge> edges)
    {
        if (!_initialized || _runtimeState == null || _barrierGrid == null || edges == null || edges.Count == 0)
            return false;

        var stagedEdges = new List<ResolvedBarrierEdge>(edges.Count);
        foreach (WaterBarrierEdge edge in edges)
        {
            if (!TryResolveBarrierEdge(_runtimeState, _barrierGrid, edge, out int simX, out int simY))
                return false;
            stagedEdges.Add(new ResolvedBarrierEdge(edge, simX, simY));
        }

        foreach (ResolvedBarrierEdge resolved in stagedEdges)
        {
            WaterBarrierEdge edge = resolved.Edge;
            if (edge.IsXAxis)
                _barrierGrid.TrySetBarrierX(resolved.SimX, resolved.SimY, edge.Height, edge.Seepage);
            else
                _barrierGrid.TrySetBarrierY(resolved.SimX, resolved.SimY, edge.Height, edge.Seepage);
            _committedBarrierEdges[new BarrierEdgeKey(edge.IsXAxis, edge.TileCell)] = edge;
        }
        return true;
    }

    public bool TryGetBarrierX(Vector2Int rightTileCell, out float height, out float seepage)
    {
        return TryGetBarrier(rightTileCell, true, out height, out seepage);
    }

    public bool TryGetBarrierY(Vector2Int upperTileCell, out float height, out float seepage)
    {
        return TryGetBarrier(upperTileCell, false, out height, out seepage);
    }

    private bool TryGetBarrier(Vector2Int tileCell, bool isXAxis, out float height, out float seepage)
    {
        height = 0f;
        seepage = 0f;
        if (!_initialized || _runtimeState == null || _barrierGrid == null ||
            !_runtimeState.TryTileToSim(tileCell, out int simX, out int simY))
            return false;

        bool blocked = isXAxis ? _barrierGrid.IsBlockedX(simX, simY) : _barrierGrid.IsBlockedY(simX, simY);
        if (!blocked)
            return true;
        height = isXAxis ? _barrierGrid.GetBarrierHeightX(simX, simY) : _barrierGrid.GetBarrierHeightY(simX, simY);
        seepage = isXAxis ? _barrierGrid.GetSeepageX(simX, simY) : _barrierGrid.GetSeepageY(simX, simY);
        return true;
    }

    /// <summary>Projects a cloned current state with the active profile only; live state is never mutated.</summary>
    public bool TryBuildProjection(float simulatedDuration, out WaterProjection projection)
    {
        projection = null;
        if (!_initialized || _runtimeState == null || _engine == null || !IsFiniteNonNegative(simulatedDuration) ||
            !TryResolveModifiers(out WaterModifierSnapshot modifiers))
            return false;

        WaterState projectionState = _runtimeState.Clone();
        WaterPhysics projectionEngine = _engine.CloneForState(projectionState, _barrierGrid.Clone());

        float remaining = simulatedDuration;
        int safetyLimit = 100000;
        while (remaining > 0.0001f && safetyLimit-- > 0)
        {
            float deltaTime = Mathf.Min(remaining, projectionEngine.GetSimulationStepDuration(modifiers));
            projectionEngine.Step(_resolvedContinuousSources, modifiers, deltaTime);
            remaining -= deltaTime;
        }

        if (safetyLimit <= 0)
            return false;

        projection = new WaterProjection(
            projectionState.Origin,
            projectionState.Width,
            projectionState.Height,
            _activeProfileStage,
            simulatedDuration,
            projectionState.CopyLogicalWaterDepths());
        return true;
    }

    public bool InitializeRuntimeState()
    {
        return InitializeRuntimeState(_selectedScenario, resetStartedRun: false);
    }

    internal bool InitializeScenario(Dev_WaterScenarioConfiguration scenario)
    {
        return InitializeRuntimeState(scenario, resetStartedRun: true, startingScenario: true);
    }

    private bool InitializeRuntimeState(
        Dev_WaterScenarioConfiguration selectedScenario,
        bool resetStartedRun,
        bool startingScenario = false)
    {
        MapDef map = selectedScenario == null ? mapDef : selectedScenario.Map;
        ScenarioDef scenario = selectedScenario == null ? scenarioDef : selectedScenario.WaterScenario;
        if (map == null)
        {
            Debug.LogError("[WaterController] Cannot initialize: MapDef is not assigned.");
            _initialized = false;
            return false;
        }

        if (configurationMode == WaterConfigurationMode.Production &&
            !map.IsValidForProduction(out string mapError))
        {
            Debug.LogError($"[WaterController] Production configuration rejected map data: {mapError}");
            _initialized = false;
            return false;
        }

        string scenarioError = scenario == null ? "scenario definition is missing" : null;
        if (configurationMode == WaterConfigurationMode.Production &&
            (scenario == null || !scenario.IsValidForProduction(out scenarioError)))
        {
            Debug.LogError($"[WaterController] Production configuration rejected scenario data: {scenarioError ?? "scenario definition is missing"}");
            _initialized = false;
            return false;
        }

        if (!TryResolveProfile(scenario, WaterProfileStage.Baseline, out WaterSimulationSettings stagedSettings,
                out WaterSourceSpec[] stagedContinuousSources))
        {
            _initialized = false;
            return false;
        }

        if (!TryResolveModifiers(out WaterModifierSnapshot modifiers))
        {
            _initialized = false;
            return false;
        }

        WaterSourceSpec[] stagedInitialSources = scenario != null
            ? scenario.CreateInitialSourceInstances()
            : Array.Empty<WaterSourceSpec>();
        MapAccessor stagedMapAccessor = new MapAccessor(map);
        WaterState stagedRuntimeState = new WaterState(stagedMapAccessor);
        WaterPhysicsBarrier stagedBarrierGrid = new WaterPhysicsBarrier();

        if (!stagedBarrierGrid.InitializeForSimulation(stagedRuntimeState.GridWidth, stagedRuntimeState.GridHeight))
        {
            return false;
        }

        IEnumerable<WaterBarrierEdge> barriersToReplay = startingScenario
            ? Array.Empty<WaterBarrierEdge>()
            : _committedBarrierEdges.Values;
        foreach (WaterBarrierEdge edge in barriersToReplay)
        {
            if (!TryResolveBarrierEdge(stagedRuntimeState, stagedBarrierGrid, edge, out int simX, out int simY))
            {
                Debug.LogError($"[WaterController] Cannot replay committed barrier at absolute cell {edge.TileCell}; reset was not published.");
                return false;
            }

            bool replayed = edge.IsXAxis
                ? stagedBarrierGrid.TrySetBarrierX(simX, simY, edge.Height, edge.Seepage)
                : stagedBarrierGrid.TrySetBarrierY(simX, simY, edge.Height, edge.Seepage);
            if (!replayed)
            {
                Debug.LogError($"[WaterController] Cannot replay committed barrier at absolute cell {edge.TileCell}; reset was not published.");
                return false;
            }
        }

        WaterPhysics stagedEngine = new WaterPhysics(stagedMapAccessor, stagedBarrierGrid);
        stagedEngine.Initialize(stagedRuntimeState, stagedSettings);
        stagedEngine.ApplyInitialSources(stagedInitialSources, modifiers);
        stagedEngine.InitializeActiveRegion();

        if (startingScenario)
        {
            _committedBarrierEdges.Clear();
            _simulationRunning = false;
            _autoStepTimer = 0f;
            _pendingCrisisSeconds = 0;
            _gamePhase = GamePhase.Preparation;
        }

        _selectedScenario = selectedScenario;
        _mapAccessor = stagedMapAccessor;
        _runtimeState = stagedRuntimeState;
        _barrierGrid = stagedBarrierGrid;
        _engine = stagedEngine;
        _resolvedSettings = stagedSettings;
        _resolvedContinuousSources = stagedContinuousSources;
        _activeProfileStage = WaterProfileStage.Baseline;
        _initialized = true;
        _lastSummary = default;
        if (resetStartedRun)
        {
            _hasStartedSimulationThisRun = false;
            unchecked { _simulationRunId++; }
        }

        if (waterRenderer != null)
            waterRenderer.Initialize(_runtimeState, _mapAccessor);

        _stormIntensityPercent = GetStartingStormPercent();
        RefreshStormIntensity(forceNotification: true);
        OnWaterSimulationReset?.Invoke(this);
        return true;
    }

    private bool EnsureInitialized()
    {
        return _initialized && _runtimeState != null && _engine != null || InitializeRuntimeState();
    }

    private static bool TryResolveBarrierEdge(
        WaterState state, WaterPhysicsBarrier grid, WaterBarrierEdge edge,
        out int simX, out int simY)
    {
        simX = 0;
        simY = 0;
        if (!IsFinitePositive(edge.Height) || !IsFiniteNonNegative(edge.Seepage) ||
            state == null || grid == null ||
            !state.TryTileToSim(edge.TileCell, out simX, out simY) ||
            !state.HasAuthoredMapCellAtSim(simX, simY) ||
            !state.HasAuthoredMapCellAtSim(simX - (edge.IsXAxis ? 1 : 0), simY - (edge.IsXAxis ? 0 : 1)))
            return false;

        return grid.CanSetBarrier(simX, simY, edge.Height, edge.Seepage);
    }

    private bool TryApplyProfile(WaterProfileStage stage)
    {
        if (!_initialized && !EnsureInitialized())
            return false;

        if (!TryResolveProfile(BoundScenario, stage, out WaterSimulationSettings settings, out WaterSourceSpec[] sources))
            return false;

        if (!TryResolveModifiers(out _))
            return false;

        _resolvedSettings = settings;
        _resolvedContinuousSources = sources;
        _engine.Reconfigure(_resolvedSettings);
        _activeProfileStage = stage;
        RefreshStormIntensity();
        return true;
    }

    private bool TryResolveProfile(
        ScenarioDef scenario,
        WaterProfileStage stage,
        out WaterSimulationSettings settings,
        out WaterSourceSpec[] sources)
    {
        settings = null;
        sources = Array.Empty<WaterSourceSpec>();
        string error = scenario == null ? "scenario definition is missing" : null;
        if (scenario != null && scenario.TryCreateProfile(stage, out settings, out sources, out error))
            return true;

        if (configurationMode == WaterConfigurationMode.Production)
        {
            Debug.LogError($"[WaterController] Production configuration rejected {stage} profile: {error ?? "scenario definition is missing"}");
            return false;
        }

        Debug.LogWarning($"[WaterController] Dev defaults are active because the {stage} profile is unavailable: {error ?? "scenario definition is missing"}");
        settings = new WaterSimulationSettings();
        settings.Sanitize();
        return true;
    }

    private bool TryResolveModifiers(out WaterModifierSnapshot modifiers)
    {
        IWaterModifierProvider provider = modifierProviderBehaviour as IWaterModifierProvider;
        string error = provider == null ? "provider is missing" : null;
        if (provider != null && provider.TryGetResolvedWaterModifiers(out modifiers, out error))
        {
            if (!modifiers.IsValid(out error))
            {
                if (configurationMode == WaterConfigurationMode.Production)
                {
                    Debug.LogError($"[WaterController] Production modifier provider returned invalid values: {error}");
                    modifiers = default;
                    return false;
                }

                Debug.LogWarning($"[WaterController] Dev modifier defaults are active: {error}");
                modifiers = WaterModifierSnapshot.Defaults();
                return true;
            }

            modifiers.Sanitize();
            return true;
        }

        if (configurationMode == WaterConfigurationMode.Production)
        {
            Debug.LogError($"[WaterController] Production simulation requires a resolved modifier provider: {error ?? "provider is missing or invalid"}");
            modifiers = default;
            return false;
        }

        Debug.LogWarning($"[WaterController] Dev modifier defaults are active: {error ?? "provider is missing"}");
        modifiers = WaterModifierSnapshot.Defaults();
        return true;
    }

    private bool StepSimulation(float simulatedDeltaTime, WaterModifierSnapshot modifiers)
    {
        _lastSummary = _engine.Step(_resolvedContinuousSources, modifiers, simulatedDeltaTime);
        waterRenderer?.ApplyDirty();
        RefreshStormIntensity();
        OnWaterSimulationStepped?.Invoke(_lastSummary);
        return true;
    }

    private bool RunSimulationForDuration(
        WaterPhysics engine,
        WaterSourceSpec[] continuousSources,
        float simulatedDuration,
        List<WaterStepSummary> summaries)
    {
        float remaining = simulatedDuration;
        int safetyLimit = 100000;
        while (remaining > 0.0001f && safetyLimit-- > 0)
        {
            if (!TryResolveModifiers(out WaterModifierSnapshot modifiers))
                return false;

            float deltaTime = Mathf.Min(remaining, engine.GetSimulationStepDuration(modifiers));
            WaterStepSummary summary = engine.Step(continuousSources, modifiers, deltaTime);
            remaining -= deltaTime;

            if (summaries != null)
            {
                summaries.Add(summary);
            }
            else
            {
                _lastSummary = summary;
                waterRenderer?.ApplyDirty();
                RefreshStormIntensity();
                OnWaterSimulationStepped?.Invoke(summary);
            }
        }

        if (safetyLimit <= 0)
        {
            Debug.LogError("[WaterController] Simulation duration exceeded the simulation safety limit.");
            return false;
        }

        return true;
    }

    private void RefreshStormIntensity(bool forceNotification = false)
    {
        float startingPercent = GetStartingStormPercent();
        float floodedThreshold = GetFloodedTileWaterThreshold();
        int authoredCellCount = 0;
        int floodedCellCount = 0;
        float maxObservedDepth = 0f;

        if (_initialized && _runtimeState != null && _mapAccessor != null)
        {
            Vector2Int origin = _mapAccessor.Origin;
            for (int y = 0; y < _mapAccessor.Height; y++)
            {
                for (int x = 0; x < _mapAccessor.Width; x++)
                {
                    Vector2Int tileCell = new(origin.x + x, origin.y + y);
                    if (!_mapAccessor.TryGetCell(tileCell, out MapCellDef cell) || cell == null)
                        continue;

                    authoredCellCount++;
                    float depth = 0f;
                    if (cell.Terrain != null && cell.Terrain.ParticipatesInSimulation &&
                        _runtimeState.TryTileToSim(tileCell, out int simX, out int simY) &&
                        _runtimeState.HasAuthoredMapCellAtSim(simX, simY))
                    {
                        float liveDepth = _runtimeState.Water[simX, simY];
                        depth = IsFiniteNonNegative(liveDepth) ? liveDepth : 0f;
                    }

                    maxObservedDepth = Mathf.Max(maxObservedDepth, depth);
                    if (depth > floodedThreshold)
                        floodedCellCount++;
                }
            }
        }

        float floodedCellFraction = authoredCellCount > 0
            ? Mathf.Clamp01((float)floodedCellCount / authoredCellCount)
            : 0f;
        float maxDepthFraction = Mathf.Clamp01(maxObservedDepth / GetMaxWaterHeightForFullStorm());
        float severity = Mathf.Max(floodedCellFraction, maxDepthFraction);
        float candidatePercent = Mathf.Lerp(startingPercent, 100f, severity);
        if (stormCanOnlyIncrease)
            candidatePercent = Mathf.Max(_stormIntensityPercent, candidatePercent);

        candidatePercent = Mathf.Clamp(candidatePercent, 0f, 100f);
        bool changed = !Mathf.Approximately(_stormIntensityPercent, candidatePercent);
        _stormIntensityPercent = candidatePercent;

        if (changed || forceNotification)
            OnStormIntensityChanged?.Invoke(_stormIntensityPercent);
    }

    private float GetStartingStormPercent()
    {
        return IsFinite(startingStormPercent) ? Mathf.Clamp(startingStormPercent, 0f, 100f) : 70f;
    }

    private float GetMaxWaterHeightForFullStorm()
    {
        return IsFinitePositive(maxWaterHeightForFullStorm) ? maxWaterHeightForFullStorm : 1f;
    }

    private float GetFloodedTileWaterThreshold()
    {
        return IsFiniteNonNegative(floodedTileWaterThreshold) ? floodedTileWaterThreshold : 0.01f;
    }

    private static bool IsFinitePositive(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static bool IsFiniteNonNegative(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
    }

    private readonly struct BarrierEdgeKey : IEquatable<BarrierEdgeKey>
    {
        private readonly bool _isXAxis;
        private readonly Vector2Int _tileCell;

        public BarrierEdgeKey(bool isXAxis, Vector2Int tileCell)
        {
            _isXAxis = isXAxis;
            _tileCell = tileCell;
        }

        public bool Equals(BarrierEdgeKey other) => _isXAxis == other._isXAxis && _tileCell == other._tileCell;
        public override bool Equals(object obj) => obj is BarrierEdgeKey other && Equals(other);
        public override int GetHashCode() => (_isXAxis ? 397 : 0) ^ _tileCell.GetHashCode();
    }

    private readonly struct ResolvedBarrierEdge
    {
        public ResolvedBarrierEdge(WaterBarrierEdge edge, int simX, int simY)
        {
            Edge = edge;
            SimX = simX;
            SimY = simY;
        }

        public WaterBarrierEdge Edge { get; }
        public int SimX { get; }
        public int SimY { get; }
    }
}
