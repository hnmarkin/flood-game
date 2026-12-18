using System;
using FloodGame.Dev.GameState;
using UnityEngine;
using UnityEngine.InputSystem;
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
        private readonly InputAction _pan;
        private readonly InputAction _zoom;
        private bool _enabled;
        private bool _disposed;

        public Dev_MapInputController(InputActionAsset asset, IDevGameState gameState)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            _gameState = gameState ?? throw new ArgumentNullException(nameof(gameState));
            _asset = Object.Instantiate(asset);
            try
            {
                _map = _asset.FindActionMap("Map", throwIfNotFound: true);
                _pointerPosition = _map.FindAction("PointerPosition", throwIfNotFound: true);
                _primary = _map.FindAction("Primary", throwIfNotFound: true);
                _secondary = _map.FindAction("Secondary", throwIfNotFound: true);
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
        public event Action PrimaryReleasedOrCanceled;
        public event Action SecondaryPressed;
        public event Action<Vector2> PanChanged;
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
            _pan.performed += OnPanChanged;
            _pan.canceled += OnPanCanceled;
            _zoom.performed += OnZoom;
            _gameState.OnGameFlowChanged += OnGameFlowChanged;
            _gameState.OnGamePhaseChanged += OnGamePhaseChanged;
            RefreshMap();
        }

        public void Disable()
        {
            if (!_enabled)
                return;

            _enabled = false;
            _gameState.OnGameFlowChanged -= OnGameFlowChanged;
            _gameState.OnGamePhaseChanged -= OnGamePhaseChanged;
            _pointerPosition.performed -= OnPointerPosition;
            _primary.performed -= OnPrimaryPressed;
            _primary.canceled -= OnPrimaryReleasedOrCanceled;
            _secondary.performed -= OnSecondaryPressed;
            _pan.performed -= OnPanChanged;
            _pan.canceled -= OnPanCanceled;
            _zoom.performed -= OnZoom;
            _map.Disable();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Disable();
            DestroyAsset();
        }

        private void DestroyAsset()
        {
            if (Application.isPlaying)
                Object.Destroy(_asset);
            else
                Object.DestroyImmediate(_asset);
        }

        private bool CanDeliverInput()
        {
            return _enabled && _gameState.GetGameFlow() == GameFlow.Gameplay
                && _gameState.GetGamePhase() is GamePhase.Preparation or GamePhase.Crisis;
        }

        private void RefreshMap()
        {
            if (CanDeliverInput())
                _map.Enable();
            else
                _map.Disable();
        }

        private void OnGameFlowChanged(GameFlowChangedEventArgs args)
        {
            RefreshMap();
        }

        private void OnGamePhaseChanged(GamePhaseChangedEventArgs args)
        {
            // Game State resets Phase before leaving Gameplay during teardown.
            // Game Flow owns reopening the map when the next scenario starts.
            if (_gameState.GetGamePhase() == GamePhase.Scoring)
                _map.Disable();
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
            if (CanDeliverInput())
                PrimaryReleasedOrCanceled?.Invoke();
        }

        private void OnSecondaryPressed(InputAction.CallbackContext context)
        {
            if (CanDeliverInput())
                SecondaryPressed?.Invoke();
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

        private void OnZoom(InputAction.CallbackContext context)
        {
            if (!CanDeliverInput())
                return;

            float delta = context.ReadValue<float>();
            if (delta != 0)
                Zoomed?.Invoke(delta);
        }
    }
}
