using System;
using System.Collections.Generic;
using FloodGame.Dev.GameState;
using FloodGame.Dev.InputSystem;
using FloodGame.Dev.ToolSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

/// <summary>
/// Scenario-owned runtime map root. It wires the existing Water lifecycle, map input,
/// camera controls, and Shelter tool around the selected immutable MapDef.
/// </summary>
[DisallowMultipleComponent]
public sealed class Dev_RuntimeMap : MonoBehaviour
{
    private const string RuntimeShelterZone = "runtime-shelter-zone";

    [Header("Runtime Components")]
    [SerializeField] private WaterLifecycleCoordinator waterLifecycle;
    [SerializeField] private WaterController waterController;
    [SerializeField] private Dev_WaterModifierProvider waterModifierProvider;
    [SerializeField] private ShelterController shelterController;
    [SerializeField] private Camera mapCamera;

    [Header("Camera Controls")]
    [SerializeField, Min(0f)] private float panUnitsPerSecond = 8f;
    [SerializeField, Min(0f)] private float zoomSensitivity = 0.2f;
    [SerializeField, Min(0.1f)] private float minimumOrthographicSize = 4f;
    [SerializeField, Min(0.1f)] private float maximumOrthographicSize = 40f;

    private Dev_GameStateController _game;
    private InputActionAsset _mapActions;
    private Func<Vector2, bool> _blocksMapAt;
    private MapDef _map;
    private Dev_MapInputController _mapInput;
    private Dev_ToolController _toolController;
    private TileMapData _candidateMapData;
    private ZoneController _zoneController;
    private ZoneBaselineRiskController _baselineRiskController;
    private JsonMapLoader _zoneLoader;
    private Vector2 _keyboardPan;
    private bool _requireNeutralPan;
    private bool _bound;
    private bool _initialized;

    public WaterController Water => waterController;
    public ShelterController Shelter => shelterController;
    public WaterLifecycleCoordinator WaterLifecycle => waterLifecycle;
    public Dev_MapInputController MapInput => _mapInput;

    public void Bind(
        Dev_GameStateController game,
        Dev_ModifierController modifiers,
        InputActionAsset mapActions,
        Func<Vector2, bool> blocksMapAt,
        MapDef map)
    {
        if (_bound)
            Unbind();

        if (game == null)
            throw new ArgumentNullException(nameof(game));
        if (modifiers == null)
            throw new ArgumentNullException(nameof(modifiers));
        if (mapActions == null)
            throw new ArgumentNullException(nameof(mapActions));
        if (blocksMapAt == null)
            throw new ArgumentNullException(nameof(blocksMapAt));
        if (map == null)
            throw new ArgumentNullException(nameof(map));

        if (waterLifecycle == null || waterController == null || waterModifierProvider == null ||
            shelterController == null || mapCamera == null)
        {
            throw new InvalidOperationException("Runtime map Water, Shelter, modifier-provider, and camera references must be assigned.");
        }

        _game = game;
        _mapActions = mapActions;
        _blocksMapAt = blocksMapAt;
        _map = map;
        _bound = true;

        // Water asks for modifiers during its initializer, so bind this before any lifecycle call.
        waterModifierProvider.Bind(modifiers);
    }

    public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
    {
        if (!_bound)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.InvalidTransition,
                "Runtime map must be bound before scenario initialization.");
        }

        if (_initialized)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.RedundantRequest,
                "Runtime map is already initialized for this run.");
        }

        try
        {
            if (context?.Scenario is not Dev_WaterScenarioConfiguration scenario || scenario.Map != _map)
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidScenario,
                    "Runtime map does not match the selected Water scenario map.");
            }

            GameStateResult waterResult = waterLifecycle.Initialize(context);
            if (!waterResult.Succeeded)
                return waterResult;

            if (!TryCreateShelterCandidateData(_map, waterController, out _candidateMapData, out string error))
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.WaterAdapterFailed,
                    "Water initialized, but Shelter candidate data could not be prepared: " + error);
            }

            if (!shelterController.ConfigureCandidateData(_candidateMapData, PopulateLegacyCandidateMap))
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InitializerFailed,
                    "Shelter could not build a valid candidate from the selected MapDef.");
            }

            _zoneController = GetComponentInChildren<ZoneController>(true);
            _zoneLoader = GetComponentInChildren<JsonMapLoader>(true);
            if (_zoneController != null && _zoneLoader != null)
            {
                PopulateLegacyCandidateMap(_zoneLoader);
                _zoneController.Configure(
                    _candidateMapData,
                    shelterController.PlacementTilemap,
                    _zoneLoader,
                    true);
                _baselineRiskController = _zoneController.GetComponent<ZoneBaselineRiskController>();
                if (_baselineRiskController == null)
                    _baselineRiskController = _zoneController.gameObject.AddComponent<ZoneBaselineRiskController>();
                _baselineRiskController.ConfigureScenarioSources(
                    _zoneController,
                    _zoneLoader,
                    _candidateMapData,
                    shelterController.PlacementTilemap);
                if (!_zoneController.InitializeScenarioZones())
                    return GameStateResult.Failure(
                        GameStateFailureCode.InitializerFailed,
                        "Zone data could not be initialized for the selected map.");
            }

            FrameMap();

            _mapInput = new Dev_MapInputController(_mapActions, _game, () => mapCamera.pixelRect);
            ZoneHoverInputController zoneHover = GetComponentInChildren<ZoneHoverInputController>(true);
            zoneHover?.BindSharedPointer(GetMapPointerPosition, HasMapPointerPosition, _blocksMapAt);
            HoverTileTooltip tileTooltip = GetComponentInChildren<HoverTileTooltip>(true);
            tileTooltip?.BindSharedPointer(GetMapPointerPosition, HasMapPointerPosition, _blocksMapAt);
            ZoneOutlineVisibilityController outlinePolicy = GetComponentInChildren<ZoneOutlineVisibilityController>(true);
            outlinePolicy?.BindCommittedToolState(() => _game != null &&
                _game.GetToolState() == ToolState.BarrierPlacement);
            _toolController = new Dev_ToolController(
                _game,
                _mapInput,
                new Dictionary<ToolState, IDevMapToolHandler>
                {
                    [ToolState.ShelterPlacement] = new Dev_ShelterToolHandler(shelterController),
                },
                _blocksMapAt);

            _mapInput.PanChanged += OnKeyboardPanChanged;
            _mapInput.Zoomed += OnZoomed;
            _game.OnGameFlowChanged += OnGameFlowChanged;
            _game.OnGamePhaseChanged += OnGamePhaseChanged;
            _mapInput.Enable();
            _toolController.Enable();
            _initialized = true;
            return GameStateResult.Success(true);
        }
        catch (Exception exception)
        {
            Unbind();
            return GameStateResult.Failure(
                GameStateFailureCode.InitializerFailed,
                "Runtime map initialization failed: " + exception.Message);
        }
    }

    private void FrameMap()
    {
        Tilemap terrain = shelterController.PlacementTilemap;
        TilemapRenderer renderer = terrain != null ? terrain.GetComponent<TilemapRenderer>() : null;
        if (renderer == null || !mapCamera.orthographic)
            return;

        Bounds bounds = renderer.bounds;
        Vector3 center = bounds.center;
        center.z = mapCamera.transform.position.z;
        mapCamera.transform.position = center;
        float aspect = Mathf.Max(0.01f, mapCamera.aspect);
        mapCamera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect) * 1.15f;
        mapCamera.orthographicSize = Mathf.Max(minimumOrthographicSize, mapCamera.orthographicSize);
    }

    public GameStateResult TryActivateShelter()
    {
        if (!_initialized || _toolController == null)
        {
            return GameStateResult.Failure(
                GameStateFailureCode.InvalidTransition,
                "Shelter placement is unavailable before the runtime map is initialized.");
        }

        return _toolController.TryActivate(ToolState.ShelterPlacement);
    }

    public void Unbind()
    {
        _toolController?.Dispose();
        _toolController = null;

        if (_mapInput != null)
        {
            _mapInput.PanChanged -= OnKeyboardPanChanged;
            _mapInput.Zoomed -= OnZoomed;
            _mapInput.Dispose();
            _mapInput = null;
        }

        if (_game != null)
        {
            _game.OnGameFlowChanged -= OnGameFlowChanged;
            _game.OnGamePhaseChanged -= OnGamePhaseChanged;
        }

        ClearRunOwnedMapData();
        if (_zoneController != null)
            _zoneController.ClearScenarioZones();
        _zoneController = null;
        _baselineRiskController = null;
        _zoneLoader = null;
        _initialized = false;
        _bound = false;
        _game = null;
        _mapActions = null;
        _blocksMapAt = null;
        _map = null;
        _keyboardPan = Vector2.zero;
        _requireNeutralPan = false;
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Update()
    {
        if (!_initialized || mapCamera == null)
            return;

        if (_mapInput == null || !_mapInput.IsMapInputEnabled())
        {
            _keyboardPan = Vector2.zero;
            return;
        }

        if (_mapInput.TryGetPointerPosition(out Vector2 pointer) &&
            _blocksMapAt != null && _blocksMapAt(pointer))
            return;

        Vector2 direction = _keyboardPan + _mapInput.GetEdgePanDirection();
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        if (direction.sqrMagnitude <= 0f)
            return;

        float scale = panUnitsPerSecond * Mathf.Max(0.1f, mapCamera.orthographicSize / 5f);
        mapCamera.transform.position += new Vector3(direction.x, direction.y, 0f) * scale * Time.unscaledDeltaTime;
    }

    private void OnKeyboardPanChanged(Vector2 direction)
    {
        if (_requireNeutralPan)
        {
            if (direction.sqrMagnitude > 0f)
                return;

            _requireNeutralPan = false;
        }

        _keyboardPan = direction;
    }

    private void OnGameFlowChanged(GameFlowChangedEventArgs args)
    {
        if (args.Previous == GameFlow.Gameplay && args.Current != GameFlow.Gameplay)
        {
            _keyboardPan = Vector2.zero;
            _requireNeutralPan = true;
        }
    }

    private void OnGamePhaseChanged(GamePhaseChangedEventArgs args)
    {
        if (args.Current == GamePhase.Scoring)
        {
            _keyboardPan = Vector2.zero;
            _requireNeutralPan = true;
        }
    }

    private void OnZoomed(float delta)
    {
        if (mapCamera == null || !mapCamera.orthographic || _blocksMapAt == null || _mapInput == null ||
            !_mapInput.TryGetPointerPosition(out Vector2 pointer) || _blocksMapAt(pointer))
        {
            return;
        }

        float wheelSteps = Mathf.Clamp(delta / 120f, -10f, 10f);
        float factor = Mathf.Exp(-wheelSteps * zoomSensitivity);
        mapCamera.orthographicSize = Mathf.Clamp(
            mapCamera.orthographicSize * factor,
            minimumOrthographicSize,
            Mathf.Max(minimumOrthographicSize, maximumOrthographicSize));
    }

    private bool TryCreateShelterCandidateData(
        MapDef map,
        WaterController controller,
        out TileMapData mapData,
        out string error)
    {
        mapData = null;
        error = null;

        if (map == null || controller == null || !controller.IsInitialized)
        {
            error = "MapDef and initialized Water Controller are required.";
            return false;
        }

        if (map.Width <= 0 || map.Height <= 0 || map.Width > 256 || map.Height > 256)
        {
            error = "The legacy Shelter fixture supports positive map dimensions up to 256 by 256.";
            return false;
        }

        mapData = ScriptableObject.CreateInstance<TileMapData>();
        mapData.name = "Runtime Shelter Map Data";
        mapData.N = Mathf.Max(map.Width, map.Height);

        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                Vector2Int cellPosition = map.Origin + new Vector2Int(x, y);
                if (!map.TryGetCell(cellPosition, out MapCellDef cell))
                    continue;

                string category = cell.Terrain != null ? cell.Terrain.TerrainId : "land";
                if (cell.IsInitialWaterBody || cell.InitialWaterDepth > 0f)
                    category = "water";

                mapData.Set(new Vector2Int(x, y), new TileInstance
                {
                    category = category,
                    geoid = RuntimeShelterZone,
                    elevation = cell.Elevation,
                    waterHeight = controller.GetWaterDepth(cellPosition),
                });
            }
        }

        return true;
    }

    private void PopulateLegacyCandidateMap(JsonMapLoader loader)
    {
        if (loader == null || _map == null)
            throw new InvalidOperationException("Shelter legacy map fixture is unavailable.");

        int width = _map.Width;
        int height = _map.Height;
        loader.payload = new JsonMapLoader.TilemapDoc { rows = height, cols = width };
        loader.rows = height;
        loader.cols = width;
        loader.popGrid = new int[height, width];
        loader.geoidGrid = new string[height, width];
        loader.catGrid = new string[height, width];
        loader.cellToRC ??= new Dictionary<Vector3Int, Vector2Int>();
        loader.cellToRC.Clear();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2Int mapPosition = _map.Origin + new Vector2Int(x, y);
                if (!_map.TryGetCell(mapPosition, out MapCellDef cell))
                    continue;

                loader.geoidGrid[y, x] = RuntimeShelterZone;
                loader.catGrid[y, x] = cell.IsInitialWaterBody || cell.InitialWaterDepth > 0f
                    ? "water"
                    : cell.Terrain != null ? cell.Terrain.TerrainId : "land";
                loader.cellToRC[new Vector3Int(mapPosition.x, mapPosition.y, 0)] = new Vector2Int(y, x);
            }
        }
    }

    private void ClearRunOwnedMapData()
    {
        shelterController?.ClearCandidateData();

        if (_candidateMapData != null)
        {
            if (Application.isPlaying)
                Destroy(_candidateMapData);
            else
                DestroyImmediate(_candidateMapData);
            _candidateMapData = null;
        }
    }

    private Vector2 GetMapPointerPosition() => _mapInput != null &&
        _mapInput.TryGetPointerPosition(out Vector2 position) ? position : Vector2.zero;

    private bool HasMapPointerPosition() => _mapInput != null &&
        _mapInput.TryGetPointerPosition(out _);
}
