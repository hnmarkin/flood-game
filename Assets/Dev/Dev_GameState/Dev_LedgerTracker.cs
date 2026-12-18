using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FloodGame.Dev.GameState
{
    internal class Dev_LedgerTracker<TKey, TValue, TEntry>
    {
        internal const string BaselineSourceId = "ScenarioBaseline";
        private readonly List<Dev_LedgerTransaction<TEntry>> _history =
            new List<Dev_LedgerTransaction<TEntry>>();

        internal IReadOnlyList<Dev_LedgerTransaction<TEntry>> History => _history;
        internal Dictionary<TKey, TValue> Values { get; private set; }
        internal bool IsInitialized => Values != null;
        internal bool IsPublishing { get; set; }

        internal IReadOnlyList<Dev_LedgerTransaction<TEntry>> SnapshotHistory() =>
            Array.AsReadOnly(_history.ToArray());

        internal Dev_LedgerTransaction<TEntry> FindPreparationAction(string actionId) =>
            _history.Find(entry => entry.Source == Dev_LedgerSource.PreparationAction &&
                string.Equals(entry.ActionId, actionId, StringComparison.Ordinal));

        internal Dev_LedgerTransaction<TEntry> FindLatestAppliedPreparationAction(int windowId) =>
            _history.FindLast(entry => entry.Source == Dev_LedgerSource.PreparationAction &&
                entry.WindowId == windowId && entry.IsApplied);

        internal Dev_LedgerResult ValidateWrite()
        {
            if (IsPublishing)
                return Dev_LedgerResult.Failure(Dev_LedgerError.ReentrantWrite, "A ledger notification is in progress.");
            if (!IsInitialized)
                return Dev_LedgerResult.Failure(Dev_LedgerError.NotInitialized, "The ledger has no initialized scenario.");
            return Dev_LedgerResult.Success();
        }

        internal Dev_LedgerResult MakeTransaction(string actionId, string sourceId, int? windowId,
            IReadOnlyList<TEntry> entries, out Dev_LedgerTransaction<TEntry> transaction)
        {
            transaction = null;
            var result = ValidateWrite();
            if (!result.Succeeded)
                return result;
            if (string.IsNullOrWhiteSpace(sourceId) || entries == null || (!windowId.HasValue && entries.Count == 0))
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument, "A source ID and transaction payload are required.");
            if (sourceId == BaselineSourceId)
                return Dev_LedgerResult.Failure(Dev_LedgerError.ProtectedBaseline, "The scenario baseline is protected.");
            if (windowId.HasValue && string.IsNullOrWhiteSpace(actionId))
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument, "A Preparation action ID is required.");
            if (windowId.HasValue && FindPreparationAction(actionId) != null)
                return Dev_LedgerResult.Failure(Dev_LedgerError.DuplicateAction, $"Preparation action '{actionId}' already exists.");

            var source = windowId.HasValue ? Dev_LedgerSource.PreparationAction : Dev_LedgerSource.Gameplay;
            transaction = new Dev_LedgerTransaction<TEntry>(actionId, sourceId, source, windowId,
                new List<TEntry>(entries).AsReadOnly());
            return Dev_LedgerResult.Success();
        }

        internal Dev_LedgerResult GetReversibleAction(string actionId, out Dev_LedgerTransaction<TEntry> transaction)
        {
            transaction = null;
            var result = ValidateWrite();
            if (!result.Succeeded)
                return result;
            if (string.IsNullOrWhiteSpace(actionId))
                return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument, "A Preparation action ID is required.");
            transaction = FindPreparationAction(actionId);
            if (transaction == null || !transaction.IsApplied)
                return Dev_LedgerResult.Failure(Dev_LedgerError.UnknownAction, $"Preparation action '{actionId}' is not applied.");
            return Dev_LedgerResult.Success();
        }

        internal void Initialize(Dictionary<TKey, TValue> values, Dev_LedgerTransaction<TEntry> baseline = null)
        {
            Clear();
            Values = values;
            if (baseline != null)
                _history.Add(baseline);
        }

        internal void Clear()
        {
            Values = null;
            _history.Clear();
        }

        internal void Commit(Dev_LedgerTransaction<TEntry> applied, Dev_LedgerTransaction<TEntry> reversed,
            Dictionary<TKey, TValue> values)
        {
            if (applied != null)
                _history.Add(applied);
            if (reversed != null)
                _history[_history.IndexOf(reversed)] = reversed.Reversed();
            foreach (var pair in values)
                Values[pair.Key] = pair.Value;
        }

        internal List<Dev_LedgerValueChange<TKey, TValue>> GetValueChanges(Dictionary<TKey, TValue> values)
        {
            var changes = new List<Dev_LedgerValueChange<TKey, TValue>>();
            foreach (var pair in values)
            {
                var previous = Values[pair.Key];
                if (!EqualityComparer<TValue>.Default.Equals(previous, pair.Value))
                    changes.Add(new Dev_LedgerValueChange<TKey, TValue>(pair.Key, previous, pair.Value));
            }
            return changes;
        }

        internal static void Publish(Action<Dev_LedgerValueChange<TKey, TValue>> handlers,
            IReadOnlyList<Dev_LedgerValueChange<TKey, TValue>> changes)
        {
            if (handlers == null || changes.Count == 0)
                return;
            var subscribers = handlers.GetInvocationList();
            foreach (var change in changes)
            {
                foreach (Action<Dev_LedgerValueChange<TKey, TValue>> subscriber in subscribers)
                {
                    try
                    {
                        subscriber(change);
                    }
                    catch (Exception error)
                    {
                        Trace.TraceError("Ledger value-change subscriber failed for {0}: {1}", change.Key, error);
                    }
                }
            }
        }
    }
}
