using UnityEngine;

namespace FloodGame.Dev.ToolSystem
{
    public enum Dev_MapToolInputKind
    {
        PointerMoved,
        PrimaryPressed,
        PrimaryReleased,
        CancelGesture,
        SecondaryPressed
    }

    public enum Dev_MapToolInputResult
    {
        Ignored,
        Handled,
        GestureCanceled,
        Completed
    }

    public readonly struct Dev_MapToolInput
    {
        public Dev_MapToolInput(Dev_MapToolInputKind kind, Vector2? screenPosition = null)
        {
            Kind = kind;
            ScreenPosition = screenPosition;
        }

        public Dev_MapToolInputKind Kind { get; }
        public Vector2? ScreenPosition { get; }
    }

    public interface IDevMapToolHandler
    {
        // Readiness may inspect feature state. Enter runs only after the transition commits.
        bool CanEnter(out string reason);
        void Enter();
        void Exit();
        Dev_MapToolInputResult HandleMapInput(Dev_MapToolInput input);
    }
}
