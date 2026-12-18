using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    public enum Dev_ModifierKey
    {
        DrainageEfficiency,
        BaseInfrastructureResilience,
        RainfallRate,
        AntecedentWetness,
        ExternalWaterLoad,
        WindStress,
        EventPacing,
        DefensePlacementSpeed,
        EvacuationSpeed,
        WarningWindow
    }

    public enum Dev_ModifierCategory { Scenario, Crisis }
    public enum Dev_ModifierComposition { Additive, Multiplicative }

    public enum Dev_ResourceKey
    {
        Money,
        ActionPoints,
        ResidentialReputation,
        CorporateReputation,
        PoliticalReputation,
        Sandbags,
        Barriers,
        Pumps,
        Generators,
        EmergencyResponsePersonnel,
        CommunicationLevel
    }

    public enum Dev_LedgerError
    {
        None,
        InvalidArgument,
        NotInitialized,
        DuplicateAction,
        UnknownAction,
        OutOfWindow,
        NotTopmost,
        InvalidState,
        ReentrantWrite,
        InvalidValue,
        OutOfBounds,
        ProtectedBaseline
    }

    public readonly struct Dev_LedgerResult
    {
        private Dev_LedgerResult(Dev_LedgerError code, string message)
        {
            Code = code;
            Message = message;
        }

        public bool Succeeded => Code == Dev_LedgerError.None;
        public Dev_LedgerError Code { get; }
        public string Message { get; }

        public static Dev_LedgerResult Success() => new Dev_LedgerResult(Dev_LedgerError.None, string.Empty);

        public static Dev_LedgerResult Failure(Dev_LedgerError code, string message)
        {
            if (code == Dev_LedgerError.None)
                throw new ArgumentException("A failure code is required.", nameof(code));
            return new Dev_LedgerResult(code, message);
        }
    }

    public enum Dev_LedgerSource { ScenarioBaseline, Gameplay, PreparationAction }

    public sealed class Dev_LedgerTransaction<T>
    {
        internal Dev_LedgerTransaction(
            string actionId, string sourceId, Dev_LedgerSource source, int? windowId,
            IReadOnlyList<T> entries, bool isApplied = true)
        {
            ActionId = actionId;
            SourceId = sourceId;
            Source = source;
            WindowId = windowId;
            Entries = entries;
            IsApplied = isApplied;
        }

        public string ActionId { get; }
        public string SourceId { get; }
        public Dev_LedgerSource Source { get; }
        public int? WindowId { get; }
        public IReadOnlyList<T> Entries { get; }
        public bool IsApplied { get; }

        internal Dev_LedgerTransaction<T> Reversed() =>
            new Dev_LedgerTransaction<T>(ActionId, SourceId, Source, WindowId, Entries, false);
    }

    public readonly struct Dev_LedgerValueChange<TKey, TValue>
    {
        internal Dev_LedgerValueChange(TKey key, TValue previous, TValue current)
        {
            Key = key;
            Previous = previous;
            Current = current;
        }

        public TKey Key { get; }
        public TValue Previous { get; }
        public TValue Current { get; }
    }

    public readonly struct Dev_ModifierContribution
    {
        public Dev_ModifierContribution(Dev_ModifierKey key, float amount)
        {
            Key = key;
            Amount = amount;
        }

        public Dev_ModifierKey Key { get; }
        public float Amount { get; }
    }

    public readonly struct Dev_ResourceDelta
    {
        public Dev_ResourceDelta(Dev_ResourceKey key, int amount)
        {
            Key = key;
            Amount = amount;
        }

        public Dev_ResourceKey Key { get; }
        public int Amount { get; }
    }

    public sealed class Dev_ModifierDefinition
    {
        public Dev_ModifierDefinition(Dev_ModifierKey key, string displayName, Dev_ModifierCategory category,
            float minimum, float maximum, float defaultValue, Dev_ModifierComposition composition)
        {
            Key = key;
            DisplayName = displayName;
            Category = category;
            Minimum = minimum;
            Maximum = maximum;
            DefaultValue = defaultValue;
            Composition = composition;
        }

        public Dev_ModifierKey Key { get; }
        public string DisplayName { get; }
        public Dev_ModifierCategory Category { get; }
        public float Minimum { get; }
        public float Maximum { get; }
        public float DefaultValue { get; }
        public Dev_ModifierComposition Composition { get; }

        internal double Compose(double current, float amount) =>
            Composition == Dev_ModifierComposition.Additive ? current + amount : current * amount;
    }

    public sealed class Dev_ResourceDefinition
    {
        public Dev_ResourceDefinition(Dev_ResourceKey key, int minimum, int maximum)
        {
            Key = key;
            Minimum = minimum;
            Maximum = maximum;
        }

        public Dev_ResourceKey Key { get; }
        public int Minimum { get; }
        public int Maximum { get; }
    }

    public sealed class Dev_ModifierScenarioValues
    {
        public Dev_ModifierScenarioValues(IReadOnlyList<Dev_ModifierDefinition> definitions,
            IReadOnlyDictionary<Dev_ModifierKey, float> baselineValues)
        {
            Definitions = definitions;
            BaselineValues = baselineValues;
        }

        public IReadOnlyList<Dev_ModifierDefinition> Definitions { get; }
        public IReadOnlyDictionary<Dev_ModifierKey, float> BaselineValues { get; }
    }

    public sealed class Dev_ResourceScenarioValues
    {
        public Dev_ResourceScenarioValues(IReadOnlyList<Dev_ResourceDefinition> definitions,
            IReadOnlyDictionary<Dev_ResourceKey, int> startingAmounts)
        {
            Definitions = definitions;
            StartingAmounts = startingAmounts;
        }

        public IReadOnlyList<Dev_ResourceDefinition> Definitions { get; }
        public IReadOnlyDictionary<Dev_ResourceKey, int> StartingAmounts { get; }
    }
}
