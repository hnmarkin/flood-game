using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

public class ResourceBarRuntimeController : MonoBehaviour
{
    private const float MissingPublisherLookupInterval = 0.5f;
    private const string DefaultTopResourceBarName = "TopResourceBar";
    private const string DefaultTurnValueName = "TurnValue";
    private const string DefaultPopulationLabelName = "pop_label";
    private const string DefaultStormValueName = "StormValue";
    private const string DefaultStormGaugeName = "StormGauge";

    public static ResourceBarRuntimeController Instance { get; private set; }

    [Header("References")]
    [SerializeField] private UIDocument resourceBarDocument;
    [SerializeField] private TileMapData tileMapData;
    [SerializeField] private WaterController waterController;
    [SerializeField] private ShelterController shelterController;
    [SerializeField] private CommunicationController communicationTowerController;
    [SerializeField] private EvacuationController evacuationController;

    [Header("UI Element Names")]
    [SerializeField] private string topResourceBarName = DefaultTopResourceBarName;
    [SerializeField] private string turnValueName = DefaultTurnValueName;
    [SerializeField] private string populationLabelName = DefaultPopulationLabelName;
    [SerializeField] private string stormValueName = DefaultStormValueName;
    [SerializeField] private string stormGaugeName = DefaultStormGaugeName;

    [Header("Turns")]
    [SerializeField, Min(1)] private int maxTurns = 8;
    [SerializeField, Min(1)] private int currentTurn = 1;
    [SerializeField, Min(0f)] private float mitigationActionCooldownSeconds = 0.1f;
    [SerializeField] private bool advanceTurnOnShelterPlaced = true;
    [SerializeField] private bool advanceTurnOnCommunicationTowerActivated = true;
    [SerializeField] private bool advanceTurnOnWarningSent = true;
    [SerializeField] private bool advanceTurnOnEvacuationRouteSelected = true;

    [Header("Population")]
    [SerializeField] private int totalPopulation = 2000;
    [SerializeField] private bool showTotalPopulationWhenNoZoneHovered = true;
    [SerializeField] private bool autoCalculateTotalPopulationFromTileMapData = true;

    [Header("Storm")]
    [SerializeField, Min(1)] private int stormGaugeSegmentCount = 7;

    [Header("Events")]
    [SerializeField] private UnityEvent<int> onTurnChanged;
    [SerializeField] private UnityEvent<float> onStormChanged;

    [Header("Debug")]
    [SerializeField] private bool autoFindMissingReferences = true;
    [SerializeField] private bool debugLogs = true;

    private readonly List<VisualElement> _stormGaugeSegments = new();
    private readonly HashSet<string> _warningKeys = new();

    private Label _turnValueLabel;
    private Label _populationLabel;
    private Label _stormValueLabel;
    private VisualElement _stormGauge;
    private ProgressBar _stormProgressBar;
    private VisualElement _resourceBarRoot;
    private Coroutine _bindingRoutine;

    private bool _hasHoveredZonePopulation;
    private int _hoveredZonePopulation;
    private float _displayedStormPercent;
    private float _lastMitigationActionRealtime = -999f;
    private float _nextGameplayControllerLookupTime;
    private string _lastMitigationActionName;
    private ShelterController _subscribedShelterController;
    private WaterController _subscribedWaterController;
    private CommunicationController _subscribedCommunicationController;
    private EvacuationController _subscribedEvacuationController;
    private bool _shelterControllerLookupAttempted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapActiveResourceBar()
    {
        UIDocument document = FindResourceBarDocumentByNames(
            DefaultTopResourceBarName,
            DefaultTurnValueName,
            DefaultPopulationLabelName,
            DefaultStormValueName,
            DefaultStormGaugeName);

        if (document == null)
            return;

        if (FindRuntimeControllerForDocument(document) != null)
            return;

        document.gameObject.AddComponent<ResourceBarRuntimeController>();
        Debug.Log("[ResourceBarRuntimeController] Added runtime controller to ResourceBar UIDocument.");
    }

    private void Reset()
    {
        resourceBarDocument = GetComponent<UIDocument>();
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        if (Instance != null && Instance != this && debugLogs)
            Debug.LogWarning("[ResourceBarRuntimeController] Multiple runtime resource bar controllers are enabled. The newest one will receive static hover updates.");

        Instance = this;

        ResolveReferences();
        if (!isActiveAndEnabled)
            return;

        if (autoCalculateTotalPopulationFromTileMapData)
            RefreshTotalPopulationFromTileMapData();

        if (!BindUI())
            StartBindingRetry();

        SubscribeToGameplayEvents();
        if (!isActiveAndEnabled)
            return;

        SetTurn(currentTurn);
        if (!isActiveAndEnabled)
            return;

        RenderStormPercent(waterController != null ? waterController.StormIntensityPercent : _displayedStormPercent, forceRefresh: true);
        if (!isActiveAndEnabled)
            return;

        UpdatePopulationLabel();
    }

    private void OnDisable()
    {
        StopBindingRetry();
        UnsubscribeFromGameplayEvents();

        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!isActiveAndEnabled)
            return;

        if (Time.unscaledTime >= _nextGameplayControllerLookupTime)
        {
            _nextGameplayControllerLookupTime = Time.unscaledTime + MissingPublisherLookupInterval;
            ResolveGameplayControllerReferences();
        }
        RefreshGameplaySubscriptions();
    }

    private void OnValidate()
    {
        maxTurns = Mathf.Max(1, maxTurns);
        currentTurn = Mathf.Clamp(currentTurn, 1, maxTurns);
        totalPopulation = Mathf.Max(0, totalPopulation);
        stormGaugeSegmentCount = Mathf.Max(1, stormGaugeSegmentCount);
        mitigationActionCooldownSeconds = Mathf.Max(0f, mitigationActionCooldownSeconds);
    }

    public void RefreshNow()
    {
        if (!isActiveAndEnabled)
            return;

        ResolveReferences();
        if (!isActiveAndEnabled)
            return;

        RefreshGameplaySubscriptions();
        if (!isActiveAndEnabled)
            return;

        if (!BindUI())
            StartBindingRetry();
        else
            StopBindingRetry();

        if (autoCalculateTotalPopulationFromTileMapData)
            RefreshTotalPopulationFromTileMapData();

        SetTurn(currentTurn);
        if (!isActiveAndEnabled)
            return;

        RenderStormPercent(waterController != null ? waterController.StormIntensityPercent : _displayedStormPercent, forceRefresh: true);
        if (!isActiveAndEnabled)
            return;

        UpdatePopulationLabel();
    }

    public void SetTurn(int turn)
    {
        int clampedTurn = Mathf.Clamp(turn, 1, maxTurns);
        bool changed = currentTurn != clampedTurn;

        currentTurn = clampedTurn;
        UpdateTurnLabel();

        if (changed)
        {
            onTurnChanged?.Invoke(currentTurn);
            if (!isActiveAndEnabled)
                return;
        }
    }

    public void AdvanceTurn()
    {
        SetTurn(Mathf.Min(maxTurns, currentTurn + 1));
    }

    public void RegisterMitigationAction(string actionName)
    {
        if (!isActiveAndEnabled)
            return;

        string safeActionName = string.IsNullOrWhiteSpace(actionName)
            ? "MitigationAction"
            : actionName.Trim();

        float now = Time.unscaledTime;

        if (mitigationActionCooldownSeconds > 0f &&
            now - _lastMitigationActionRealtime < mitigationActionCooldownSeconds)
        {
            if (debugLogs)
            {
                Debug.Log(
                    $"[ResourceBarRuntimeController] Ignored duplicate mitigation action '{safeActionName}' shortly after '{_lastMitigationActionName}'.");
            }

            return;
        }

        _lastMitigationActionRealtime = now;
        _lastMitigationActionName = safeActionName;

        int previousTurn = currentTurn;
        AdvanceTurn();
        if (!isActiveAndEnabled)
            return;

        if (debugLogs)
            Debug.Log($"[ResourceBarRuntimeController] Registered mitigation action '{safeActionName}'. Turn {previousTurn} -> {currentTurn}.");
    }

    public void SetHoveredZonePopulation(int population)
    {
        _hasHoveredZonePopulation = true;
        _hoveredZonePopulation = Mathf.Max(0, population);
        UpdatePopulationLabel();
    }

    public void SetHoveredZoneInfo(string zoneId, int population)
    {
        SetHoveredZonePopulation(population);
    }

    public void ClearHoveredZonePopulation()
    {
        _hasHoveredZonePopulation = false;
        _hoveredZonePopulation = 0;
        UpdatePopulationLabel();
    }

    public void SetTotalPopulation(int population)
    {
        totalPopulation = Mathf.Max(0, population);

        if (!_hasHoveredZonePopulation)
            UpdatePopulationLabel();
    }

    private void RenderStormPercent(float stormPercent, bool forceRefresh)
    {
        float clampedStormPercent = Mathf.Clamp(stormPercent, 0f, 100f);

        bool changed = !Mathf.Approximately(_displayedStormPercent, clampedStormPercent);
        _displayedStormPercent = clampedStormPercent;
        UpdateStormUI();

        if (changed || forceRefresh)
        {
            onStormChanged?.Invoke(_displayedStormPercent);
            if (!isActiveAndEnabled)
                return;
        }
    }

    private void ResolveReferences()
    {
        if (!autoFindMissingReferences)
            return;

        if (resourceBarDocument == null)
            resourceBarDocument = GetComponent<UIDocument>();

        if (resourceBarDocument == null)
            resourceBarDocument = FindResourceBarDocument();

        ResolveShelterController();
        ResolveGameplayControllerReferences();

        if (tileMapData == null)
            tileMapData = FindTileMapDataAsset();
    }

    private void ResolveShelterController()
    {
        if (shelterController != null || _shelterControllerLookupAttempted)
            return;

        _shelterControllerLookupAttempted = true;

        ShelterController localController = GetComponent<ShelterController>();
        if (localController != null && localController.isActiveAndEnabled)
        {
            shelterController = localController;
            return;
        }

        if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            return;

        ShelterController match = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (ShelterController candidate in root.GetComponentsInChildren<ShelterController>())
            {
                if (!candidate.isActiveAndEnabled)
                    continue;

                if (match != null)
                {
                    WarnOnce("shelter-controller", "[ResourceBarRuntimeController] Multiple active ShelterControllers exist in this scene. Assign shelterController explicitly; shelter placement turns are disconnected.");
                    return;
                }

                match = candidate;
            }
        }

        shelterController = match;
    }

    private bool BindUI()
    {
        _resourceBarRoot = null;
        _turnValueLabel = null;
        _populationLabel = null;
        _stormValueLabel = null;
        _stormGauge = null;
        _stormProgressBar = null;
        _stormGaugeSegments.Clear();

        if (resourceBarDocument == null)
        {
            WarnOnce("resource-document", "[ResourceBarRuntimeController] ResourceBar UIDocument is not assigned.");
            return false;
        }

        if (!TryFindCompleteResourceBar(
                resourceBarDocument,
                topResourceBarName,
                turnValueName,
                populationLabelName,
                stormValueName,
                stormGaugeName,
                out VisualElement topResourceBar,
                out Label turnLabel,
                out Label populationLabel,
                out Label stormLabel,
                out VisualElement stormGauge,
                out string error))
        {
            WarnOnce(
                $"resource-bar-incomplete-{resourceBarDocument.GetInstanceID()}-{error}",
                $"[ResourceBarRuntimeController] Could not bind the assigned ResourceBar UIDocument: {error}");
            return false;
        }

        _resourceBarRoot = topResourceBar;
        _turnValueLabel = turnLabel;
        _populationLabel = populationLabel;
        _stormValueLabel = stormLabel;
        _stormGauge = stormGauge;

        List<ProgressBar> progressBars = FindNamedElements<ProgressBar>(_resourceBarRoot, stormGaugeName);
        if (progressBars.Count == 1)
            _stormProgressBar = progressBars[0];

        CacheStormGaugeSegments();
        return true;
    }

    private void StartBindingRetry()
    {
        if (!isActiveAndEnabled || _bindingRoutine != null)
            return;

        _bindingRoutine = StartCoroutine(BindingRetryRoutine());
    }

    private IEnumerator BindingRetryRoutine()
    {
        WaitForSecondsRealtime wait = new(0.1f);
        while (isActiveAndEnabled)
        {
            if (resourceBarDocument == null && autoFindMissingReferences)
            {
                resourceBarDocument = GetComponent<UIDocument>();
                if (resourceBarDocument == null)
                    resourceBarDocument = FindResourceBarDocument(logDiagnostics: false);
            }

            if (BindUI())
            {
                _bindingRoutine = null;
                yield break;
            }

            yield return wait;
        }

        _bindingRoutine = null;
    }

    private void StopBindingRetry()
    {
        if (_bindingRoutine == null)
            return;

        StopCoroutine(_bindingRoutine);
        _bindingRoutine = null;
    }

    private static bool TryFindCompleteResourceBar(
        UIDocument document,
        string topName,
        string turnName,
        string populationName,
        string stormName,
        string gaugeName,
        out VisualElement topResourceBar,
        out Label turnLabel,
        out Label populationLabel,
        out Label stormLabel,
        out VisualElement stormGauge,
        out string error)
    {
        topResourceBar = null;
        turnLabel = null;
        populationLabel = null;
        stormLabel = null;
        stormGauge = null;

        if (document == null || document.rootVisualElement == null)
        {
            error = "the document root is unavailable";
            return false;
        }

        List<VisualElement> topMatches = FindNamedElements<VisualElement>(document.rootVisualElement, topName);
        if (topMatches.Count != 1)
        {
            error = topMatches.Count == 0
                ? $"TopResourceBar '{topName}' is missing"
                : $"TopResourceBar '{topName}' is ambiguous ({topMatches.Count} matches)";
            return false;
        }

        topResourceBar = topMatches[0];
        if (!TryFindOneNamedElement(topResourceBar, turnName, out turnLabel, out error) ||
            !TryFindOneNamedElement(topResourceBar, populationName, out populationLabel, out error) ||
            !TryFindOneNamedElement(topResourceBar, stormName, out stormLabel, out error) ||
            !TryFindOneNamedElement(topResourceBar, gaugeName, out stormGauge, out error))
        {
            return false;
        }

        error = null;
        return true;
    }

    private static bool TryFindOneNamedElement<T>(
        VisualElement root,
        string name,
        out T element,
        out string error) where T : VisualElement
    {
        List<T> matches = FindNamedElements<T>(root, name);
        element = matches.Count == 1 ? matches[0] : null;
        if (element != null)
        {
            error = null;
            return true;
        }

        string elementType = typeof(T).Name;
        error = matches.Count == 0
            ? $"{elementType} '{name}' is missing from TopResourceBar"
            : $"{elementType} '{name}' is ambiguous in TopResourceBar ({matches.Count} matches)";
        return false;
    }

    private static List<T> FindNamedElements<T>(VisualElement root, string name) where T : VisualElement
    {
        List<T> matches = new();
        CollectNamedElements(root, name, matches);
        return matches;
    }

    private static void CollectNamedElements<T>(VisualElement root, string name, List<T> matches) where T : VisualElement
    {
        if (root == null || string.IsNullOrWhiteSpace(name))
            return;

        if (root is T typedElement && root.name == name)
            matches.Add(typedElement);

        foreach (VisualElement child in root.Children())
            CollectNamedElements(child, name, matches);
    }

    private void CacheStormGaugeSegments()
    {
        _stormGaugeSegments.Clear();

        if (_stormGauge == null)
            return;

        foreach (VisualElement child in _stormGauge.Children())
        {
            if (child == null)
                continue;

            if (child.ClassListContains("gauge-segment") || _stormGauge.childCount <= stormGaugeSegmentCount)
                _stormGaugeSegments.Add(child);
        }
    }

    private void UpdateTurnLabel()
    {
        if (_turnValueLabel != null)
            _turnValueLabel.text = $"{currentTurn} / {maxTurns}";
    }

    private void UpdatePopulationLabel()
    {
        if (_populationLabel == null)
            return;

        if (_hasHoveredZonePopulation)
        {
            _populationLabel.text = $"Population: {_hoveredZonePopulation:N0}";
            return;
        }

        _populationLabel.text = showTotalPopulationWhenNoZoneHovered
            ? $"Population: {totalPopulation:N0}"
            : "Population: --";
    }

    private void UpdateStormUI()
    {
        int roundedPercent = Mathf.RoundToInt(_displayedStormPercent);

        if (_stormValueLabel != null)
            _stormValueLabel.text = $"{roundedPercent}%";

        if (_stormProgressBar != null)
        {
            _stormProgressBar.lowValue = 0f;
            _stormProgressBar.highValue = 100f;
            _stormProgressBar.value = _displayedStormPercent;
            _stormProgressBar.title = $"{roundedPercent}%";
        }

        int segmentCount = _stormGaugeSegments.Count > 0
            ? _stormGaugeSegments.Count
            : stormGaugeSegmentCount;

        int filledCount = Mathf.RoundToInt((_displayedStormPercent / 100f) * segmentCount);

        for (int i = 0; i < _stormGaugeSegments.Count; i++)
        {
            bool filled = i < filledCount;
            VisualElement segment = _stormGaugeSegments[i];

            segment.EnableInClassList("gauge-segment--filled", filled);
            segment.EnableInClassList("gauge-segment--empty", !filled);
        }
    }

    private void RefreshTotalPopulationFromTileMapData()
    {
        if (tileMapData == null)
            return;

        Dictionary<string, int> populationByGeoid = new();
        int unzonedPopulation = 0;

        int width = ResolveTileMapWidth();
        int height = ResolveTileMapHeight();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!TryGetTileInstance(x, y, out TileInstance tile) || tile == null || tile.population <= 0)
                    continue;

                string geoid = string.IsNullOrWhiteSpace(tile.geoid) ? null : tile.geoid.Trim();

                if (string.IsNullOrEmpty(geoid))
                {
                    unzonedPopulation += Mathf.Max(0, tile.population);
                    continue;
                }

                if (populationByGeoid.TryGetValue(geoid, out int currentPopulation))
                    populationByGeoid[geoid] = Mathf.Max(currentPopulation, tile.population);
                else
                    populationByGeoid.Add(geoid, tile.population);
            }
        }

        int calculatedTotalPopulation = unzonedPopulation;

        foreach (KeyValuePair<string, int> pair in populationByGeoid)
            calculatedTotalPopulation += Mathf.Max(0, pair.Value);

        if (calculatedTotalPopulation > 0)
            SetTotalPopulation(calculatedTotalPopulation);
    }

    private bool TryGetTileInstance(int x, int y, out TileInstance tile)
    {
        tile = null;

        if (tileMapData == null || x < 0 || y < 0 || x >= tileMapData.sizeX || y >= tileMapData.sizeY)
            return false;

        tile = tileMapData.Get(new Vector2Int(x, y));
        return true;
    }

    private int ResolveTileMapWidth()
    {
        if (tileMapData == null)
            return 0;

        if (tileMapData.N > 0)
            return Mathf.Min(tileMapData.N, tileMapData.sizeX);

        if (tileMapData.rangeX.y > 0)
            return Mathf.Min(tileMapData.rangeX.y, tileMapData.sizeX);

        return Mathf.Max(0, tileMapData.sizeX);
    }

    private int ResolveTileMapHeight()
    {
        if (tileMapData == null)
            return 0;

        if (tileMapData.N > 0)
            return Mathf.Min(tileMapData.N, tileMapData.sizeY);

        if (tileMapData.rangeY.y > 0)
            return Mathf.Min(tileMapData.rangeY.y, tileMapData.sizeY);

        return Mathf.Max(0, tileMapData.sizeY);
    }

    private void SubscribeToGameplayEvents()
    {
        RefreshGameplaySubscriptions();
    }

    private void UnsubscribeFromGameplayEvents()
    {
        UnsubscribeFromShelterEvents();
        UnsubscribeFromWaterEvents();
        UnsubscribeFromCommunicationEvents();
        UnsubscribeFromEvacuationEvents();
    }

    private void RefreshGameplaySubscriptions()
    {
        if (!isActiveAndEnabled)
        {
            UnsubscribeFromGameplayEvents();
            return;
        }

        RefreshShelterSubscription();
        RefreshWaterSubscription();
        RefreshCommunicationSubscription();
        RefreshEvacuationSubscription();
    }

    private void ResolveGameplayControllerReferences()
    {
        if (!autoFindMissingReferences)
            return;

        if (waterController == null)
            waterController = FindFirstObjectByType<WaterController>();

        if (communicationTowerController == null)
            communicationTowerController = FindFirstObjectByType<CommunicationController>();

        if (evacuationController == null)
            evacuationController = FindFirstObjectByType<EvacuationController>();
    }

    private void RefreshWaterSubscription()
    {
        if (!isActiveAndEnabled)
        {
            UnsubscribeFromWaterEvents();
            return;
        }

        WaterController controller = isActiveAndEnabled && waterController != null
            ? waterController
            : null;

        if (ReferenceEquals(_subscribedWaterController, controller))
            return;

        UnsubscribeFromWaterEvents();
        if (controller == null)
            return;

        controller.OnStormIntensityChanged += OnStormIntensityChanged;
        _subscribedWaterController = controller;
    }

    private void UnsubscribeFromWaterEvents()
    {
        if (!ReferenceEquals(_subscribedWaterController, null))
            _subscribedWaterController.OnStormIntensityChanged -= OnStormIntensityChanged;

        _subscribedWaterController = null;
    }

    private void RefreshCommunicationSubscription()
    {
        if (!isActiveAndEnabled)
        {
            UnsubscribeFromCommunicationEvents();
            return;
        }

        CommunicationController controller = communicationTowerController;
        if (ReferenceEquals(_subscribedCommunicationController, controller))
            return;

        UnsubscribeFromCommunicationEvents();
        if (controller == null)
            return;

        controller.OnTowerActivated += OnTowerActivated;
        controller.OnZoneWarned += OnZoneWarned;
        _subscribedCommunicationController = controller;

        if (debugLogs)
            Debug.Log("[ResourceBarRuntimeController] Hooked communication tower events.");
    }

    private void UnsubscribeFromCommunicationEvents()
    {
        if (!ReferenceEquals(_subscribedCommunicationController, null))
        {
            _subscribedCommunicationController.OnTowerActivated -= OnTowerActivated;
            _subscribedCommunicationController.OnZoneWarned -= OnZoneWarned;
        }

        _subscribedCommunicationController = null;
    }

    private void RefreshEvacuationSubscription()
    {
        if (!isActiveAndEnabled)
        {
            UnsubscribeFromEvacuationEvents();
            return;
        }

        EvacuationController controller = evacuationController;
        if (ReferenceEquals(_subscribedEvacuationController, controller))
            return;

        UnsubscribeFromEvacuationEvents();
        if (controller == null)
            return;

        controller.OnEvacuationRouteSelected += OnEvacuationRouteSelected;
        _subscribedEvacuationController = controller;

        if (debugLogs)
            Debug.Log("[ResourceBarRuntimeController] Hooked EvacuationController.OnEvacuationRouteSelected.");
    }

    private void UnsubscribeFromEvacuationEvents()
    {
        if (!ReferenceEquals(_subscribedEvacuationController, null))
            _subscribedEvacuationController.OnEvacuationRouteSelected -= OnEvacuationRouteSelected;

        _subscribedEvacuationController = null;
    }

    private void OnStormIntensityChanged(float stormPercent)
    {
        if (!isActiveAndEnabled)
            return;

        RenderStormPercent(stormPercent, forceRefresh: false);
    }

    private void RefreshShelterSubscription()
    {
        if (!isActiveAndEnabled)
        {
            UnsubscribeFromShelterEvents();
            return;
        }

        ShelterController controller = isActiveAndEnabled && shelterController != null
            ? shelterController
            : null;

        if (controller == null && isActiveAndEnabled)
        {
            WarnOnce("shelter-controller", "[ResourceBarRuntimeController] No ShelterController is assigned or uniquely resolved in this scene. Assign shelterController explicitly; shelter placement turns are disconnected.");
        }

        if (ReferenceEquals(_subscribedShelterController, controller))
            return;

        UnsubscribeFromShelterEvents();

        if (controller == null)
            return;

        controller.OnShelterPlaced += OnShelterPlaced;
        _subscribedShelterController = controller;

        if (debugLogs)
            Debug.Log("[ResourceBarRuntimeController] Hooked ShelterController.OnShelterPlaced.");
    }

    private void UnsubscribeFromShelterEvents()
    {
        // C# event cleanup also applies to Unity objects whose native instance was destroyed.
        if (!ReferenceEquals(_subscribedShelterController, null))
            _subscribedShelterController.OnShelterPlaced -= OnShelterPlaced;

        _subscribedShelterController = null;
    }

    private void OnShelterPlaced(PlacedShelterData shelter)
    {
        if (isActiveAndEnabled && advanceTurnOnShelterPlaced)
            RegisterMitigationAction("ShelterPlaced");
    }

    private void OnTowerActivated(CommunicationTowerData tower)
    {
        if (isActiveAndEnabled && advanceTurnOnCommunicationTowerActivated)
            RegisterMitigationAction("CommunicationActivated");
    }

    private void OnZoneWarned(string geoid)
    {
        if (isActiveAndEnabled && advanceTurnOnWarningSent)
            RegisterMitigationAction("CommunicationWarningSent");
    }

    private void OnEvacuationRouteSelected(SimpleEvacuationRoute route)
    {
        if (isActiveAndEnabled && advanceTurnOnEvacuationRouteSelected)
            RegisterMitigationAction("EvacuationRouteSelected");
    }

    private UIDocument FindResourceBarDocument(bool logDiagnostics = true)
    {
        return FindResourceBarDocumentByNames(
            topResourceBarName,
            turnValueName,
            populationLabelName,
            stormValueName,
            stormGaugeName,
            logDiagnostics);
    }

    private static ResourceBarRuntimeController FindRuntimeControllerForDocument(UIDocument document)
    {
        if (document == null)
            return null;

#if UNITY_2023_1_OR_NEWER
        ResourceBarRuntimeController[] controllers = Object.FindObjectsByType<ResourceBarRuntimeController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
#pragma warning disable CS0618
        ResourceBarRuntimeController[] controllers = Object.FindObjectsOfType<ResourceBarRuntimeController>(true);
#pragma warning restore CS0618
#endif

        for (int i = 0; i < controllers.Length; i++)
        {
            ResourceBarRuntimeController controller = controllers[i];
            if (controller == null)
                continue;

            UIDocument controllerDocument = controller.resourceBarDocument != null
                ? controller.resourceBarDocument
                : controller.GetComponent<UIDocument>();
            if (controllerDocument == document)
                return controller;
        }

        return null;
    }

    private static UIDocument FindResourceBarDocumentByNames(
        string topName,
        string turnName,
        string populationName,
        string stormName,
        string gaugeName,
        bool logDiagnostics = true)
    {
#if UNITY_2023_1_OR_NEWER
        UIDocument[] documents = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
#pragma warning disable CS0618
        UIDocument[] documents = Object.FindObjectsOfType<UIDocument>(false);
#pragma warning restore CS0618
#endif

        UIDocument match = null;
        int completeDocumentCount = 0;
        string firstIncompleteReason = null;
        for (int i = 0; i < documents.Length; i++)
        {
            UIDocument document = documents[i];
            if (document == null || !document.isActiveAndEnabled || !document.gameObject.activeInHierarchy)
                continue;

            if (TryFindCompleteResourceBar(
                    document, topName, turnName, populationName, stormName, gaugeName,
                    out _, out _, out _, out _, out _, out string error))
            {
                completeDocumentCount++;
                match = document;
            }
            else if (firstIncompleteReason == null && error != null &&
                     document.rootVisualElement != null &&
                     FindNamedElements<VisualElement>(document.rootVisualElement, topName).Count > 0)
            {
                firstIncompleteReason = error;
            }
        }

        if (completeDocumentCount == 1)
            return match;

        if (logDiagnostics && completeDocumentCount > 1)
            Debug.LogWarning($"[ResourceBarRuntimeController] ResourceBar discovery is ambiguous: {completeDocumentCount} active documents contain a complete '{topName}' subtree. Assign resourceBarDocument explicitly.");
        else if (logDiagnostics && firstIncompleteReason != null)
            Debug.LogWarning($"[ResourceBarRuntimeController] No active ResourceBar document is complete: {firstIncompleteReason}.");

        return null;
    }

    private TileMapData FindTileMapDataAsset()
    {
        TileMapData[] tileMaps = Resources.FindObjectsOfTypeAll<TileMapData>();

        for (int i = 0; i < tileMaps.Length; i++)
        {
            if (tileMaps[i] != null)
                return tileMaps[i];
        }

        return null;
    }

    private void WarnOnce(string key, string message)
    {
        if (_warningKeys.Add(key))
            Debug.LogWarning(message);
    }
}
