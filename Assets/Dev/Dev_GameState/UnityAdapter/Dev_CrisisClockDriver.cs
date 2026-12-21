using UnityEngine;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_CrisisClockDriver : MonoBehaviour
    {
        private IDevGameState gameState;
        private int skipUpdateFrame = -1;

        public void Bind(IDevGameState state)
        {
            Unsubscribe();
            gameState = state;
            skipUpdateFrame = Time.frameCount;

            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable()
        {
            skipUpdateFrame = Time.frameCount;
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (gameState == null)
                return;

            gameState.OnGameFlowChanged += OnGameFlowChanged;
            gameState.OnCrisisStartAcknowledged += OnCrisisStartAcknowledged;
        }

        private void Unsubscribe()
        {
            if (gameState == null)
                return;

            gameState.OnGameFlowChanged -= OnGameFlowChanged;
            gameState.OnCrisisStartAcknowledged -= OnCrisisStartAcknowledged;
        }

        private void OnGameFlowChanged(GameFlowChangedEventArgs args)
        {
            if (args.Current == GameFlow.Gameplay && args.Previous == GameFlow.Pause)
                skipUpdateFrame = Time.frameCount;
        }

        private void OnCrisisStartAcknowledged(CrisisStartAcknowledgedEventArgs args)
        {
            skipUpdateFrame = Time.frameCount;
        }

        private void Update()
        {
            if (Time.frameCount == skipUpdateFrame || gameState == null || !gameState.IsCrisisTimeAdvancing())
                return;

            float deltaSeconds = Time.unscaledDeltaTime;
            if (deltaSeconds <= 0f)
                return;

            GameStateResult result = gameState.TryAdvanceCrisisTime(deltaSeconds);
            if (!result.Succeeded)
                Debug.LogWarning($"Crisis clock failed to advance: {result.Message}", this);
        }
    }
}
