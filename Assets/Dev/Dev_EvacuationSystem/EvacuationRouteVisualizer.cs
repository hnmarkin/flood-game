using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/*
Inspector references required by EvacuationRouteVisualizer:
- Route Tilemap: required. Converts path cells to world-space cell centers with GetCellCenterWorld.
- Line Prefab: optional. If assigned, only its LineRenderer is used; other renderers are disabled to avoid filled prefabs.
- Line Material: optional. A runtime copy is used, or a simple transparent/sprite material is created.

Inspector settings:
- Route Color: default color used when callers pass an invalid color.
- Route Line Width: legacy single-route line width.
- Preview/Hovered/Selected Route Color: colors used by route interaction states.
- Preview/Hovered/Selected Line Width: thin border widths used by route interaction states.
- Sorting Layer Name: layer used by route LineRenderers.
- Route Sorting Order: should be above the terrain/elevation tilemap.
- Route Z Offset: offsets cell centers toward the camera so lines sit over the map.
- Debug Logs: logs draw and clear operations.

Current behavior:
EvacuationRouteVisualizer draws preview visuals only. It receives path cells from
EvacuationController, draws thin LineRenderer borders around each tile in each route path,
and clears old route border lines before drawing new ones. It does not calculate routes, draw filled tiles,
selected overlays, danger segments, flooded segments, missing-road/dashed segments, or mitigation.
*/

public class EvacuationRouteVisualizer : MonoBehaviour
{
    private readonly struct DrawnCellRoute
    {
        internal readonly string routeId;
        internal readonly LineRenderer line;

        internal DrawnCellRoute(string routeId, LineRenderer line)
        {
            this.routeId = routeId;
            this.line = line;
        }
    }

    [Header("References")]
    [SerializeField] private Tilemap routeTilemap;
    [SerializeField] private LineRenderer linePrefab;
    [SerializeField] private Material lineMaterial;

    [Header("Inspector Settings")]
    [SerializeField] private Color routeColor = new(0f, 0.75f, 1f, 1f);
    [SerializeField, Min(0.005f)] private float routeLineWidth = 0.08f;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int routeSortingOrder = 2300;
    [SerializeField] private float routeZOffset = -0.05f;
    [SerializeField] private bool debugLogs = true;

    [Header("Route States")]
    [SerializeField] private bool hideUnselectedRoutesWhenSelected = true;
    [SerializeField] private Color previewRouteColor = new(0f, 0.85f, 1f, 0.25f);
    [SerializeField] private Color hoveredRouteColor = new(0f, 0.85f, 1f, 0.75f);
    [SerializeField] private Color selectedRouteColor = new(0f, 0.85f, 1f, 1f);
    [SerializeField, Min(0.005f)] private float previewLineWidth = 0.025f;
    [SerializeField, Min(0.005f)] private float hoveredLineWidth = 0.045f;
    [SerializeField, Min(0.005f)] private float selectedLineWidth = 0.055f;

    private readonly List<LineRenderer> _routeLines = new();
    private readonly List<GameObject> _routeObjects = new();
    private readonly List<SimpleEvacuationRoute> _cachedRoutes = new();
    private readonly HashSet<string> _cachedSelectedRouteIds = new();
    private readonly Dictionary<Vector3Int, List<DrawnCellRoute>> _drawnRouteIdsByCell = new();

    private Material _runtimeLineMaterial;
    private int _activeRouteLineCount;
    private string _cachedHoveredRouteId;
    private string _visibleOnlyRouteId;
    private string _explicitVisibleOnlyRouteId;
    private bool? _cachedHideUnselectedSetting;

    public bool HideUnselectedRoutesWhenSelected => hideUnselectedRoutesWhenSelected;
    internal bool HasDrawnRoutes
    {
        get
        {
            foreach (List<DrawnCellRoute> cellRoutes in _drawnRouteIdsByCell.Values)
            {
                for (int i = 0; i < cellRoutes.Count; i++)
                {
                    if (IsLineVisible(cellRoutes[i].line))
                        return true;
                }
            }

            return false;
        }
    }

    private void OnValidate()
    {
        routeLineWidth = Mathf.Max(0.005f, routeLineWidth);
        previewLineWidth = Mathf.Max(0.005f, previewLineWidth);
        hoveredLineWidth = Mathf.Max(0.005f, hoveredLineWidth);
        selectedLineWidth = Mathf.Max(0.005f, selectedLineWidth);
    }

    private void OnDisable()
    {
        ClearRoute();
    }

    public void Configure(Tilemap tilemap, float lineWidth, int sortingOrder, float zOffset, bool enableDebugLogs)
    {
        SetTilemap(tilemap);
        routeLineWidth = Mathf.Max(0.005f, lineWidth);
        routeSortingOrder = sortingOrder;
        routeZOffset = zOffset;
        debugLogs = enableDebugLogs;
    }

    public void SetTilemap(Tilemap tilemap)
    {
        if (routeTilemap == tilemap)
            return;

        routeTilemap = tilemap;
        ClearRoute();
    }

    public void SetDebugLogs(bool enableDebugLogs)
    {
        debugLogs = enableDebugLogs;
    }

    public void ShowRoute(List<Vector3Int> pathCells, Color color)
    {
        _cachedRoutes.Clear();
        _cachedHoveredRouteId = null;
        _cachedSelectedRouteIds.Clear();
        _visibleOnlyRouteId = null;
        ClearRoute();
        DrawRouteTileBorders(pathCells, color, routeLineWidth);
    }

    public void ShowRoutes(IReadOnlyList<SimpleEvacuationRoute> routes, Color color)
    {
        DrawRoutes(routes, null, null);
    }

    public void DrawRoutes(
        IReadOnlyList<SimpleEvacuationRoute> routes,
        string hoveredRouteId,
        HashSet<string> selectedRouteIds)
    {
        DrawRoutes(routes, hoveredRouteId, selectedRouteIds, true);
    }

    public void ShowOnlySelectedRoute(string routeId)
    {
        routeId = NormalizeRouteId(routeId);

        if (string.IsNullOrEmpty(routeId))
        {
            ClearRouteSelectionAndShowAll();
            return;
        }

        _visibleOnlyRouteId = routeId;
        _explicitVisibleOnlyRouteId = routeId;
        RedrawCachedRoutes();

        if (debugLogs)
            Debug.Log($"[EvacuationRouteVisualizer] Showing only selected route '{routeId}'.");
    }

    public void ShowOnlySelectedRoute(int routeIndex)
    {
        if (routeIndex < 0 || routeIndex >= _cachedRoutes.Count)
        {
            Debug.LogWarning($"[EvacuationRouteVisualizer] Cannot show route index {routeIndex}; cached route count is {_cachedRoutes.Count}.");
            return;
        }

        SimpleEvacuationRoute route = _cachedRoutes[routeIndex];

        if (route == null || string.IsNullOrEmpty(route.routeId))
        {
            Debug.LogWarning($"[EvacuationRouteVisualizer] Cannot show route index {routeIndex}; route data is missing.");
            return;
        }

        ShowOnlySelectedRoute(route.routeId);
    }

    public void ClearRouteSelectionAndShowAll()
    {
        _visibleOnlyRouteId = null;
        _explicitVisibleOnlyRouteId = null;
        _cachedSelectedRouteIds.Clear();
        RedrawCachedRoutes();

        if (debugLogs)
            Debug.Log("[EvacuationRouteVisualizer] Route selection cleared; showing all cached route previews.");
    }

    public void HideAllRoutes()
    {
        ClearRoute();
    }

    public void SetRouteVisible(LineRenderer routeVisual, bool visible)
    {
        if (routeVisual == null)
            return;

        routeVisual.enabled = visible;

        if (routeVisual.gameObject != null)
            routeVisual.gameObject.SetActive(visible);
    }

    public void SetRouteVisible(GameObject routeVisual, bool visible)
    {
        if (routeVisual == null)
            return;

        routeVisual.SetActive(visible);

        LineRenderer lineRenderer = routeVisual.GetComponent<LineRenderer>();

        if (lineRenderer != null)
            lineRenderer.enabled = visible;
    }

    private void DrawRoutes(
        IReadOnlyList<SimpleEvacuationRoute> routes,
        string hoveredRouteId,
        HashSet<string> selectedRouteIds,
        bool cacheRouteData)
    {
        ClearRouteGeometry();

        int routeCount = routes != null ? routes.Count : 0;

        if (debugLogs)
            Debug.Log($"[EvacuationRouteVisualizer] Drawing tile-border evacuation routes. Route count={routeCount}.");

        if (cacheRouteData)
            CacheRouteData(routes, hoveredRouteId, selectedRouteIds);

        if (routes == null || routes.Count == 0)
            return;

        for (int i = 0; i < routes.Count; i++)
        {
            SimpleEvacuationRoute route = routes[i];

            if (route == null || !route.isValid)
                continue;

            if (!ShouldDrawRoute(route.routeId, selectedRouteIds))
                continue;

            if (route.pathCells == null || route.pathCells.Count == 0 || routeTilemap == null)
                continue;

            string state = GetRouteState(route.routeId, hoveredRouteId, selectedRouteIds, out Color stateColor, out float stateLineWidth);
            if (!DrawRouteTileBorders(route.pathCells, stateColor, stateLineWidth, route.routeId))
                continue;

            if (debugLogs)
            {
                int cellCount = route.pathCells != null ? route.pathCells.Count : 0;
                Debug.Log($"[EvacuationRouteVisualizer] Route drawn. Route={route.routeId}, State={state}, Cells={cellCount}.");
            }
        }
    }

    public void ClearRoute()
    {
        _cachedRoutes.Clear();
        _cachedHoveredRouteId = null;
        _cachedSelectedRouteIds.Clear();
        _visibleOnlyRouteId = null;
        _explicitVisibleOnlyRouteId = null;
        _cachedHideUnselectedSetting = null;
        ClearRouteGeometry();
    }

    private void ClearRouteGeometry()
    {
        _drawnRouteIdsByCell.Clear();
        for (int i = 0; i < _routeLines.Count; i++)
        {
            LineRenderer line = _routeLines[i];

            if (line != null)
            {
                line.positionCount = 0;
                line.enabled = false;
            }

            if (i < _routeObjects.Count && _routeObjects[i] != null)
                _routeObjects[i].SetActive(false);
        }

        _activeRouteLineCount = 0;

        if (debugLogs)
            Debug.Log("[EvacuationRouteVisualizer] Evacuation route visuals cleared.");
    }

    internal bool TryGetDrawnRouteIdForCell(Vector3Int cell, out string routeId)
    {
        routeId = null;

        if (!_drawnRouteIdsByCell.TryGetValue(cell, out List<DrawnCellRoute> routeIds) || routeIds == null)
            return false;

        for (int i = 0; i < routeIds.Count; i++)
        {
            DrawnCellRoute drawnRoute = routeIds[i];
            string candidate = drawnRoute.routeId;

            if (IsLineVisible(drawnRoute.line) && !string.IsNullOrEmpty(candidate) && _cachedSelectedRouteIds.Contains(candidate))
            {
                routeId = candidate;
                return true;
            }
        }

        if (routeIds.Count == 0)
            return false;

        for (int i = 0; i < routeIds.Count; i++)
        {
            if (!IsLineVisible(routeIds[i].line) || string.IsNullOrEmpty(routeIds[i].routeId))
                continue;

            routeId = routeIds[i].routeId;
            return true;
        }

        return false;
    }

    internal bool IsRouteDrawn(string routeId)
    {
        routeId = NormalizeRouteId(routeId);

        if (string.IsNullOrEmpty(routeId))
            return false;

        foreach (List<DrawnCellRoute> cellRoutes in _drawnRouteIdsByCell.Values)
        {
            for (int i = 0; i < cellRoutes.Count; i++)
            {
                if (cellRoutes[i].routeId == routeId && IsLineVisible(cellRoutes[i].line))
                    return true;
            }
        }

        return false;
    }

    private void RecordDrawnCellRoute(Vector3Int cell, string routeId, LineRenderer line)
    {
        if (string.IsNullOrEmpty(routeId) || line == null)
            return;

        if (!_drawnRouteIdsByCell.TryGetValue(cell, out List<DrawnCellRoute> routeIds))
        {
            routeIds = new List<DrawnCellRoute>();
            _drawnRouteIdsByCell[cell] = routeIds;
        }

        routeIds.Add(new DrawnCellRoute(routeId, line));

    }

    private static bool IsLineVisible(LineRenderer line)
    {
        return line != null && line.enabled && line.gameObject != null && line.gameObject.activeInHierarchy;
    }

    public void ClearRouteVisuals()
    {
        ClearRoute();
    }

    public void ClearRoutes()
    {
        ClearRoute();
    }

    public void ClearAllEvacuationVisuals()
    {
        ClearRoute();
    }

    public void DrawRoute(List<Vector3Int> pathCells, Color color)
    {
        ClearRoute();
        DrawRouteTileBorders(pathCells, color, routeLineWidth);
    }

    public void ShowSimpleRoute(List<Vector3Int> pathCells, Color color)
    {
        ShowRoute(pathCells, color);
    }

    private bool DrawRouteTileBorders(List<Vector3Int> pathCells, Color color, float lineWidth, string routeId = null)
    {
        if (routeTilemap == null)
        {
            Debug.LogWarning("[EvacuationRouteVisualizer] Cannot draw evacuation route because Route Tilemap is not assigned.");
            return false;
        }

        if (pathCells == null || pathCells.Count == 0)
        {
            Debug.LogWarning("[EvacuationRouteVisualizer] Cannot draw evacuation route because no path cells were provided.");
            return false;
        }

        Color lineColor = color.a > 0f ? color : routeColor;
        lineColor.a = Mathf.Max(0.01f, lineColor.a);
        float safeLineWidth = Mathf.Max(0.005f, lineWidth);
        int drawnCellCount = 0;

        for (int i = 0; i < pathCells.Count; i++)
        {
            LineRenderer line = DrawTileBorder(pathCells[i], lineColor, safeLineWidth);

            if (line == null)
                continue;

            RecordDrawnCellRoute(pathCells[i], routeId, line);
            drawnCellCount++;
        }

        if (debugLogs)
            Debug.Log($"[EvacuationRouteVisualizer] Drawing tile-border route. Cells={drawnCellCount}.");

        return drawnCellCount > 0;
    }

    private LineRenderer DrawTileBorder(Vector3Int cell, Color lineColor, float lineWidth)
    {
        LineRenderer routeLine = GetRouteLineRenderer(_activeRouteLineCount);
        _activeRouteLineCount++;

        if (routeLine == null)
            return null;

        Vector3 center = routeTilemap.GetCellCenterWorld(cell);
        Vector3 rightStep = routeTilemap.GetCellCenterWorld(cell + Vector3Int.right) - center;
        Vector3 upStep = routeTilemap.GetCellCenterWorld(cell + Vector3Int.up) - center;
        Vector3 halfRight = rightStep * 0.5f;
        Vector3 halfUp = upStep * 0.5f;

        Vector3 corner0 = center - halfRight - halfUp;
        Vector3 corner1 = center + halfRight - halfUp;
        Vector3 corner2 = center + halfRight + halfUp;
        Vector3 corner3 = center - halfRight + halfUp;

        corner0.z += routeZOffset;
        corner1.z += routeZOffset;
        corner2.z += routeZOffset;
        corner3.z += routeZOffset;

        routeLine.positionCount = 4;
        routeLine.SetPosition(0, corner0);
        routeLine.SetPosition(1, corner1);
        routeLine.SetPosition(2, corner2);
        routeLine.SetPosition(3, corner3);

        ApplyLineAppearance(routeLine, lineColor, lineWidth, true);
        return routeLine;
    }

    private string GetRouteState(
        string routeId,
        string hoveredRouteId,
        HashSet<string> selectedRouteIds,
        out Color stateColor,
        out float stateLineWidth)
    {
        if (!string.IsNullOrEmpty(routeId) && selectedRouteIds != null && selectedRouteIds.Contains(routeId))
        {
            stateColor = selectedRouteColor;
            stateLineWidth = selectedLineWidth;
            return "selected";
        }

        if (!string.IsNullOrEmpty(routeId) && routeId == hoveredRouteId)
        {
            stateColor = hoveredRouteColor;
            stateLineWidth = hoveredLineWidth;
            return "hovered";
        }

        stateColor = previewRouteColor;
        stateLineWidth = previewLineWidth;
        return "preview";
    }

    private void CacheRouteData(
        IReadOnlyList<SimpleEvacuationRoute> routes,
        string hoveredRouteId,
        HashSet<string> selectedRouteIds)
    {
        HashSet<string> normalizedSelectedRouteIds = new();

        if (selectedRouteIds != null)
        {
            foreach (string selectedRouteId in selectedRouteIds)
            {
                string normalizedRouteId = NormalizeRouteId(selectedRouteId);

                if (!string.IsNullOrEmpty(normalizedRouteId))
                    normalizedSelectedRouteIds.Add(normalizedRouteId);
            }
        }

        bool selectedRoutesChanged = !_cachedSelectedRouteIds.SetEquals(normalizedSelectedRouteIds);
        bool filterSettingChanged = _cachedHideUnselectedSetting.HasValue &&
                                    _cachedHideUnselectedSetting.Value != hideUnselectedRoutesWhenSelected;

        _cachedRoutes.Clear();
        _cachedHoveredRouteId = NormalizeRouteId(hoveredRouteId);
        _cachedSelectedRouteIds.Clear();
        _cachedSelectedRouteIds.UnionWith(normalizedSelectedRouteIds);
        _cachedHideUnselectedSetting = hideUnselectedRoutesWhenSelected;

        if (routes != null)
        {
            for (int i = 0; i < routes.Count; i++)
            {
                if (routes[i] != null)
                    _cachedRoutes.Add(routes[i]);
            }
        }

        if (!string.IsNullOrEmpty(_explicitVisibleOnlyRouteId) && (selectedRoutesChanged || filterSettingChanged))
        {
            _explicitVisibleOnlyRouteId = null;
            _visibleOnlyRouteId = null;
        }

        if (!string.IsNullOrEmpty(_explicitVisibleOnlyRouteId))
        {
            bool visibleOnlyRouteStillAvailable = false;

            for (int i = 0; i < _cachedRoutes.Count; i++)
            {
                SimpleEvacuationRoute route = _cachedRoutes[i];

                if (route != null && route.isValid && route.routeId == _explicitVisibleOnlyRouteId)
                {
                    visibleOnlyRouteStillAvailable = true;
                    break;
                }
            }

            if (!visibleOnlyRouteStillAvailable)
            {
                _explicitVisibleOnlyRouteId = null;
                _visibleOnlyRouteId = null;
            }
        }

        if (!string.IsNullOrEmpty(_explicitVisibleOnlyRouteId))
        {
            _visibleOnlyRouteId = _explicitVisibleOnlyRouteId;
        }
        else if (hideUnselectedRoutesWhenSelected && _cachedSelectedRouteIds.Count > 0)
        {
            _visibleOnlyRouteId = null;

            foreach (string selectedRouteId in _cachedSelectedRouteIds)
            {
                _visibleOnlyRouteId = selectedRouteId;
                break;
            }
        }
        else
        {
            _visibleOnlyRouteId = null;
        }
    }

    private void RedrawCachedRoutes()
    {
        if (_cachedRoutes.Count == 0)
        {
            ClearRoute();
            return;
        }

        DrawRoutes(_cachedRoutes, _cachedHoveredRouteId, _cachedSelectedRouteIds, false);
    }

    private bool ShouldDrawRoute(string routeId, HashSet<string> selectedRouteIds)
    {
        routeId = NormalizeRouteId(routeId);

        if (string.IsNullOrEmpty(routeId))
            return false;

        if (!string.IsNullOrEmpty(_visibleOnlyRouteId))
            return routeId == _visibleOnlyRouteId;

        return !hideUnselectedRoutesWhenSelected ||
               selectedRouteIds == null ||
               selectedRouteIds.Count == 0 ||
               selectedRouteIds.Contains(routeId);
    }

    private static string NormalizeRouteId(string routeId)
    {
        return string.IsNullOrWhiteSpace(routeId) ? null : routeId.Trim();
    }

    private LineRenderer GetRouteLineRenderer(int lineIndex)
    {
        if (lineIndex < _routeLines.Count && _routeLines[lineIndex] != null)
        {
            if (lineIndex < _routeObjects.Count && _routeObjects[lineIndex] != null)
                _routeObjects[lineIndex].SetActive(true);

            _routeLines[lineIndex].enabled = true;
            return _routeLines[lineIndex];
        }

        GameObject routeObject;
        LineRenderer routeLine;

        if (linePrefab != null)
        {
            routeObject = Instantiate(linePrefab.gameObject, transform);
            routeObject.name = $"EvacuationRoute_Line_{lineIndex + 1}";

            routeLine = routeObject.GetComponent<LineRenderer>();

            if (routeLine == null)
                routeLine = routeObject.AddComponent<LineRenderer>();

            DisableNonLineRenderers(routeObject, routeLine);
        }
        else
        {
            routeObject = new GameObject($"EvacuationRoute_Line_{lineIndex + 1}");
            routeObject.transform.SetParent(transform, false);
            routeLine = routeObject.AddComponent<LineRenderer>();
        }

        routeObject.SetActive(true);
        routeLine.enabled = true;
        _routeObjects.Add(routeObject);
        _routeLines.Add(routeLine);
        return routeLine;
    }

    private void ApplyLineAppearance(LineRenderer lineRenderer, Color lineColor, float lineWidth, bool loop)
    {
        float safeLineWidth = Mathf.Max(0.005f, lineWidth);

        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = loop;
        lineRenderer.widthMultiplier = safeLineWidth;
        lineRenderer.startWidth = safeLineWidth;
        lineRenderer.endWidth = safeLineWidth;
        lineRenderer.startColor = lineColor;
        lineRenderer.endColor = lineColor;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 4;
        lineRenderer.alignment = LineAlignment.View;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.sortingOrder = routeSortingOrder;

        if (!string.IsNullOrWhiteSpace(sortingLayerName))
            lineRenderer.sortingLayerName = sortingLayerName;

        Material material = GetRuntimeLineMaterial();

        if (material != null)
            lineRenderer.sharedMaterial = material;
    }

    private Material GetRuntimeLineMaterial()
    {
        if (_runtimeLineMaterial != null)
            return _runtimeLineMaterial;

        if (lineMaterial != null && lineMaterial.shader != null && !IsErrorShader(lineMaterial.shader))
        {
            _runtimeLineMaterial = new Material(lineMaterial)
            {
                name = "EvacuationRouteLine_Runtime",
            };
            ApplyMaterialColor(_runtimeLineMaterial, Color.white);
            return _runtimeLineMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        if (shader == null)
            return null;

        _runtimeLineMaterial = new Material(shader)
        {
            name = "EvacuationRouteLine_Runtime",
        };
        ApplyMaterialColor(_runtimeLineMaterial, Color.white);
        return _runtimeLineMaterial;
    }

    private static void ApplyMaterialColor(Material material, Color color)
    {
        if (material == null)
            return;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", color);

        if (material.HasProperty("_Color"))
            material.SetColor("_Color", color);
    }

    private static void DisableNonLineRenderers(GameObject root, LineRenderer routeLineRenderer)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];

            if (renderer == routeLineRenderer)
                continue;

            renderer.enabled = false;
        }
    }

    private static bool IsErrorShader(Shader shader)
    {
        return shader != null && shader.name.Contains("InternalErrorShader");
    }
}
