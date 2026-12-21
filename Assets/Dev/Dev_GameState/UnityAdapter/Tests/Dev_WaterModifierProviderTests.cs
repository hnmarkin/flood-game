using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FloodGame.Dev.GameState.Tests
{
    public sealed class Dev_WaterModifierProviderTests
    {
        private GameObject _gameObject;

        [TearDown]
        public void DestroyProvider()
        {
            if (_gameObject != null)
                UnityEngine.Object.DestroyImmediate(_gameObject);
        }

        [Test]
        public void ProviderReadsScenarioActionAndUndoThroughTheGameStateLifecycle()
        {
            _gameObject = new GameObject("Water modifier provider");
            var provider = _gameObject.AddComponent<Dev_WaterModifierProvider>();
            var lookup = (IWaterModifierProvider)provider;
            Assert.That(lookup.TryGetResolvedWaterModifiers(out _, out string missing), Is.False);
            Assert.That(missing, Does.Contain("bound"));

            var modifiers = new Dev_ModifierController();
            provider.Bind(modifiers);
            Assert.That(lookup.TryGetResolvedWaterModifiers(out _, out string uninitialized), Is.False);
            Assert.That(uninitialized, Does.Contain("initialized"));

            Dev_ModifierScenarioValues inputs = CreateScenarioValues(1.25f);
            var resources = new Dev_ResourceController();
            var water = new ReadingWaterAdapter(lookup);
            var gameState = new Dev_GameStateController(new Dev_ScenarioInitializerSet(
                modifiers: new Dev_ModifierInitializer(modifiers, _ => inputs),
                resources: new Dev_ResourceInitializer(resources, _ => CreateResourceValues()),
                water: water));
            Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);
            ScenarioInitializationResult result = gameState.TryBeginScenarioInitialization(
                new Dev_ScenarioConfiguration("flood-test",
                    new Dev_PreparationSchedule(new System.DateTime(2030, 1, 1), new System.DateTime(2030, 1, 2), 1), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));
            Assert.That(result.Succeeded, Is.True, result.Message);
            WaterModifierSnapshot snapshot = water.InitialSnapshot;
            Assert.That(snapshot.DrainageEfficiency, Is.EqualTo(1.25f));
            Assert.That(snapshot.RainfallRate, Is.EqualTo(1.5f));
            Assert.That(snapshot.AntecedentWetness, Is.EqualTo(0.5f));
            Assert.That(snapshot.ExternalWaterLoad, Is.EqualTo(4f));
            Assert.That(snapshot.WindStress, Is.EqualTo(3f));
            Assert.That(snapshot.EventPacing, Is.EqualTo(2f));
            Assert.That(snapshot.WindDirection, Is.EqualTo(WaterModifierSnapshot.Defaults().WindDirection));

            var actions = new Dev_PreparationTransactionController(gameState, modifiers, resources);
            Dev_LedgerResult applied = actions.TryApplyPreparationAction("drain-1", "drain-project",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.DrainageEfficiency, 2f) },
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -10) });
            Assert.That(applied.Succeeded, Is.True, applied.Message);
            Assert.That(lookup.TryGetResolvedWaterModifiers(out WaterModifierSnapshot improved, out string error),
                Is.True, error);
            Assert.That(improved.DrainageEfficiency, Is.EqualTo(2.5f));

            Dev_LedgerResult undone = actions.TryUndoPreparationAction("drain-1");
            Assert.That(undone.Succeeded, Is.True, undone.Message);
            Assert.That(lookup.TryGetResolvedWaterModifiers(out WaterModifierSnapshot restored, out error),
                Is.True, error);
            Assert.That(restored.DrainageEfficiency, Is.EqualTo(1.25f));

            Assert.That(gameState.TryEndScenario().Succeeded, Is.True);
            Assert.That(lookup.TryGetResolvedWaterModifiers(out _, out string ended), Is.False);
            Assert.That(ended, Does.Contain("initialized"));
        }

        private static Dev_ResourceScenarioValues CreateResourceValues()
        {
            var definitions = new List<Dev_ResourceDefinition>();
            var startingAmounts = new Dictionary<Dev_ResourceKey, int>();
            foreach (Dev_ResourceKey key in Enum.GetValues(typeof(Dev_ResourceKey)))
            {
                definitions.Add(new Dev_ResourceDefinition(key, 0, 100));
                startingAmounts.Add(key, 20);
            }

            return new Dev_ResourceScenarioValues(definitions, startingAmounts);
        }

        private static Dev_ModifierScenarioValues CreateScenarioValues(float drainage)
        {
            var definitions = new List<Dev_ModifierDefinition>();
            foreach (Dev_ModifierKey key in Enum.GetValues(typeof(Dev_ModifierKey)))
            {
                Dev_ModifierCategory category = key == Dev_ModifierKey.DefensePlacementSpeed ||
                    key == Dev_ModifierKey.EvacuationSpeed || key == Dev_ModifierKey.WarningWindow
                    ? Dev_ModifierCategory.Crisis
                    : Dev_ModifierCategory.Scenario;
                definitions.Add(new Dev_ModifierDefinition(key, key.ToString(), category, 0.01f, 10f, 1f,
                    Dev_ModifierComposition.Multiplicative));
            }

            return new Dev_ModifierScenarioValues(definitions, new Dictionary<Dev_ModifierKey, float>
            {
                [Dev_ModifierKey.DrainageEfficiency] = drainage,
                [Dev_ModifierKey.RainfallRate] = 1.5f,
                [Dev_ModifierKey.AntecedentWetness] = 0.5f,
                [Dev_ModifierKey.ExternalWaterLoad] = 4f,
                [Dev_ModifierKey.WindStress] = 3f,
                [Dev_ModifierKey.EventPacing] = 2f
            });
        }

        private sealed class ReadingWaterAdapter : IDevGameStateWaterAdapter
        {
            private readonly IWaterModifierProvider _provider;

            public ReadingWaterAdapter(IWaterModifierProvider provider)
            {
                _provider = provider;
            }

            public string Name => "Water";
            public WaterModifierSnapshot InitialSnapshot { get; private set; }

            public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
            {
                if (!_provider.TryGetResolvedWaterModifiers(out WaterModifierSnapshot snapshot, out string error))
                    return GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed, error);

                InitialSnapshot = snapshot;
                return GameStateResult.Success();
            }

            public GameStateResult Teardown() => GameStateResult.Success();
            public GameStateResult NotifyNewRun() => GameStateResult.Success();
            public GameStateResult NotifyGameFlowChanged(GameFlow flow) => GameStateResult.Success();
            public GameStateResult NotifyGamePhaseChanged(GamePhase phase) => GameStateResult.Success();
            public GameStateResult NotifyCompletedPreparationTurn(int turns) => GameStateResult.Success();
            public GameStateResult NotifyCrisisTimeStarted() => GameStateResult.Success();
            public GameStateResult NotifyCrisisTimeAdvanced(float duration) => GameStateResult.Success();
            public GameStateResult NotifyCrisisTimeStopped() => GameStateResult.Success();
        }
    }
}
