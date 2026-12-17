using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct ZoneFloodImpactResult
{
    public string geoid;
    public float floodedDepthThreshold;
    public RiskLevel riskLevel;
    public int totalTileCount;
    public int floodedTileCount;
    public float floodedFraction;
    public float averageWaterDepth;
    public float maxWaterDepth;
    public int rawPopulation;
    public float estimatedAssetValue;
    public float affectedPopulation;
    public float originalAffectedPopulation;
    public float affectedPopulationAfterShelter;
    public float affectedPopulationAfterEvacuation;
    public float exposedPopulationAfterMitigation;
    public int peopleProtectedByShelter;
    public int peopleEvacuated;
    public float shelterMitigationApplied;
    public float evacuationMitigationApplied;
    public float combinedPopulationMitigation;
    public float physicalLiveFloodRisk;
    public float liveFloodRisk;
    public float estimatedDamage;
    public float estimatedDamageBeforeShelter;
    public float estimatedDamageAfterShelter;
    public float estimatedDamageAfterEvacuation;
    public bool hasWorldCenter;
    public Vector3 worldCenter;
}

public class FloodImpactController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ZoneController zoneController;
    [SerializeField] private ZoneBaselineRiskController baselineRiskController;
    [SerializeField] private ShelterController shelterController;
    [SerializeField] private EvacuationController evacuationController;
    [SerializeField] private TileMapData tileMapData;
    
    [Header("Water System Refactor")]
    [SerializeField] private WaterController waterController;

    [Header("Risk Settings")]
    [SerializeField] private float floodedFractionWeight = 0.40f;
    [SerializeField] private float averageDepthWeight = 0.25f;
    [SerializeField] private float maxDepthWeight = 0.20f;
    [SerializeField] private float populationWeight = 0.15f;
    [SerializeField] private float maxExpectedWaterDepth = 2.0f;
    [SerializeField] private float floodedDepthThreshold = 0.01f;

    [Header("Thresholds")]
    [SerializeField, Range(0f, 1f)] private float mediumRiskThreshold = 0.30f;
    [SerializeField, Range(0f, 1f)] private float highRiskThreshold = 0.60f;
    [SerializeField, Range(0f, 1f)] private float criticalRiskThreshold = 0.80f;

    [Header("Damage Settings")]
    [SerializeField] private float baseAssetValuePerTile = 1000f;
    [SerializeField] private float assetValuePerPerson = 500f;
    [SerializeField] private float vulnerabilityMultiplier = 1.0f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private Dictionary<string, ZoneFloodImpactResult> _impactByGeoid = new Dictionary<string, ZoneFloodImpactResult>();
    private IReadOnlyList<ZoneFloodImpactResult> _sortedImpactResults = Array.AsReadOnly(Array.Empty<ZoneFloodImpactResult>());
    private readonly HashSet<string> _reportedUnavailableSamples = new HashSet<string>(StringComparer.Ordinal);
    private bool _isSubscribedToShelterController;
    private bool _isSubscribedToEvacuationController;
    private bool _isRecalculating;
    private bool _shelterRefreshPending;

    public bool HasCalculatedLiveImpact { get; private set; }
    public bool HasPendingShelterImpactRefresh => _shelterRefreshPending;

    public event Action FloodImpactRefreshed;
    public event Action FloodImpactInvalidated;

    private void Awake()
    {
        if (zoneController == null)
            zoneController = FindFirstObjectByType<ZoneController>();

        if (baselineRiskController == null)
            baselineRiskController = FindFirstObjectByType<ZoneBaselineRiskController>();

        if (shelterController == null)
            shelterController = FindFirstObjectByType<ShelterController>();

        if (evacuationController == null)
            evacuationController = FindFirstObjectByType<EvacuationController>();

        if (tileMapData == null)
        {
            TileMapData[] tileMaps = Resources.FindObjectsOfTypeAll<TileMapData>();
            if (tileMaps != null && tileMaps.Length > 0)
                tileMapData = tileMaps[0];
        }

        if (waterController == null)
            waterController = FindFirstObjectByType<WaterController>();

        if (waterController == null)
        {
            Debug.LogWarning(
                "[FloodImpactController] WaterController not found.");
        }
    }

    private void OnEnable()
    {
        if (waterController == null)
            waterController = FindFirstObjectByType<WaterController>();

        if (shelterController == null)
            shelterController = FindFirstObjectByType<ShelterController>();

        if (evacuationController == null)
            evacuationController = FindFirstObjectByType<EvacuationController>();

        if (shelterController != null && !_isSubscribedToShelterController)
        {
            shelterController.OnSheltersChanged += OnSheltersChanged;
            _isSubscribedToShelterController = true;
        }

        if (evacuationController != null && !_isSubscribedToEvacuationController)
        {
            evacuationController.OnEvacuationMitigationChanged += RefreshEvacuationAdjustedImpact;
            _isSubscribedToEvacuationController = true;
        }

        if (waterController != null)
        {
            waterController.OnWaterSimulationReset += OnWaterSimulationReset;
            waterController.OnWaterSimulationStepped += OnWaterSimulationStepped;
        }

        RecalculateFloodImpact();
    }

    private void LateUpdate()
    {
        if (!_shelterRefreshPending)
            return;

        _shelterRefreshPending = false;
        if (!HasCurrentMitigationSnapshot())
            RecalculateFloodImpact();
    }

    private void OnDisable()
    {
        if (shelterController != null && _isSubscribedToShelterController)
        {
            shelterController.OnSheltersChanged -= OnSheltersChanged;
            _isSubscribedToShelterController = false;
        }

        if (evacuationController != null && _isSubscribedToEvacuationController)
        {
            evacuationController.OnEvacuationMitigationChanged -= RefreshEvacuationAdjustedImpact;
            _isSubscribedToEvacuationController = false;
        }

        if (waterController != null)
        {
            waterController.OnWaterSimulationReset -= OnWaterSimulationReset;
            waterController.OnWaterSimulationStepped -= OnWaterSimulationStepped;
        }

        _shelterRefreshPending = false;
        ClearCachedImpactResultsAndNotify();
    }

    private void OnValidate()
    {
        maxExpectedWaterDepth = Mathf.Max(0.01f, maxExpectedWaterDepth);
        floodedDepthThreshold = Mathf.Max(0f, floodedDepthThreshold);
        vulnerabilityMultiplier = Mathf.Max(0f, vulnerabilityMultiplier);

        mediumRiskThreshold = Mathf.Clamp01(mediumRiskThreshold);
        highRiskThreshold = Mathf.Clamp(highRiskThreshold, mediumRiskThreshold, 1f);
        criticalRiskThreshold = Mathf.Clamp(criticalRiskThreshold, highRiskThreshold, 1f);
    }

    [ContextMenu("Refresh Flood Impact")]
    public void RefreshFloodImpact()
    {
        RecalculateFloodImpact();
    }

    public IReadOnlyList<ZoneFloodImpactResult> GetAllFloodImpactResults()
    {
        return _sortedImpactResults;
    }

    public void RefreshEvacuationAdjustedImpact()
    {
        RecalculateFloodImpact();
    }

    public List<ZoneFloodImpactResult> GetTopFloodImpactZones(int count)
    {
        List<ZoneFloodImpactResult> results = new List<ZoneFloodImpactResult>();

        if (count <= 0)
            return results;

        int limit = Mathf.Min(count, _sortedImpactResults.Count);

        for (int i = 0; i < limit; i++)
            results.Add(_sortedImpactResults[i]);

        return results;
    }

    public bool TryGetFloodImpactResult(string geoid, out ZoneFloodImpactResult result)
    {
        result = default;
        geoid = NormalizeGeoid(geoid);

        if (string.IsNullOrEmpty(geoid))
            return false;

        return _impactByGeoid.TryGetValue(geoid, out result);
    }

    private void OnWaterSimulationReset(WaterController controller)
    {
        if (controller != waterController)
            return;

        RefreshFloodImpact();
    }

    private void OnWaterSimulationStepped(WaterStepSummary summary)
    {
        RefreshFloodImpact();
    }

    private void OnSheltersChanged()
    {
        _shelterRefreshPending = true;
    }

    private bool HasCurrentMitigationSnapshot()
    {
        if (!HasCalculatedLiveImpact || shelterController == null || evacuationController == null)
            return false;

        foreach (KeyValuePair<string, ZoneFloodImpactResult> pair in _impactByGeoid)
        {
            float shelterMitigation = Mathf.Clamp01(shelterController.GetShelterMitigationForZone(pair.Key));
            float evacuationMitigation = Mathf.Clamp01(evacuationController.GetEvacuationMitigationForZone(pair.Key));
            if (!Mathf.Approximately(pair.Value.shelterMitigationApplied, shelterMitigation) ||
                !Mathf.Approximately(pair.Value.evacuationMitigationApplied, evacuationMitigation))
            {
                return false;
            }
        }

        return _impactByGeoid.Count > 0;
    }

    private void RecalculateFloodImpact()
    {
        if (Application.isPlaying && !isActiveAndEnabled)
            return;

        if (_isRecalculating)
            return;

        _isRecalculating = true;
        try
        {
            RecalculateFloodImpactOnce();
        }
        finally
        {
            _isRecalculating = false;
        }
    }

    private void RecalculateFloodImpactOnce()
    {
        float appliedFloodedDepthThreshold = Mathf.Max(0f, floodedDepthThreshold);

        if (evacuationController == null)
            evacuationController = FindFirstObjectByType<EvacuationController>();

        if (!ValidateReferences())
        {
            ClearCachedImpactResultsAndNotify();
            return;
        }

        if (!zoneController.EnsureZoneIndexReadyForExternalUse())
        {
            ClearCachedImpactResultsAndNotify();
            Debug.LogWarning("[FloodImpactController] Zone data is not ready, so flood impact could not be calculated yet.");
            return;
        }

        IReadOnlyDictionary<string, HashSet<Vector2Int>> zoneLookup = zoneController.GetAllZoneTiles();
        if (zoneLookup == null || zoneLookup.Count == 0)
        {
            ClearCachedImpactResultsAndNotify();
            Debug.LogWarning("[FloodImpactController] No zone tiles were available for live flood impact calculation.");
            return;
        }

        // Water may initialize after F1. Stay passive and let reset/step callbacks retry.
        if (waterController == null || !waterController.IsInitialized)
        {
            ClearCachedImpactResultsAndNotify();
            return;
        }

        if (baselineRiskController != null)
            baselineRiskController.EnsureBaselineRiskCalculated();

        int maxPopulationAcrossZones = 0;

        Dictionary<string, ZoneFloodImpactResult> stagedLookup = new Dictionary<string, ZoneFloodImpactResult>();
        List<ZoneFloodImpactResult> stagedResults = new List<ZoneFloodImpactResult>();
        foreach (KeyValuePair<string, HashSet<Vector2Int>> pair in zoneLookup)
        {
            string geoid = NormalizeGeoid(pair.Key);
            HashSet<Vector2Int> zoneTiles = pair.Value;

            if (string.IsNullOrEmpty(geoid) || zoneTiles == null || zoneTiles.Count == 0)
                continue;

            int rawPopulation = GetZonePopulation(geoid, zoneTiles);
            if (rawPopulation > maxPopulationAcrossZones)
                maxPopulationAcrossZones = rawPopulation;
        }

        GetNormalizedWeights(
            out float normalizedFloodedFractionWeight,
            out float normalizedAverageDepthWeight,
            out float normalizedMaxDepthWeight,
            out float normalizedPopulationWeight);

        foreach (KeyValuePair<string, HashSet<Vector2Int>> pair in zoneLookup)
        {
            string geoid = NormalizeGeoid(pair.Key);
            HashSet<Vector2Int> zoneTiles = pair.Value;

            if (string.IsNullOrEmpty(geoid) || zoneTiles == null || zoneTiles.Count == 0)
                continue;

            int totalTileCount = zoneTiles.Count;
            int floodedTileCount = 0;
            float floodedDepthSum = 0f;
            float maxWaterDepth = 0f;
            int rawPopulation = GetZonePopulation(geoid, zoneTiles);

            foreach (Vector2Int tile in zoneTiles)
            {
                if (!TrySampleWaterDepth(tile, out float waterDepth, out Vector2Int waterCell))
                {
                    string sampleKey = $"{geoid}:{waterCell.x}:{waterCell.y}";
                    if (_reportedUnavailableSamples.Add(sampleKey))
                        Debug.LogWarning($"[FloodImpactController] Water depth sample unavailable for GEOID={geoid}, mapped cell={waterCell}.");
                    ClearCachedImpactResultsAndNotify();
                    return;
                }

                if (waterDepth < appliedFloodedDepthThreshold)
                    continue;

                floodedTileCount++;
                floodedDepthSum += waterDepth;

                if (waterDepth > maxWaterDepth)
                    maxWaterDepth = waterDepth;
            }

            float floodedFraction = totalTileCount > 0
                ? Mathf.Clamp01((float)floodedTileCount / totalTileCount)
                : 0f;

            float averageWaterDepth = floodedTileCount > 0
                ? floodedDepthSum / floodedTileCount
                : 0f;

            float averageDepthRisk = Mathf.Clamp01(averageWaterDepth / maxExpectedWaterDepth);
            float maxDepthRisk = Mathf.Clamp01(maxWaterDepth / maxExpectedWaterDepth);
            float shelterMitigation = shelterController != null
                ? shelterController.GetShelterMitigationForZone(geoid)
                : 0f;
            float evacuationMitigation = evacuationController != null
                ? evacuationController.GetEvacuationMitigationForZone(geoid)
                : 0f;
            float combinedPopulationMitigation = 1f - ((1f - Mathf.Clamp01(shelterMitigation)) * (1f - Mathf.Clamp01(evacuationMitigation)));
            float shelterAdjustedPopulation = Mathf.Max(0f, rawPopulation * (1f - shelterMitigation));
            float mitigatedPopulation = Mathf.Max(0f, rawPopulation * (1f - combinedPopulationMitigation));
            float adjustedPopulationRisk = maxPopulationAcrossZones > 0
                ? Mathf.Log(mitigatedPopulation + 1f) / Mathf.Log(maxPopulationAcrossZones + 1f)
                : 0f;

            float physicalLiveFloodRisk =
                (normalizedFloodedFractionWeight * floodedFraction) +
                (normalizedAverageDepthWeight * averageDepthRisk) +
                (normalizedMaxDepthWeight * maxDepthRisk);
            float liveFloodRisk =
                (normalizedFloodedFractionWeight * floodedFraction) +
                (normalizedAverageDepthWeight * averageDepthRisk) +
                (normalizedMaxDepthWeight * maxDepthRisk) +
                (normalizedPopulationWeight * adjustedPopulationRisk);

            float physicalAssetValue = baseAssetValuePerTile * totalTileCount;
            float populationAssetValueBeforeShelter = assetValuePerPerson * rawPopulation;
            float populationAssetValueAfterShelter = assetValuePerPerson * shelterAdjustedPopulation;
            float populationAssetValueAfterEvacuation = assetValuePerPerson * mitigatedPopulation;

            float estimatedAssetValue = Mathf.Max(
                0f,
                physicalAssetValue + populationAssetValueBeforeShelter);

            float depthSeverity = Mathf.Clamp01(((averageWaterDepth + maxWaterDepth) * 0.5f) / maxExpectedWaterDepth);
            float originalAffectedPopulation = Mathf.Clamp(rawPopulation * floodedFraction * depthSeverity, 0f, rawPopulation);
            float affectedPopulationAfterShelter = Mathf.Clamp(shelterAdjustedPopulation * floodedFraction * depthSeverity, 0f, rawPopulation);
            float affectedPopulationAfterEvacuation = Mathf.Clamp(mitigatedPopulation * floodedFraction * depthSeverity, 0f, rawPopulation);
            int peopleProtectedByShelter = Mathf.Max(0, Mathf.RoundToInt(originalAffectedPopulation - affectedPopulationAfterShelter));
            int peopleEvacuated = evacuationController != null
                ? evacuationController.GetEvacuatedPopulationForZone(geoid)
                : 0;
            float damageSeverity = floodedFraction * depthSeverity * vulnerabilityMultiplier;
            float estimatedDamageBeforeShelter = Mathf.Clamp(
                estimatedAssetValue * damageSeverity,
                0f,
                estimatedAssetValue);
            float estimatedDamageAfterShelter = Mathf.Clamp(
                (physicalAssetValue + populationAssetValueAfterShelter) * damageSeverity,
                0f,
                estimatedAssetValue);
            float estimatedDamageAfterEvacuation = Mathf.Clamp(
                (physicalAssetValue + populationAssetValueAfterEvacuation) * damageSeverity,
                0f,
                estimatedAssetValue);

            bool hasWorldCenter = TryGetZoneCenterWorld(geoid, zoneTiles, out Vector3 worldCenter);

            ZoneFloodImpactResult result = new ZoneFloodImpactResult
            {
                geoid = geoid,
                floodedDepthThreshold = appliedFloodedDepthThreshold,
                riskLevel = GetRiskLevel(liveFloodRisk),
                totalTileCount = totalTileCount,
                floodedTileCount = floodedTileCount,
                floodedFraction = floodedFraction,
                averageWaterDepth = averageWaterDepth,
                maxWaterDepth = maxWaterDepth,
                rawPopulation = rawPopulation,
                estimatedAssetValue = estimatedAssetValue,
                affectedPopulation = affectedPopulationAfterEvacuation,
                originalAffectedPopulation = originalAffectedPopulation,
                affectedPopulationAfterShelter = affectedPopulationAfterShelter,
                affectedPopulationAfterEvacuation = affectedPopulationAfterEvacuation,
                exposedPopulationAfterMitigation = mitigatedPopulation,
                peopleProtectedByShelter = peopleProtectedByShelter,
                peopleEvacuated = Mathf.Max(0, peopleEvacuated),
                shelterMitigationApplied = Mathf.Clamp01(shelterMitigation),
                evacuationMitigationApplied = Mathf.Clamp01(evacuationMitigation),
                combinedPopulationMitigation = Mathf.Clamp01(combinedPopulationMitigation),
                physicalLiveFloodRisk = Mathf.Clamp01(physicalLiveFloodRisk),
                liveFloodRisk = Mathf.Clamp01(liveFloodRisk),
                estimatedDamage = estimatedDamageAfterEvacuation,
                estimatedDamageBeforeShelter = estimatedDamageBeforeShelter,
                estimatedDamageAfterShelter = estimatedDamageAfterShelter,
                estimatedDamageAfterEvacuation = estimatedDamageAfterEvacuation,
                hasWorldCenter = hasWorldCenter,
                worldCenter = worldCenter,
            };

            stagedLookup[geoid] = result;
            stagedResults.Add(result);
        }

        stagedResults.Sort((a, b) =>
        {
            int scoreCompare = b.liveFloodRisk.CompareTo(a.liveFloodRisk);
            return scoreCompare != 0 ? scoreCompare : string.CompareOrdinal(a.geoid, b.geoid);
        });

        if (stagedResults.Count == 0)
        {
            ClearCachedImpactResultsAndNotify();
            return;
        }

        if (Application.isPlaying && !isActiveAndEnabled)
            return;

        _impactByGeoid = stagedLookup;
        _sortedImpactResults = Array.AsReadOnly(stagedResults.ToArray());
        HasCalculatedLiveImpact = stagedResults.Count > 0;
        _reportedUnavailableSamples.Clear();
        FloodImpactRefreshed?.Invoke();

        if (debugLogs)
            Debug.Log($"[FloodImpactController] Refreshed live flood impact for {stagedResults.Count} zones.");
    }

    private bool ValidateReferences()
    {
        bool isValid = true;

        if (zoneController == null)
        {
            Debug.LogError("[FloodImpactController] ZoneController is not assigned.");
            isValid = false;
        }

        if (tileMapData == null)
        {
            Debug.LogError("[FloodImpactController] TileMapData is not assigned.");
            isValid = false;
        }

        return isValid;
    }

    private void ClearCachedImpactResults()
    {
        _impactByGeoid = new Dictionary<string, ZoneFloodImpactResult>();
        _sortedImpactResults = Array.AsReadOnly(Array.Empty<ZoneFloodImpactResult>());
        HasCalculatedLiveImpact = false;
    }

    private void ClearCachedImpactResultsAndNotify()
    {
        bool wasAvailable = HasCalculatedLiveImpact;
        ClearCachedImpactResults();

        if (wasAvailable)
            FloodImpactInvalidated?.Invoke();
    }

    private int GetZonePopulation(string geoid, HashSet<Vector2Int> zoneTiles)
    {
        if (baselineRiskController != null && baselineRiskController.TryGetRiskData(geoid, out ZoneBaselineRiskData baselineRiskData))
            return Mathf.Max(0, baselineRiskData.rawPopulation);

        int maxPopulation = 0;

        foreach (Vector2Int tile in zoneTiles)
        {
            TileInstance tileInstance = TryGetTileInstance(tile);
            if (tileInstance == null)
                continue;

            if (tileInstance.population > maxPopulation)
                maxPopulation = tileInstance.population;
        }

        return Mathf.Max(0, maxPopulation);
    }

    private bool TrySampleWaterDepth(Vector2Int normalizedTile, out float depth, out Vector2Int waterCell)
    {
        depth = 0f;
        Vector3Int cell = zoneController.NormalizedTileToCell(normalizedTile);
        waterCell = new Vector2Int(cell.x, cell.y);
        return waterController.TryGetWaterDepth(waterCell, out depth) &&
               !float.IsNaN(depth) && !float.IsInfinity(depth) && depth >= 0f;
    }

    private TileInstance TryGetTileInstance(Vector2Int normalizedTile)
    {
        if (tileMapData == null)
            return null;

        if (normalizedTile.x < 0 ||
            normalizedTile.y < 0 ||
            normalizedTile.x >= tileMapData.sizeX ||
            normalizedTile.y >= tileMapData.sizeY)
        {
            return null;
        }
       
        return tileMapData.Get(normalizedTile);
    }

    private bool TryGetZoneCenterWorld(string geoid, HashSet<Vector2Int> zoneTiles, out Vector3 worldCenter)
    {
        worldCenter = Vector3.zero;

        if (baselineRiskController != null && baselineRiskController.TryGetZoneCenterWorld(geoid, out worldCenter))
            return true;

        if (zoneTiles == null || zoneTiles.Count == 0 || zoneController == null || zoneController.TerrainTilemap == null)
            return false;

        Vector3 sum = Vector3.zero;
        int sampleCount = 0;

        foreach (Vector2Int tile in zoneTiles)
        {
            Vector3Int cell = zoneController.NormalizedTileToCell(tile);
            sum += zoneController.TerrainTilemap.GetCellCenterWorld(cell);
            sampleCount++;
        }

        if (sampleCount == 0)
            return false;

        worldCenter = sum / sampleCount;
        return true;
    }

    private void GetNormalizedWeights(
        out float normalizedFloodedFractionWeight,
        out float normalizedAverageDepthWeight,
        out float normalizedMaxDepthWeight,
        out float normalizedPopulationWeight)
    {
        float safeFloodedFractionWeight = Mathf.Max(0f, floodedFractionWeight);
        float safeAverageDepthWeight = Mathf.Max(0f, averageDepthWeight);
        float safeMaxDepthWeight = Mathf.Max(0f, maxDepthWeight);
        float safePopulationWeight = Mathf.Max(0f, populationWeight);
        float total = safeFloodedFractionWeight + safeAverageDepthWeight + safeMaxDepthWeight + safePopulationWeight;

        if (total <= Mathf.Epsilon)
        {
            normalizedFloodedFractionWeight = 0.25f;
            normalizedAverageDepthWeight = 0.25f;
            normalizedMaxDepthWeight = 0.25f;
            normalizedPopulationWeight = 0.25f;
            return;
        }

        normalizedFloodedFractionWeight = safeFloodedFractionWeight / total;
        normalizedAverageDepthWeight = safeAverageDepthWeight / total;
        normalizedMaxDepthWeight = safeMaxDepthWeight / total;
        normalizedPopulationWeight = safePopulationWeight / total;

    }

    private RiskLevel GetRiskLevel(float score)
    {
        if (score >= criticalRiskThreshold)
            return RiskLevel.Critical;

        if (score >= highRiskThreshold)
            return RiskLevel.High;

        if (score >= mediumRiskThreshold)
            return RiskLevel.Medium;

        return RiskLevel.Low;
    }

    private static string NormalizeGeoid(string geoid)
    {
        return string.IsNullOrWhiteSpace(geoid) ? string.Empty : geoid.Trim();
    }

    [ContextMenu("Debug Water Coordinate Alignment")]
    private void DebugWaterCoordinateAlignment()
    {
        if (waterController == null || !waterController.IsInitialized)
        {
            Debug.LogWarning(
                "[FloodImpactController] WaterController is not initialized.");
            return;
        }

        if (zoneController == null ||
            !zoneController.EnsureZoneIndexReadyForExternalUse())
        {
            Debug.LogWarning(
                "[FloodImpactController] Zone index is not ready.");
            return;
        }

        var zones = zoneController.GetAllZoneTiles();

        foreach (var zone in zones)
        {
            foreach (Vector2Int normalizedTile in zone.Value)
            {
                Vector3Int cell =
                    zoneController.NormalizedTileToCell(normalizedTile);

                Vector2Int waterTile =
                    new Vector2Int(cell.x, cell.y);

                if (!waterController.TryGetWaterDepth(waterTile, out float depth))
                {
                    Debug.LogWarning($"[FloodImpactController] Water depth sample unavailable for GEOID={zone.Key}, mapped cell={waterTile}.");
                    return;
                }

                Debug.Log(
                    $"[FloodImpactController] GEOID={zone.Key}, " +
                    $"Normalized={normalizedTile}, " +
                    $"WaterTile={waterTile}, Depth={depth:F3}");

                return; // One sample only
            }
        }

        Debug.LogWarning(
            "[FloodImpactController] No zone tiles available for testing.");
    }
}
