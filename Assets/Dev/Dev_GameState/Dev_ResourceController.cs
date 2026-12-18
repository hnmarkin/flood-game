using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    internal sealed class Dev_ResourceTracker : Dev_LedgerTracker<Dev_ResourceKey, int, Dev_ResourceDelta>
    {
        internal Dictionary<Dev_ResourceKey, Dev_ResourceDefinition> Definitions { get; set; }
    }

    internal static class Dev_ResourceResolver
    {
        internal static Dev_LedgerResult Resolve(Dev_ResourceTracker tracker,
            Dev_LedgerTransaction<Dev_ResourceDelta> applied, Dev_LedgerTransaction<Dev_ResourceDelta> reversed,
            out Dictionary<Dev_ResourceKey, int> values)
        {
            values = new Dictionary<Dev_ResourceKey, int>();
            var totals = new Dictionary<Dev_ResourceKey, long>();
            foreach (var entry in (applied ?? reversed).Entries)
            {
                if (!tracker.Values.TryGetValue(entry.Key, out int current))
                    return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument, $"Unknown resource '{entry.Key}'.");
                if (!totals.TryGetValue(entry.Key, out long total))
                    total = current;
                totals[entry.Key] = total + (applied != null ? (long)entry.Amount : -(long)entry.Amount);
            }

            foreach (var pair in totals)
            {
                var definition = tracker.Definitions[pair.Key];
                if (pair.Value < definition.Minimum || pair.Value > definition.Maximum)
                    return Dev_LedgerResult.Failure(Dev_LedgerError.OutOfBounds,
                        $"Resource {pair.Key} would become {pair.Value}, outside [{definition.Minimum}, {definition.Maximum}].");
                values.Add(pair.Key, (int)pair.Value);
            }
            return Dev_LedgerResult.Success();
        }
    }

    public sealed class Dev_ResourceController
    {
        private readonly Dev_ResourceTracker _tracker = new Dev_ResourceTracker();

        public event Action<Dev_LedgerValueChange<Dev_ResourceKey, int>> OnResourceAmountChanged;

        public bool IsInitialized => _tracker.IsInitialized;
        public IReadOnlyList<Dev_LedgerTransaction<Dev_ResourceDelta>> GetHistory() => _tracker.SnapshotHistory();

        public int GetResourceAmount(Dev_ResourceKey key)
        {
            if (!IsInitialized)
                throw new InvalidOperationException("The resource ledger has no initialized scenario.");
            return _tracker.Values[key];
        }

        public bool TryGetResourceAmount(Dev_ResourceKey key, out int value)
        {
            value = default;
            return IsInitialized && _tracker.Values.TryGetValue(key, out value);
        }

        public Dev_LedgerResult CanApplyResourceDeltas(string sourceId, IReadOnlyList<Dev_ResourceDelta> entries) =>
            PrepareApply(null, sourceId, null, entries, out _);

        public Dev_LedgerResult TryApplyResourceDeltas(string sourceId, IReadOnlyList<Dev_ResourceDelta> entries)
        {
            var result = PrepareApply(null, sourceId, null, entries, out var change);
            if (!result.Succeeded)
                return result;
            Commit(change);
            BeginPublishing();
            try { Publish(change); }
            finally { EndPublishing(); }
            return result;
        }

        internal bool IsPublishing => _tracker.IsPublishing;
        internal void BeginPublishing() => _tracker.IsPublishing = true;
        internal void EndPublishing() => _tracker.IsPublishing = false;

        internal Dev_LedgerTransaction<Dev_ResourceDelta> FindPreparationAction(string actionId) =>
            _tracker.FindPreparationAction(actionId);

        internal Dev_LedgerTransaction<Dev_ResourceDelta> FindLatestAppliedPreparationAction(int windowId) =>
            _tracker.FindLatestAppliedPreparationAction(windowId);

        internal Dev_LedgerResult PreparePreparationApply(string actionId, string sourceId, int windowId,
            IReadOnlyList<Dev_ResourceDelta> entries, out PreparedChange change) =>
            PrepareApply(actionId, sourceId, windowId, entries, out change);

        internal Dev_LedgerResult PreparePreparationUndo(string actionId, out PreparedChange change)
        {
            change = null;
            var result = _tracker.GetReversibleAction(actionId, out var reversed);
            return result.Succeeded ? Prepare(null, reversed, out change) : result;
        }

        internal void Commit(PreparedChange change) => _tracker.Commit(change.Applied, change.Reversed, change.Values);
        internal void Publish(PreparedChange change) =>
            Dev_ResourceTracker.Publish(OnResourceAmountChanged, change.ValueChanges);

        private Dev_LedgerResult PrepareApply(string actionId, string sourceId, int? windowId,
            IReadOnlyList<Dev_ResourceDelta> entries, out PreparedChange change)
        {
            change = null;
            var result = _tracker.MakeTransaction(actionId, sourceId, windowId, entries, out var applied);
            return result.Succeeded ? Prepare(applied, null, out change) : result;
        }

        private Dev_LedgerResult Prepare(Dev_LedgerTransaction<Dev_ResourceDelta> applied,
            Dev_LedgerTransaction<Dev_ResourceDelta> reversed, out PreparedChange change)
        {
            change = null;
            var result = Dev_ResourceResolver.Resolve(_tracker, applied, reversed, out var values);
            if (result.Succeeded)
                change = new PreparedChange(applied, reversed, values, _tracker.GetValueChanges(values));
            return result;
        }

        internal void Initialize(Dictionary<Dev_ResourceKey, Dev_ResourceDefinition> definitions,
            Dictionary<Dev_ResourceKey, int> startingValues)
        {
            _tracker.Definitions = definitions;
            _tracker.Initialize(startingValues);
        }

        internal void Clear()
        {
            _tracker.Clear();
            _tracker.Definitions = null;
        }

        internal sealed class PreparedChange
        {
            internal PreparedChange(Dev_LedgerTransaction<Dev_ResourceDelta> applied,
                Dev_LedgerTransaction<Dev_ResourceDelta> reversed, Dictionary<Dev_ResourceKey, int> values,
                List<Dev_LedgerValueChange<Dev_ResourceKey, int>> valueChanges)
            {
                Applied = applied;
                Reversed = reversed;
                Values = values;
                ValueChanges = valueChanges;
            }

            internal Dev_LedgerTransaction<Dev_ResourceDelta> Applied { get; }
            internal Dev_LedgerTransaction<Dev_ResourceDelta> Reversed { get; }
            internal Dictionary<Dev_ResourceKey, int> Values { get; }
            internal List<Dev_LedgerValueChange<Dev_ResourceKey, int>> ValueChanges { get; }
        }
    }
}
