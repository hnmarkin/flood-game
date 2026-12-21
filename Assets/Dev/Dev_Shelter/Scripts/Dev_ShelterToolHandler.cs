using FloodGame.Dev.ToolSystem;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Routes exclusive map gestures to the existing Shelter placement controller.</summary>
public sealed class Dev_ShelterToolHandler : IDevMapToolHandler
{
    private readonly ShelterController _shelter;
    private bool _held;

    public Dev_ShelterToolHandler(ShelterController shelter)
    {
        _shelter = shelter;
    }

    public bool CanEnter(out string reason)
    {
        if (_shelter != null)
            return _shelter.CanEnterShelterPlacementMode(out reason);

        reason = "Shelter controller is missing.";
        return false;
    }

    public void Enter()
    {
        _shelter.EnterShelterPlacementMode();
    }

    public void Exit()
    {
        _held = false;
        _shelter.ExitShelterPlacementMode();
    }

    public Dev_MapToolInputResult HandleMapInput(Dev_MapToolInput input)
    {
        switch (input.Kind)
        {
            case Dev_MapToolInputKind.PointerMoved:
                if (TryGetCell(input.ScreenPosition, out var hoveredCell))
                    _shelter.HandlePlacementHover(hoveredCell);
                else
                    _shelter.HandlePlacementPointerUnavailable();
                return Dev_MapToolInputResult.Handled;

            case Dev_MapToolInputKind.PrimaryPressed:
                _held = true;
                return Dev_MapToolInputResult.Handled;

            case Dev_MapToolInputKind.PrimaryReleased when _held:
                _held = false;
                if (!TryGetCell(input.ScreenPosition, out var releaseCell))
                    return Dev_MapToolInputResult.Ignored;

                _shelter.HandlePlacementRelease(releaseCell);
                return _shelter.IsShelterPlacementModeActive
                    ? Dev_MapToolInputResult.Handled
                    : Dev_MapToolInputResult.Completed;

            case Dev_MapToolInputKind.CancelGesture when _held:
                _held = false;
                return Dev_MapToolInputResult.GestureCanceled;

            default:
                return Dev_MapToolInputResult.Ignored;
        }
    }

    private bool TryGetCell(Vector2? position, out Vector3Int cell)
    {
        Camera camera = _shelter.MainCamera;
        Tilemap tilemap = _shelter.PlacementTilemap;
        cell = default;
        if (!position.HasValue || camera == null || tilemap == null)
            return false;

        Vector3 screen = position.Value;
        screen.z = -camera.transform.position.z;
        Vector3 world = camera.ScreenToWorldPoint(screen);
        world.z = 0f;
        cell = tilemap.WorldToCell(world);
        return true;
    }
}
