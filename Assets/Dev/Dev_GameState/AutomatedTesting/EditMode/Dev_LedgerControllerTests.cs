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

            Assert.That(modifiers.CanSetModifierContributions("investigation", applied).Succeeded, Is.True);
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.WindStress), Is.EqualTo(1));
            Assert.That(modifiers.GetHistory().Count, Is.EqualTo(1));
            Assert.That(modifiers.TrySetModifierContributions("investigation", applied).Succeeded, Is.True);
            Assert.That(modifiers.TrySetModifierContributions("storm", applied).Succeeded, Is.True);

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

            Assert.That(modifiers.TrySetModifierContributions("ScenarioBaseline", valid).Code,
                Is.EqualTo(Dev_LedgerError.ProtectedBaseline));
            Assert.That(modifiers.TrySetModifierContributions("invalid", invalid).Code,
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
            Assert.That(modifiers.TrySetModifierContributions("storm",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.RainfallRate, 3) }).Succeeded, Is.True);
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(6));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Start(game, "second");
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(4));
            Assert.That(modifiers.GetHistory().Count, Is.EqualTo(1));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);

            var failure = game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("invalid", Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));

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

            Assert.That(resources.TrySetResourceDeltas("overflow", invalid).Code,
                Is.EqualTo(Dev_LedgerError.OutOfBounds));
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.ActionPoints), Is.EqualTo(10));
            Assert.That(resources.GetHistory(), Is.Empty);
            Assert.That(resources.TrySetResourceDeltas("expense", valid).Succeeded, Is.True);
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(5));
        }

        [Test]
        public void ResourceNotification_CannotEndScenarioDuringLedgerDispatch()
        {
            var resources = new Dev_ResourceController();
            var initializer = new Dev_ResourceInitializer(resources, _ => CreateResourceValues());
            var wrapper = new CapturingInitializer(initializer);
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(resources: wrapper));
            Start(game, "first");
            GameStateResult ending = null;
            resources.OnResourceAmountChanged += _ => ending = game.TryEndScenario();

            Assert.That(resources.TrySetResourceDeltas("expense",
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -5) }).Succeeded, Is.True);

            Assert.That(ending, Is.Not.Null);
            Assert.That(ending.Succeeded, Is.False);
            Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(5));
            Assert.That(game.TryEndScenario().Succeeded, Is.True);
        }

        [Test]
        public void Initializers_RejectDirectTeardownAndAnExpiredInitializationContext()
        {
            var modifiers = new Dev_ModifierController();
            var resources = new Dev_ResourceController();
            var modifierInitializer = CreateModifierInitializer(modifiers);
            var resourceInitializer = new Dev_ResourceInitializer(resources, _ => CreateResourceValues());
            var capture = new CapturingInitializer(modifierInitializer);
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(
                modifiers: capture, resources: resourceInitializer));
            Start(game, "first");

            Assert.That(modifierInitializer.Teardown().Succeeded, Is.False);
            Assert.That(resourceInitializer.Teardown().Succeeded, Is.False);
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(2));
            Assert.That(resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(10));

            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Assert.That(modifierInitializer.Initialize(capture.Context).Succeeded, Is.False);
            Assert.That(resourceInitializer.Initialize(capture.Context).Succeeded, Is.False);
            Assert.That(modifiers.IsInitialized, Is.False);
            Assert.That(resources.IsInitialized, Is.False);

            Start(game, "second");
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.RainfallRate), Is.EqualTo(4));
        }

        [Test]
        public void TeardownRetry_CanStillReleaseLedgersAfterAnAdapterThrows()
        {
            var modifiers = new Dev_ModifierController();
            var resources = new Dev_ResourceController();
            var game = new Dev_GameStateController(new Dev_ScenarioInitializerSet(
                modifiers: CreateModifierInitializer(modifiers),
                resources: new Dev_ResourceInitializer(resources, _ => CreateResourceValues()),
                riskOverlay: new ThrowOnceOnTeardown()));
            Start(game, "first");

            Assert.Throws<InvalidOperationException>(() => game.TryEndScenario());
            Assert.That(game.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
            Assert.That(modifiers.IsInitialized, Is.True);
            Assert.That(resources.IsInitialized, Is.True);

            Assert.That(game.TryEndScenario().Succeeded, Is.True);
            Assert.That(modifiers.IsInitialized, Is.False);
            Assert.That(resources.IsInitialized, Is.False);
        }

        [Test]
        public void Multiplication_UsesTheAuthoredResolvedRangeForSignedValues()
        {
            var modifiers = new Dev_ModifierController();
            Start(CreateGame(modifiers), "first");

            Dev_LedgerResult result = modifiers.TrySetModifierContributions("signed-factor",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.BaseInfrastructureResilience, -2) });

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(modifiers.GetModifierValue(Dev_ModifierKey.BaseInfrastructureResilience), Is.EqualTo(-2));
        }

        private static void Start(Dev_GameStateController game, string scenarioId)
        {
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            var result = game.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration(scenarioId, Dev_PreparationDecisionWindowTests.OneTurnSchedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        private static Dev_GameStateController CreateGame(Dev_ModifierController modifiers) =>
            new Dev_GameStateController(new Dev_ScenarioInitializerSet(modifiers: CreateModifierInitializer(modifiers)));

        private static Dev_ModifierInitializer CreateModifierInitializer(Dev_ModifierController modifiers) =>
            new Dev_ModifierInitializer(modifiers, scenario =>
            {
                var definitions = new List<Dev_ModifierDefinition>();
                foreach (Dev_ModifierKey key in Enum.GetValues(typeof(Dev_ModifierKey)))
                {
                    var composition = key == Dev_ModifierKey.WindStress
                        ? Dev_ModifierComposition.Additive : Dev_ModifierComposition.Multiplicative;
                    float minimum = key == Dev_ModifierKey.BaseInfrastructureResilience ? -100 : 0;
                    definitions.Add(new Dev_ModifierDefinition(key, key.ToString(), Dev_ModifierCategory.Scenario,
                        minimum, 100, 1, composition));
                }
                var baseline = new Dictionary<Dev_ModifierKey, float>
                {
                    [Dev_ModifierKey.RainfallRate] = scenario.ScenarioId == "second" ? 4 : 2
                };
                if (scenario.ScenarioId == "invalid")
                    baseline[Dev_ModifierKey.EventPacing] = 0;
                return new Dev_ModifierScenarioValues(definitions, baseline);
            });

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

        private sealed class CapturingInitializer : IDevScenarioInitializer
        {
            private readonly IDevScenarioInitializer _inner;

            public CapturingInitializer(IDevScenarioInitializer inner) => _inner = inner;

            public string Name => _inner.Name;
            public Dev_ScenarioInitializationContext Context { get; private set; }

            public GameStateResult Initialize(Dev_ScenarioInitializationContext context)
            {
                Context = context;
                return _inner.Initialize(context);
            }

            public GameStateResult Teardown() => _inner.Teardown();
        }

        private sealed class ThrowOnceOnTeardown : IDevScenarioInitializer
        {
            private bool _hasThrown;

            public string Name => "Risk Overlay";

            public GameStateResult Initialize(Dev_ScenarioInitializationContext context) => GameStateResult.Success();

            public GameStateResult Teardown()
            {
                if (!_hasThrown)
                {
                    _hasThrown = true;
                    throw new InvalidOperationException("Transient teardown failure.");
                }

                return GameStateResult.Success();
            }
        }
    }
}
