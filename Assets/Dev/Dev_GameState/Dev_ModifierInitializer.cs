using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_ModifierInitializer : IDevScenarioInitializer
    {
        private readonly Dev_ModifierController _controller;
        private readonly Func<IScenarioConfiguration, Dev_ModifierScenarioValues> _getValues;
        private Dev_ScenarioInitializationContext _context;

        public Dev_ModifierInitializer(Dev_ModifierController controller,
            Func<IScenarioConfiguration, Dev_ModifierScenarioValues> getValues)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _getValues = getValues ?? throw new ArgumentNullException(nameof(getValues));
        }

        public string Name => "Modifiers";
        public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
        {
            if (context == null || !context.IsInitializing || context.Modifiers != null || _controller.IsInitialized)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Modifier baselines can only be installed when initializing a new scenario.");

            GameStateResult result = InitializeValues(_getValues(context.Scenario));
            if (result.Succeeded)
            {
                _context = context;
                context.Modifiers = _controller;
            }
            return result;
        }

        private GameStateResult InitializeValues(Dev_ModifierScenarioValues values)
        {
            if (_controller.IsInitialized || _controller.IsPublishing)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "The modifier ledger already has an active scenario.");
            if (values?.Definitions == null || values.BaselineValues == null)
                return Invalid("Modifier definitions and baseline values are required.");

            var definitions = new Dictionary<Dev_ModifierKey, Dev_ModifierDefinition>();
            foreach (var definition in values.Definitions)
            {
                if (definition == null)
                    return Invalid("A modifier definition is missing.");
                if (!Enum.IsDefined(typeof(Dev_ModifierKey), definition.Key) ||
                    !Enum.IsDefined(typeof(Dev_ModifierCategory), definition.Category) ||
                    !Enum.IsDefined(typeof(Dev_ModifierComposition), definition.Composition) ||
                    string.IsNullOrWhiteSpace(definition.DisplayName) || definitions.ContainsKey(definition.Key) ||
                    !Dev_ModifierResolver.IsFinite(definition.Minimum) || !Dev_ModifierResolver.IsFinite(definition.Maximum) ||
                    definition.Minimum > definition.Maximum)
                    return Invalid($"Invalid or duplicate definition for modifier '{definition.Key}'.");
                if (!IsValidBaseline(definition, definition.DefaultValue))
                    return Invalid($"Default {definition.DefaultValue} for modifier '{definition.Key}' is outside its valid range.");
                definitions.Add(definition.Key, definition);
            }

            foreach (var key in values.BaselineValues.Keys)
            {
                if (!definitions.ContainsKey(key))
                    return Invalid($"Baseline includes unknown modifier '{key}'.");
            }

            var baseline = new Dictionary<Dev_ModifierKey, float>();
            foreach (Dev_ModifierKey key in Enum.GetValues(typeof(Dev_ModifierKey)))
            {
                if (!definitions.TryGetValue(key, out var definition))
                    return Invalid($"Missing definition for modifier '{key}'.");
                float amount = values.BaselineValues.TryGetValue(key, out var authored) ? authored : definition.DefaultValue;
                if (!IsValidBaseline(definition, amount))
                    return Invalid($"Baseline {amount} for modifier '{key}' is outside its valid range.");
                baseline.Add(key, amount);
            }

            _controller.Initialize(definitions, baseline);
            return GameStateResult.Success(true);
        }

        public GameStateResult Teardown()
        {
            if (_context == null)
                return GameStateResult.Success();
            if (!_context.IsTearingDown || _controller.IsPublishing)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Only Game State can tear down the active modifier ledger, outside ledger notifications.");

            _controller.Clear();
            _context.Modifiers = null;
            _context = null;
            return GameStateResult.Success(true);
        }

        private static bool IsValidBaseline(Dev_ModifierDefinition definition, float value) =>
            Dev_ModifierResolver.IsFinite(value) && value >= definition.Minimum && value <= definition.Maximum &&
            Dev_ModifierResolver.IsCompatibleWithWater(definition.Key, value);

        private static GameStateResult Invalid(string reason) =>
            GameStateResult.Failure(GameStateFailureCode.InvalidScenario, reason);
    }
}
