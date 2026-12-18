using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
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
}
