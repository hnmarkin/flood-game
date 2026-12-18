using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_ResourceInitializer : IDevScenarioInitializer
    {
        private readonly Dev_ResourceController _controller;
        private readonly Func<IScenarioConfiguration, Dev_ResourceScenarioValues> _getValues;
        private Dev_ScenarioInitializationContext _context;

        public Dev_ResourceInitializer(Dev_ResourceController controller,
            Func<IScenarioConfiguration, Dev_ResourceScenarioValues> getValues)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _getValues = getValues ?? throw new ArgumentNullException(nameof(getValues));
        }

        public string Name => "Resources";
        public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
        {
            if (context == null || !context.IsInitializing || context.Resources != null || _controller.IsInitialized)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Starting resources can only be installed when initializing a new scenario.");

            GameStateResult result = InitializeValues(_getValues(context.Scenario));
            if (result.Succeeded)
            {
                _context = context;
                context.Resources = _controller;
            }
            return result;
        }

        private GameStateResult InitializeValues(Dev_ResourceScenarioValues values)
        {
            if (_controller.IsInitialized || _controller.IsPublishing)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "The resource ledger already has an active scenario.");
            if (values?.Definitions == null || values.StartingAmounts == null)
                return Invalid("Resource definitions and starting amounts are required.");

            var definitions = new Dictionary<Dev_ResourceKey, Dev_ResourceDefinition>();
            foreach (var definition in values.Definitions)
            {
                if (definition == null)
                    return Invalid("A resource definition is missing.");
                if (!Enum.IsDefined(typeof(Dev_ResourceKey), definition.Key) || definitions.ContainsKey(definition.Key) ||
                    definition.Minimum > definition.Maximum)
                    return Invalid($"Invalid or duplicate definition for resource '{definition.Key}'.");
                definitions.Add(definition.Key, definition);
            }

            foreach (var key in values.StartingAmounts.Keys)
            {
                if (!definitions.ContainsKey(key))
                    return Invalid($"Starting amounts include unknown resource '{key}'.");
            }

            var startingAmounts = new Dictionary<Dev_ResourceKey, int>();
            foreach (Dev_ResourceKey key in Enum.GetValues(typeof(Dev_ResourceKey)))
            {
                if (!definitions.TryGetValue(key, out var definition))
                    return Invalid($"Missing definition for resource '{key}'.");
                if (!values.StartingAmounts.TryGetValue(key, out int amount))
                    return Invalid($"Missing starting amount for resource '{key}'.");
                if (amount < definition.Minimum || amount > definition.Maximum)
                    return Invalid($"Starting resource '{key}' amount {amount} is outside [{definition.Minimum}, {definition.Maximum}].");
                startingAmounts.Add(key, amount);
            }

            _controller.Initialize(definitions, startingAmounts);
            return GameStateResult.Success(true);
        }

        public GameStateResult Teardown()
        {
            if (_context == null)
                return GameStateResult.Success();
            if (!_context.IsTearingDown || _controller.IsPublishing)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Only Game State can tear down the active resource ledger, outside ledger notifications.");

            _controller.Clear();
            _context.Resources = null;
            _context = null;
            return GameStateResult.Success(true);
        }

        private static GameStateResult Invalid(string reason) =>
            GameStateResult.Failure(GameStateFailureCode.InvalidScenario, reason);
    }
}
