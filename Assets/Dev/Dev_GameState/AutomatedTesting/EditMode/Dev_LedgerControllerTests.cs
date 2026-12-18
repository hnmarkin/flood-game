using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    [TestFixture]
    public sealed class Dev_LedgerControllerTests
    {
        [Test]
        public void Modifiers_UseAuthoredCompositionAndRetainSourceAttribution()
        {
            var modifiers = new Dev_ModifierController();
            var game = CreateGame(modifiers);
            Start(game, "first");
            var applied = new[]
            {
                new Dev_ModifierContribution(Dev_ModifierKey.WindStress, 3),
                new Dev_ModifierContribution(Dev_ModifierKey.RainfallRate, 3)
            };

            Assert.That(modifiers.CanApplyModifierTransaction("investigation", applied).Succeeded, Is.True);
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.WindStress), Is.EqualTo(1));
            Assert.That(modifiers.GetHistory().Count, Is.EqualTo(1));
            Assert.That(modifiers.TryApplyModifierTransaction("investigation", applied).Succeeded, Is.True);
            Assert.That(modifiers.TryApplyModifierTransaction("storm", applied).Succeeded, Is.True);

            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.WindStress), Is.EqualTo(7));
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(18));
            var history = modifiers.GetHistory();
            Assert.That(history[0].Source, Is.EqualTo(Dev_LedgerSource.ScenarioBaseline));
            Assert.That(history[1].SourceId, Is.EqualTo("investigation"));
            Assert.That(history[2].SourceId, Is.EqualTo("storm"));
        }

        [Test]
        public void Modifiers_RejectProtectedSourceAndInvalidBatchWithoutValueEvents()
        {
            var modifiers = new Dev_ModifierController();
            var game = CreateGame(modifiers);
            Start(game, "first");
            int notifications = 0;
            modifiers.OnModifierValueChanged += _ => notifications++;
            var valid = new[] { new Dev_ModifierContribution(Dev_ModifierKey.WindStress, 3) };
            var invalid = new[]
            {
                valid[0],
                new Dev_ModifierContribution(Dev_ModifierKey.EventPacing, 0)
            };

            Assert.That(modifiers.TryApplyModifierTransaction("ScenarioBaseline", valid).Code,
                Is.EqualTo(Dev_LedgerError.ProtectedBaseline));
            Assert.That(modifiers.TryApplyModifierTransaction("invalid", invalid).Code,
                Is.EqualTo(Dev_LedgerError.OutOfBounds));
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.WindStress), Is.EqualTo(1));
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.EventPacing), Is.EqualTo(1));
            Assert.That(modifiers.GetHistory().Count, Is.EqualTo(1));
            Assert.That(notifications, Is.Zero);
        }

        [Test]
        public void Initialization_NewScenarioReplacesBaselineAndReturnsDetailsOnBadAuthoredValues()
        {
            var modifiers = new Dev_ModifierController();
            var game = CreateGame(modifiers);
            Start(game, "first");
            Assert.That(modifiers.TryApplyModifierTransaction("storm",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.RainfallRate, 3) }).Succeeded, Is.True);
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(6));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Start(game, "second");
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(4));
            Assert.That(modifiers.GetHistory().Count, Is.EqualTo(1));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);

            var failure = game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("invalid"));

            Assert.That(failure.Succeeded, Is.False);
            Assert.That(failure.Message, Does.Contain("EventPacing"));
            Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
            Assert.That(modifiers.IsInitialized, Is.False);
            Assert.That(modifiers.GetHistory(), Is.Empty);
        }

        [Test]
        public void Resources_ValidateWidenedTotalsBeforeChangingAnyAmount()
        {
            var resources = new Dev_ResourceController();
            var initializer = new Dev_ResourceInitializer(resources, _ => CreateResourceValues());
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(resources: initializer));
            Start(game, "first");
            var invalid = new[]
            {
                new Dev_ResourceDelta(Dev_ResourceKey.ActionPoints, -1),
                new Dev_ResourceDelta(Dev_ResourceKey.Money, int.MaxValue)
            };
            var valid = new[]
            {
                new Dev_ResourceDelta(Dev_ResourceKey.Money, int.MaxValue),
                new Dev_ResourceDelta(Dev_ResourceKey.Money, -int.MaxValue),
                new Dev_ResourceDelta(Dev_ResourceKey.Money, -5)
            };

            Assert.That(resources.TryApplyResourceDeltas("overflow", invalid).Code,
                Is.EqualTo(Dev_LedgerError.OutOfBounds));
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.ActionPoints), Is.EqualTo(10));
            Assert.That(resources.GetHistory(), Is.Empty);
            Assert.That(resources.TryApplyResourceDeltas("expense", valid).Succeeded, Is.True);
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(5));
        }

        [Test]
        public void ResourceNotification_CannotEndScenarioDuringLedgerDispatch()
        {
            var resources = new Dev_ResourceController();
            var initializer = new Dev_ResourceInitializer(resources, _ => CreateResourceValues());
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(resources: initializer));
            Start(game, "first");
            GameStateResult ending = null;
            resources.OnResourceAmountChanged += _ => ending = game.TryEndScenario();

            Assert.That(resources.TryApplyResourceDeltas("expense",
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -5) }).Succeeded, Is.True);

            Assert.That(ending, Is.Not.Null);
            Assert.That(ending.Succeeded, Is.False);
            Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(5));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
        }

        private static void Start(Dev_GameStateController game, string scenarioId)
        {
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            var result = game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration(scenarioId));
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        private static Dev_GameStateController CreateGame(Dev_ModifierController modifiers)
        {
            var initializer = new Dev_ModifierInitializer(modifiers, scenario =>
            {
                var definitions = new List<Dev_ModifierDefinition>();
                foreach (Dev_ModifierKey key in Enum.GetValues(typeof(Dev_ModifierKey)))
                {
                    var composition = key == Dev_ModifierKey.WindStress
                        ? Dev_ModifierComposition.Additive : Dev_ModifierComposition.Multiplicative;
                    definitions.Add(new Dev_ModifierDefinition(key, key.ToString(), Dev_ModifierCategory.Scenario,
                        0, 100, 1, composition));
                }
                var baseline = new Dictionary<Dev_ModifierKey, float>
                {
                    [Dev_ModifierKey.RainfallRate] = scenario.ScenarioId == "second" ? 4 : 2
                };
                if (scenario.ScenarioId == "invalid")
                    baseline[Dev_ModifierKey.EventPacing] = 0;
                return new Dev_ModifierScenarioValues(definitions, baseline);
            });
            return new Dev_GameStateController(new Dev_ScenarioInitializerSet(modifiers: initializer));
        }

        private static Dev_ResourceScenarioValues CreateResourceValues()
        {
            var definitions = new List<Dev_ResourceDefinition>();
            var starting = new Dictionary<Dev_ResourceKey, int>();
            foreach (Dev_ResourceKey key in Enum.GetValues(typeof(Dev_ResourceKey)))
            {
                definitions.Add(new Dev_ResourceDefinition(key, 0, int.MaxValue));
                starting.Add(key, 10);
            }
            return new Dev_ResourceScenarioValues(definitions, starting);
        }
    }
}
