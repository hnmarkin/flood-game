using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloodGame.Dev.GameState
{
    [CreateAssetMenu(menuName = "Flood Game/Dev/Game State Ledger Configuration")]
    public sealed class Dev_LedgerScenarioConfig : ScriptableObject
    {
        [SerializeField] private ModifierEntry[] modifiers = Array.Empty<ModifierEntry>();
        [SerializeField] private ResourceEntry[] resources = Array.Empty<ResourceEntry>();

        public Dev_ModifierScenarioValues CreateModifierValues()
        {
            var definitions = new List<Dev_ModifierDefinition>(modifiers.Length);
            var baseline = new Dictionary<Dev_ModifierKey, float>(modifiers.Length);
            foreach (ModifierEntry item in modifiers)
            {
                definitions.Add(new Dev_ModifierDefinition(item.Key, item.DisplayName, item.Category,
                    item.Minimum, item.Maximum, item.DefaultValue, item.Composition));
                baseline[item.Key] = item.Baseline;
            }

            return new Dev_ModifierScenarioValues(definitions, baseline);
        }

        public Dev_ResourceScenarioValues CreateResourceValues()
        {
            var definitions = new List<Dev_ResourceDefinition>(resources.Length);
            var startingAmounts = new Dictionary<Dev_ResourceKey, int>(resources.Length);
            foreach (ResourceEntry item in resources)
            {
                definitions.Add(new Dev_ResourceDefinition(item.Key, item.Minimum, item.Maximum));
                startingAmounts[item.Key] = item.StartingAmount;
            }

            return new Dev_ResourceScenarioValues(definitions, startingAmounts);
        }

        [Serializable]
        private struct ModifierEntry
        {
            public Dev_ModifierKey Key;
            public string DisplayName;
            public Dev_ModifierCategory Category;
            public Dev_ModifierComposition Composition;
            public float Minimum;
            public float Maximum;
            public float DefaultValue;
            public float Baseline;
        }

        [Serializable]
        private struct ResourceEntry
        {
            public Dev_ResourceKey Key;
            public int Minimum;
            public int Maximum;
            public int StartingAmount;
        }
    }
}
