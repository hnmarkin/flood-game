using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    /// <summary>Applies and undoes a player's Preparation action across both ledgers.</summary>
    public sealed class Dev_PreparationTransactionController
    {
        private readonly Dev_GameStateController _gameState;
        private readonly Dev_ModifierController _modifiers;
        private readonly Dev_ResourceController _resources;

        public Dev_PreparationTransactionController(
            Dev_GameStateController gameState,
            Dev_ModifierController modifiers,
            Dev_ResourceController resources)
        {
            _gameState = gameState ?? throw new ArgumentNullException(nameof(gameState));
            _modifiers = modifiers ?? throw new ArgumentNullException(nameof(modifiers));
            _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        }

        public Dev_LedgerResult CanApplyPreparationAction(
            string actionId,
            string sourceId,
            IReadOnlyList<Dev_ModifierContribution> contributions,
            IReadOnlyList<Dev_ResourceDelta> deltas)
        {
            return PrepareApply(actionId, sourceId, contributions, deltas, out _, out _);
        }

        public Dev_LedgerResult TryApplyPreparationAction(
            string actionId,
            string sourceId,
            IReadOnlyList<Dev_ModifierContribution> contributions,
            IReadOnlyList<Dev_ResourceDelta> deltas)
        {
            Dev_LedgerResult result = PrepareApply(actionId, sourceId, contributions, deltas,
                out Dev_ModifierController.PreparedChange modifierChange,
                out Dev_ResourceController.PreparedChange resourceChange);
            if (result.Succeeded)
                Commit(modifierChange, resourceChange);

            return result;
        }

        public Dev_LedgerResult CanUndoPreparationAction(string actionId)
        {
            return PrepareUndo(actionId, out _, out _);
        }

        public Dev_LedgerResult TryUndoPreparationAction(string actionId)
        {
            Dev_LedgerResult result = PrepareUndo(actionId, out Dev_ModifierController.PreparedChange modifierChange,
                out Dev_ResourceController.PreparedChange resourceChange);
            if (result.Succeeded)
                Commit(modifierChange, resourceChange);

            return result;
        }

        private Dev_LedgerResult PrepareApply(
            string actionId,
            string sourceId,
            IReadOnlyList<Dev_ModifierContribution> contributions,
            IReadOnlyList<Dev_ResourceDelta> deltas,
            out Dev_ModifierController.PreparedChange modifierChange,
            out Dev_ResourceController.PreparedChange resourceChange)
        {
            modifierChange = default;
            resourceChange = default;
            Dev_LedgerResult windowResult = ValidateWindow(actionId, out int window);
            if (!windowResult.Succeeded)
                return windowResult;

            if (string.IsNullOrWhiteSpace(sourceId) ||
                contributions == null || deltas == null || (contributions.Count == 0 && deltas.Count == 0))
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument,
                    $"Preparation action '{actionId}' requires a source ID and at least one ledger entry.");
            }

            Dev_LedgerResult result =
                _modifiers.PreparePreparationApply(actionId, sourceId, window, contributions, out modifierChange);
            return result.Succeeded
                ? _resources.PreparePreparationApply(actionId, sourceId, window, deltas, out resourceChange)
                : result;
        }

        private Dev_LedgerResult PrepareUndo(
            string actionId,
            out Dev_ModifierController.PreparedChange modifierChange,
            out Dev_ResourceController.PreparedChange resourceChange)
        {
            modifierChange = default;
            resourceChange = default;
            Dev_LedgerResult windowResult = ValidateWindow(actionId, out int window);
            if (!windowResult.Succeeded)
                return windowResult;

            Dev_LedgerTransaction<Dev_ResourceDelta> action = _resources.FindPreparationAction(actionId);
            if (action == null)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.UnknownAction,
                    $"Preparation action '{actionId}' was not found.");
            }
            if (action.WindowId != window)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.OutOfWindow,
                    $"Preparation action '{actionId}' belongs to decision window {action.WindowId}, not {window}.");
            }
            if (!action.IsApplied)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidState,
                    $"Preparation action '{actionId}' has already been undone.");
            }

            Dev_LedgerTransaction<Dev_ResourceDelta> latest = _resources.FindLatestAppliedPreparationAction(window);
            if (latest == null || latest.ActionId != actionId)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.NotTopmost,
                    $"Preparation action '{actionId}' cannot be undone before the latest action '{latest?.ActionId}'.");
            }

            Dev_LedgerResult result = _modifiers.PreparePreparationUndo(actionId, out modifierChange);
            return result.Succeeded ? _resources.PreparePreparationUndo(actionId, out resourceChange) : result;
        }

        private Dev_LedgerResult ValidateWindow(string actionId, out int window)
        {
            window = 0;
            if (_gameState.IsPublishingPreparationTransaction || _modifiers.IsPublishing || _resources.IsPublishing)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.ReentrantWrite,
                    "Preparation transactions are unavailable during ledger notifications.");
            }
            if (string.IsNullOrWhiteSpace(actionId))
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument,
                    "A Preparation action ID is required.");
            }

            int? currentWindow = _gameState.GetOpenPreparationDecisionWindow();
            if (!currentWindow.HasValue)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidState,
                    $"Preparation action '{actionId}' requires Gameplay and an open Preparation decision window.");
            }
            if (!_modifiers.IsInitialized || !_resources.IsInitialized)
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.NotInitialized,
                    $"Preparation action '{actionId}' requires both ledgers to be initialized.");
            }
            if (!_gameState.OwnsPreparationLedgers(_modifiers, _resources))
            {
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidState,
                    $"Preparation action '{actionId}' requires the ledgers belonging to the active scenario.");
            }

            window = currentWindow.Value;
            return Dev_LedgerResult.Success();
        }

        private void Commit(
            Dev_ModifierController.PreparedChange modifierChange,
            Dev_ResourceController.PreparedChange resourceChange)
        {
            _modifiers.Commit(modifierChange);
            _resources.Commit(resourceChange);

            _gameState.IsPublishingPreparationTransaction = true;
            _modifiers.BeginPublishing();
            _resources.BeginPublishing();
            try
            {
                _modifiers.Publish(modifierChange);
            }
            finally
            {
                try
                {
                    _resources.Publish(resourceChange);
                }
                finally
                {
                    _resources.EndPublishing();
                    _modifiers.EndPublishing();
                    _gameState.IsPublishingPreparationTransaction = false;
                }
            }
        }
    }
}
