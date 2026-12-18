using System;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Interprets legacy mouse input using borrowed state and synchronous facade actions.</summary>
internal sealed class EvacuationInputController
{
    internal bool ShouldClearHover(EvacuationRouteVisualizer routeVisualizer)
    {
        return routeVisualizer == null || !routeVisualizer.HasDrawnRoutes;
    }

    internal bool TryGetHoverChange(EvacuationState state, string routeId, out string normalizedRouteId)
    {
        normalizedRouteId = EvacuationState.NormalizeGeoid(routeId);

        if (string.IsNullOrEmpty(normalizedRouteId))
            normalizedRouteId = null;

        return state.HoveredRouteId != normalizedRouteId;
    }

    internal void ProcessInput(
        EvacuationState state,
        Tilemap routeTilemap,
        EvacuationRouteVisualizer routeVisualizer,
        Camera mainCamera,
        Action<string, Vector2> setHoveredRoute,
        Action<Vector2> updateRouteTooltipPosition,
        Func<string, bool> toggleRouteSelection)
    {
        if (routeTilemap == null || routeVisualizer == null || mainCamera == null)
        {
            setHoveredRoute(null, Vector2.zero);
            return;
        }

        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2 mouseScreen = new(Input.mousePosition.x, Input.mousePosition.y);

        Vector3Int hoveredCell = routeTilemap.WorldToCell(mouseWorld);
        routeVisualizer.TryGetDrawnRouteIdForCell(hoveredCell, out string routeId);
        setHoveredRoute(routeId, mouseScreen);

        if (!string.IsNullOrEmpty(state.HoveredRouteId))
            updateRouteTooltipPosition(mouseScreen);

        // Sample the click after hover/tooltip callbacks, as in the facade's
        // original loop. Re-entrant listeners can change input or route state.
        if (!string.IsNullOrEmpty(routeId) && Input.GetMouseButtonDown(0))
        {
            // Hover listeners may redraw, filter or hide routes synchronously.
            // Re-read the actual drawn cell set after those callbacks.
            if (routeVisualizer.TryGetDrawnRouteIdForCell(hoveredCell, out string currentRouteId) &&
                !string.IsNullOrEmpty(currentRouteId))
            {
                toggleRouteSelection(currentRouteId);
            }
        }
    }
}
