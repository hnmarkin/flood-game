using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    internal static class Dev_ModifierResolver
    {
        internal static Dev_LedgerResult Resolve(Dev_ModifierTracker tracker,
            Dev_LedgerTransaction<Dev_ModifierContribution> applied,
            Dev_LedgerTransaction<Dev_ModifierContribution> reversed,
            out Dictionary<Dev_ModifierKey, float> values)
        {
            values = new Dictionary<Dev_ModifierKey, float>();
            var affected = applied ?? reversed;
            foreach (var item in affected.Entries)
            {
                if (!tracker.Definitions.TryGetValue(item.Key, out var definition))
                    return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidArgument, $"Unknown modifier '{item.Key}'.");
                if (!IsFinite(item.Amount))
                    return Dev_LedgerResult.Failure(Dev_LedgerError.InvalidValue,
                        $"Modifier {item.Key} cannot use {item.Amount} with {definition.Composition} composition.");
                if (values.ContainsKey(item.Key))
                    continue;

                double resolved = tracker.Baseline[item.Key];
                foreach (var transaction in tracker.History)
                {
                    if (transaction.Source != Dev_LedgerSource.ScenarioBaseline &&
                        transaction != reversed && transaction.IsApplied)
                        resolved = ComposeEntries(definition, resolved, transaction.Entries);
                }
                if (applied != null)
                    resolved = ComposeEntries(definition, resolved, applied.Entries);
                if (double.IsNaN(resolved) || resolved < definition.Minimum || resolved > definition.Maximum)
                    return Dev_LedgerResult.Failure(Dev_LedgerError.OutOfBounds,
                        $"Modifier {item.Key} would resolve to {resolved}, outside [{definition.Minimum}, {definition.Maximum}].");
                float amount = (float)resolved;
                if (!IsCompatibleWithWater(item.Key, amount))
                    return Dev_LedgerResult.Failure(Dev_LedgerError.OutOfBounds,
                        $"Modifier {item.Key} would resolve to {amount}, outside its Water simulation range.");
                values.Add(item.Key, amount);
            }
            return Dev_LedgerResult.Success();
        }

        private static double ComposeEntries(Dev_ModifierDefinition definition, double resolved,
            IReadOnlyList<Dev_ModifierContribution> entries)
        {
            foreach (var entry in entries)
            {
                if (entry.Key == definition.Key)
                    resolved = definition.Compose(resolved, entry.Amount);
            }
            return resolved;
        }

        internal static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal static bool IsCompatibleWithWater(Dev_ModifierKey key, float value)
        {
            switch (key)
            {
                case Dev_ModifierKey.EventPacing:
                    return value > 0f;
                case Dev_ModifierKey.DrainageEfficiency:
                case Dev_ModifierKey.RainfallRate:
                case Dev_ModifierKey.AntecedentWetness:
                case Dev_ModifierKey.ExternalWaterLoad:
                case Dev_ModifierKey.WindStress:
                    return value >= 0f;
                default:
                    return true;
            }
        }
    }
}
