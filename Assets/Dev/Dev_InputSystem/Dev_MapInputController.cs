using System;
using FloodGame.Dev.GameState;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using InputUpdates = UnityEngine.InputSystem.InputSystem;
using Object = UnityEngine.Object;

namespace FloodGame.Dev.InputSystem
{
    public sealed class Dev_MapInputController : IDisposable
    {
        private readonly IDevGameState _gameState;
        private readonly InputActionAsset _asset;
        private readonly InputActionMap _map;
        private readonly InputAction _pointerPosition;
        private readonly InputAction _primary;
        private readonly InputAction _secondary;
        private readonly InputAction _escape;
        private readonly InputAction _pan;
        private readonly InputAction _zoom;
        private readonly Func<Rect> _getEdgePanViewport;
        private readonly float _edgePanWidth;
        private bool _enabled;
        private bool _mapInputEnabled;
        private bool _disposed;
        private float _pendingZoom;
        private Vector2 _edgePanDirection;

        public Dev_MapInputController(InputActionAsset asset, IDevGameState gameState)
            : this(asset, gameState, null)
        {
        }

        public Dev_MapInputController(
            InputActionAsset asset,
            IDevGameState gameState,
            Func<Rect> getEdgePanViewport,
            float edgePanWidth = 24f)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            _gameState = gameState ?? throw new ArgumentNullException(nameof(gameState));
            if (getEdgePanViewport != null && (!(edgePanWidth > 0f) || float.IsInfinity(edgePanWidth)))
                throw new ArgumentOutOfRangeException(nameof(edgePanWidth));

            _getEdgePanViewport = getEdgePanViewport;
            _edgePanWidth = edgePanWidth;
            _asset = Object.Instantiate(asset);
            try
            {
                _map = _asset.FindActionMap("Map", throwIfNotFound: true);
                _pointerPosition = _map.FindAction("PointerPosition", throwIfNotFound: true);
                _primary = _map.FindAction("Primary", throwIfNotFound: true);
                _secondary = _map.FindAction("Secondary", throwIfNotFound: true);
                _escape = _map.FindAction("Escape", throwIfNotFound: true);
                _pan = _map.FindAction("Pan", throwIfNotFound: true);
                _zoom = _map.FindAction("Zoom", throwIfNotFound: true);
            }
            catch
            {
                DestroyAsset();
                throw;
            }
        }

        public event Action<Vector2> PointerPositionChanged;
        public event Action PrimaryPressed;
        public event Action PrimaryReleased;
        public event Action PrimaryCanceled;
        public event Action SecondaryPressed;
        public event Action EscapePressed;
        public event Action Disabled;
        public event Action<Vector2> PanChanged;
        public event Action<Vector2> EdgePanChanged;
        public event Action<float> Zoomed;

        public void Enable()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(Dev_MapInputController));
            if (_enabled)
                return;

            _enabled = true;
            _pointerPosition.performed += OnPointerPosition;
            _primary.performed += OnPrimaryPressed;
            _primary.canceled += OnPrimaryReleasedOrCanceled;
            _secondary.performed += OnSecondaryPressed;
            _escape.performed += OnEscapePressed;
            _pan.performed += OnPanChanged;
            _pan.canceled += OnPanCanceled;
            _zoom.performed += OnZoom;
            InputUpdates.onAfterUpdate += PublishZoom;
            if (_getEdgePanViewport != null)
                InputUpdates.onAfterUpdate += UpdateEdgePan;
            _gameState.OnGameFlowChanged += OnGameFlowChanged;
            _gameState.OnGamePhaseChanged += OnGamePhaseChanged;
            _gameState.OnScenarioEnding += OnScenarioEnding;
            SetMapInputEnabled(GameplayPermitsInput());
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _gameState.OnGameFlowChanged -= OnGameFlowChanged;
            _gameState.OnGamePhaseChanged -= OnGamePhaseChanged;
            _gameState.OnScenarioEnding -= OnScenarioEnding;
            _pointerPosition.performed -= OnPointerPosition;
            _primary.performed -= OnPrimaryPressed;
            _primary.canceled -= OnPrimaryReleasedOrCanceled;
            _secondary.performed -= OnSecondaryPressed;
            _escape.performed -= OnEscapePressed;
            _pan.performed -= OnPanChanged;
            _pan.canceled -= OnPanCanceled;
            _zoom.performed -= OnZoom;
            InputUpdates.onAfterUpdate -= PublishZoom;
            if (_getEdgePanViewport != null)
                InputUpdates.onAfterUpdate -= UpdateEdgePan;
            SetMapInputEnabled(false);
            Disabled?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Disable();
            DestroyAsset();
        }

        public bool TryGetPointerPosition(out Vector2 position)
        {
            position = default;
            if (!CanDeliverInput())
                return false;

            var controls = _pointerPosition.controls;
            var pointer = _pointerPosition.activeControl as InputControl<Vector2>;
            if (pointer == null && controls.Count > 0)
                pointer = controls[0] as InputControl<Vector2>;

            if (pointer == null)
                return false;

            position = pointer.ReadValue();
            return true;
        }

        public Vector2 GetEdgePanDirection()
        {
            return CanDeliverInput() ? _edgePanDirection : Vector2.zero;
        }

        public bool IsMapInputEnabled() => CanDeliverInput();

        private void DestroyAsset()
        {
            if (Application.isPlaying)
                Object.Destroy(_asset);
            else
                Object.DestroyImmediate(_asset);
        }

        private bool CanDeliverInput()
        {
            return _mapInputEnabled && GameplayPermitsInput();
        }

        private bool GameplayPermitsInput()
        {
            return _gameState.GetGameFlow() == GameFlow.Gameplay
                && _gameState.GetGamePhase() is GamePhase.Preparation or GamePhase.Crisis;
        }

        private void SetMapInputEnabled(bool enabled)
        {
            _mapInputEnabled = enabled;
            if (enabled)
                _map.Enable();
            else
            {
                _pendingZoom = 0;
                _edgePanDirection = Vector2.zero;
                _map.Disable();
            }
        }

        private void OnGameFlowChanged(GameFlowChangedEventArgs args)
        {
            if (_enabled)
                SetMapInputEnabled(GameplayPermitsInput());
        }

        private void OnGamePhaseChanged(GamePhaseChangedEventArgs args)
        {
            // Game State resets Phase before leaving Gameplay during teardown.
            // Game Flow owns reopening the map when the next scenario starts.
            if (_enabled && _gameState.GetGamePhase() == GamePhase.Scoring)
                SetMapInputEnabled(false);
        }

        private void OnScenarioEnding(ScenarioEndingEventArgs args)
        {
            if (_enabled)
                SetMapInputEnabled(false);
        }

        private void OnPointerPosition(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                PointerPositionChanged?.Invoke(context.ReadValue<Vector2>());
        }

        private void OnPrimaryPressed(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                PrimaryPressed?.Invoke();
        }

        private void OnPrimaryReleasedOrCanceled(InputAction.CallbackContext context)
        {
            if (!CanDeliverInput())
                return;

            // Input System cancels an active button before clearing it on a device reset.
            if (!context.control.device.added || !context.control.device.enabled ||
                context.control is ButtonControl button &&
                button.ReadValue() > button.pressPointOrDefault * InputUpdates.settings.buttonReleaseThreshold)
            {
                PrimaryCanceled?.Invoke();
            }
            else
            {
                PrimaryReleased?.Invoke();
            }
        }

        private void OnSecondaryPressed(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                SecondaryPressed?.Invoke();
        }

        private void OnEscapePressed(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                EscapePressed?.Invoke();
        }

        private void OnPanChanged(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                PanChanged?.Invoke(context.ReadValue<Vector2>());
        }

        private void OnPanCanceled(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                PanChanged?.Invoke(Vector2.zero);
        }

        private void UpdateEdgePan()
        {
            if (!CanDeliverInput())
                return;

            var direction = Vector2.zero;
            if (TryGetPointerPosition(out var position))
            {
                Rect viewport = _getEdgePanViewport();
                if (viewport.Contains(position))
                {
                    direction.x = GetEdgeAxis(position.x, viewport.xMin, viewport.xMax);
                    direction.y = GetEdgeAxis(position.y, viewport.yMin, viewport.yMax);
                    direction.Normalize();
                }
            }

            if (direction == _edgePanDirection)
                return;

            _edgePanDirection = direction;
            EdgePanChanged?.Invoke(direction);
        }

        private float GetEdgeAxis(float position, float min, float max)
        {
            float width = Mathf.Min(_edgePanWidth, (max - min) * 0.5f);
            if (position < min + width)
                return -1f;
            if (position > max - width)
                return 1f;

            return 0f;
        }

        private void OnZoom(InputAction.CallbackContext context)
        {
            // Mouse scroll is cumulative within one Input System update.
            if (CanDeliverInput())
                _pendingZoom = context.ReadValue<float>();
        }

        private void PublishZoom()
        {
            float delta = _pendingZoom;
            _pendingZoom = 0;
            if (delta != 0 && CanDeliverInput())
                Zoomed?.Invoke(delta);
        }
    }
}
