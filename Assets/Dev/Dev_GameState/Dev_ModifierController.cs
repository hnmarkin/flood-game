using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_ModifierController
    {
        private readonly Dev_ModifierTracker _tracker = new Dev_ModifierTracker();

        public event Action<Dev_LedgerValueChange<Dev_ModifierKey, float>> OnModifierValueChanged;

        public bool IsInitialized => _tracker.IsInitialized;
        public IReadOnlyList<Dev_LedgerTransaction<Dev_ModifierContribution>> GetHistory() => _tracker.SnapshotHistory();

        public float GetModifierValue(Dev_ModifierKey key)
        {
            if (!IsInitialized)
                throw new InvalidOperationException("The modifier ledger has no initialized scenario.");
            return _tracker.Values[key];
        }

        public bool TryGetModifierValue(Dev_ModifierKey key, out float value)
        {
            value = default;
            return IsInitialized && _tracker.Values.TryGetValue(key, out value);
        }

        public Dev_LedgerResult CanSetModifierContributions(string sourceId, IReadOnlyList<Dev_ModifierContribution> entries) =>
            PrepareApply(null, sourceId, null, entries, out _);

        public Dev_LedgerResult TrySetModifierContributions(string sourceId, IReadOnlyList<Dev_ModifierContribution> entries)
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

        internal Dev_LedgerResult PreparePreparationApply(string actionId, string sourceId, int windowId,
            IReadOnlyList<Dev_ModifierContribution> entries, out PreparedChange change) =>
            PrepareApply(actionId, sourceId, windowId, entries, out change);

        internal Dev_LedgerResult PreparePreparationUndo(string actionId, out PreparedChange change)
        {
            change = null;
            var result = _tracker.GetReversibleAction(actionId, out var reversed);
            return result.Succeeded ? Prepare(null, reversed, out change) : result;
        }

        internal void Commit(PreparedChange change) => _tracker.Commit(change.Applied, change.Reversed, change.Values);
        internal void Publish(PreparedChange change) =>
            Dev_ModifierTracker.Publish(OnModifierValueChanged, change.ValueChanges);

        private Dev_LedgerResult PrepareApply(string actionId, string sourceId, int? windowId,
            IReadOnlyList<Dev_ModifierContribution> entries, out PreparedChange change)
        {
            change = null;
            var result = _tracker.MakeTransaction(actionId, sourceId, windowId, entries, out var applied);
            return result.Succeeded ? Prepare(applied, null, out change) : result;
        }

        private Dev_LedgerResult Prepare(Dev_LedgerTransaction<Dev_ModifierContribution> applied,
            Dev_LedgerTransaction<Dev_ModifierContribution> reversed, out PreparedChange change)
        {
            change = null;
            var result = Dev_ModifierResolver.Resolve(_tracker, applied, reversed, out var values);
            if (result.Succeeded)
                change = new PreparedChange(applied, reversed, values, _tracker.GetValueChanges(values));
            return result;
        }

        internal void Initialize(Dictionary<Dev_ModifierKey, Dev_ModifierDefinition> definitions,
            Dictionary<Dev_ModifierKey, float> baseline)
        {
            var entries = new List<Dev_ModifierContribution>(baseline.Count);
            foreach (var pair in baseline)
                entries.Add(new Dev_ModifierContribution(pair.Key, pair.Value));
            var transaction = new Dev_LedgerTransaction<Dev_ModifierContribution>(null,
                Dev_ModifierTracker.BaselineSourceId, Dev_LedgerSource.ScenarioBaseline, null, entries.AsReadOnly());
            _tracker.Definitions = definitions;
            _tracker.Baseline = baseline;
            _tracker.Initialize(new Dictionary<Dev_ModifierKey, float>(baseline), transaction);
        }

        internal void Clear()
        {
            _tracker.Clear();
            _tracker.Definitions = null;
            _tracker.Baseline = null;
        }

        internal sealed class PreparedChange
        {
            internal PreparedChange(Dev_LedgerTransaction<Dev_ModifierContribution> applied,
                Dev_LedgerTransaction<Dev_ModifierContribution> reversed, Dictionary<Dev_ModifierKey, float> values,
                List<Dev_LedgerValueChange<Dev_ModifierKey, float>> valueChanges)
            {
                Applied = applied;
                Reversed = reversed;
                Values = values;
                ValueChanges = valueChanges;
            }

            internal Dev_LedgerTransaction<Dev_ModifierContribution> Applied { get; }
            internal Dev_LedgerTransaction<Dev_ModifierContribution> Reversed { get; }
            internal Dictionary<Dev_ModifierKey, float> Values { get; }
            internal List<Dev_LedgerValueChange<Dev_ModifierKey, float>> ValueChanges { get; }
        }
    }
}
