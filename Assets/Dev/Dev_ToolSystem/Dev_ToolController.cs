using System;
using System.Collections.Generic;
using FloodGame.Dev.GameState;
using FloodGame.Dev.InputSystem;
using UnityEngine;

namespace FloodGame.Dev.ToolSystem
{
    public sealed class Dev_ToolController : IDisposable
    {
        private readonly Dev_GameStateController _gameState;
        private readonly Dev_MapInputController _input;
        private readonly Dictionary<ToolState, IDevMapToolHandler> _handlers = new();
        private readonly Func<Vector2, bool> _blocksMapAt;
        private IDevMapToolHandler _activeHandler;
        private IDevMapToolHandler _primaryOwner;
        private ToolState _enteredState;
        private bool _enabled;
        private bool _disposed;
        private bool _activating;
        private bool _changingHandler;

        public Dev_ToolController(
            Dev_GameStateController gameState,
            Dev_MapInputController input,
            IReadOnlyDictionary<ToolState, IDevMapToolHandler> handlers,
            Func<Vector2, bool> blocksMapAt)
        {
            _gameState = gameState ?? throw new ArgumentNullException(nameof(gameState));
            _input = input ?? throw new ArgumentNullException(nameof(input));
            _blocksMapAt = blocksMapAt ?? throw new ArgumentNullException(nameof(blocksMapAt));
            if (handlers == null)
                throw new ArgumentNullException(nameof(handlers));

            foreach (var pair in handlers)
            {
                if (pair.Key == ToolState.Normal || !Enum.IsDefined(typeof(ToolState), pair.Key) || pair.Value == null)
                    throw new ArgumentException("Map each supported non-Normal state to a handler.", nameof(handlers));

                _handlers.Add(pair.Key, pair.Value);
            }
        }

        public void Enable()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(Dev_ToolController));
            if (_enabled)
                return;

            _enabled = true;
            _gameState.OnToolStateChanged += OnToolStateChanged;
            _input.PointerPositionChanged += OnPointerMoved;
            _input.PrimaryPressed += OnPrimaryPressed;
            _input.PrimaryReleased += OnPrimaryReleased;
            _input.PrimaryCanceled += OnPrimaryCanceled;
            _input.SecondaryPressed += OnSecondaryPressed;
            _input.EscapePressed += OnEscapePressed;
            _input.Disabled += OnInputDisabled;
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _gameState.OnToolStateChanged -= OnToolStateChanged;
            _input.PointerPositionChanged -= OnPointerMoved;
            _input.PrimaryPressed -= OnPrimaryPressed;
            _input.PrimaryReleased -= OnPrimaryReleased;
            _input.PrimaryCanceled -= OnPrimaryCanceled;
            _input.SecondaryPressed -= OnSecondaryPressed;
            _input.EscapePressed -= OnEscapePressed;
            _input.Disabled -= OnInputDisabled;
            _gameState.ResetToolState();
            ExitHandler();
        }

        public void Dispose()
        {
            _disposed = true;
            Disable();
        }

        public GameStateResult TryActivate(ToolState state)
        {
            if (!_enabled || !_input.IsMapInputEnabled() || _activating || _changingHandler)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition, "Map tool activation is unavailable.");

            if (state == _gameState.GetToolState())
                return GameStateResult.Failure(GameStateFailureCode.RedundantRequest, "The requested Tool State is already active.");

            IDevMapToolHandler handler = null;
            if (state != ToolState.Normal && !_handlers.TryGetValue(state, out handler))
                return GameStateResult.Failure(GameStateFailureCode.InvalidArgument, $"No map handler is wired for {state}.");

            _activating = true;
            try
            {
                if (handler != null && !handler.CanEnter(out string reason))
                    return GameStateResult.Failure(GameStateFailureCode.InvalidTransition, reason);

                return _gameState.TrySetToolState(state);
            }
            finally
            {
                _activating = false;
            }
        }

        private void OnToolStateChanged(ToolStateChangedEventArgs args)
        {
            bool wasChangingHandler = _changingHandler;
            _changingHandler = true;
            try
            {
                ExitHandler();
                if (_enabled && _input.IsMapInputEnabled() && args.Current == _gameState.GetToolState() &&
                    _handlers.TryGetValue(args.Current, out var handler))
                {
                    _activeHandler = handler;
                    _enteredState = args.Current;
                    handler.Enter();
                }
            }
            finally
            {
                _changingHandler = wasChangingHandler;
            }

            if (_activeHandler != null && _input.TryGetPointerPosition(out var position))
                OnPointerMoved(position);
        }

        private void ExitHandler()
        {
            IDevMapToolHandler previous = _activeHandler;
            _primaryOwner = null;
            _activeHandler = null;
            previous?.Exit();
        }

        private void OnInputDisabled() => _gameState.ResetToolState();

        private void OnPointerMoved(Vector2 position)
        {
            if (CanRoute())
                Deliver(Dev_MapToolInputKind.PointerMoved, _blocksMapAt(position) ? null : position);
        }

        private void OnPrimaryPressed()
        {
            if (!CanRoute())
                return;

            // Only an eligible press grants ownership. The release never acquires it.
            if (_primaryOwner == null && TryGetMapPosition(out var position))
            {
                _primaryOwner = _activeHandler;
                Deliver(Dev_MapToolInputKind.PrimaryPressed, position);
            }
        }

        private void OnPrimaryReleased()
        {
            bool ownsRelease = _primaryOwner != null && _primaryOwner == _activeHandler;
            _primaryOwner = null;
            if (!ownsRelease || !CanRoute())
                return;

            if (TryGetMapPosition(out var position))
                Deliver(Dev_MapToolInputKind.PrimaryReleased, position);
            else
                Deliver(Dev_MapToolInputKind.CancelGesture);
        }

        private void OnPrimaryCanceled()
        {
            bool ownsGesture = _primaryOwner != null && _primaryOwner == _activeHandler;
            _primaryOwner = null;
            if (ownsGesture && CanRoute())
                Deliver(Dev_MapToolInputKind.CancelGesture);
        }

        private void OnSecondaryPressed()
        {
            if (CanRoute() && TryGetMapPosition(out var position))
                Deliver(Dev_MapToolInputKind.SecondaryPressed, position);
        }

        private void OnEscapePressed()
        {
            if (!CanRoute())
                return;

            _primaryOwner = null;
            if (Deliver(Dev_MapToolInputKind.CancelGesture) != Dev_MapToolInputResult.GestureCanceled)
                TryActivate(ToolState.Normal);
        }

        private bool CanRoute() => _enabled && !_changingHandler && _activeHandler != null &&
            _enteredState == _gameState.GetToolState() && _input.IsMapInputEnabled();

        private bool TryGetMapPosition(out Vector2 position) =>
            _input.TryGetPointerPosition(out position) && !_blocksMapAt(position);

        private Dev_MapToolInputResult Deliver(Dev_MapToolInputKind kind, Vector2? position = null)
        {
            IDevMapToolHandler handler = _activeHandler;
            var result = handler.HandleMapInput(new Dev_MapToolInput(kind, position));
            if (result == Dev_MapToolInputResult.Completed && handler == _activeHandler)
                _gameState.ResetToolState();

            return result;
        }
    }
}
