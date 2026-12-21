using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    [TestFixture]
    public sealed class Dev_PreparationTransactionTests
    {
        [Test]
        public void ApplyAndUndoPublishWithBothLedgersCommittedAndRetainHistory()
        {
            Fixture fixture = new Fixture();
            var values = new List<(float modifier, int resource)>();
            fixture.Modifiers.OnModifierValueChanged += _ => RecordValues();
            fixture.Resources.OnResourceAmountChanged += _ => RecordValues();
            var modifierEntries = new[] { new Dev_ModifierContribution(Dev_ModifierKey.DrainageEfficiency, 2) };
            var resourceEntries = new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -3) };

            Assert.That(fixture.Transactions.CanApplyPreparationAction("drain", "drainage", modifierEntries,
                resourceEntries).Succeeded, Is.True);
            Assert.That(values, Is.Empty);
            Assert.That(fixture.Transactions.TryApplyPreparationAction("drain", "drainage", modifierEntries,
                resourceEntries).Succeeded, Is.True);
            Assert.That(fixture.Transactions.TryUndoPreparationAction("drain").Succeeded, Is.True);

            Assert.That(values, Is.EqualTo(new[] { (2f, 7), (2f, 7), (1f, 10), (1f, 10) }));
            AssertActionHistory(fixture.Modifiers.GetHistory());
            AssertActionHistory(fixture.Resources.GetHistory());
            Assert.That(fixture.Transactions.TryApplyPreparationAction("drain", "drainage", modifierEntries,
                resourceEntries).Code, Is.EqualTo(Dev_LedgerError.DuplicateAction));

            void RecordValues()
            {
                values.Add((fixture.Modifiers.GetModifierValue(Dev_ModifierKey.DrainageEfficiency),
                    fixture.Resources.GetResourceAmount(Dev_ResourceKey.Money)));
                Assert.That(fixture.Transactions.TryUndoPreparationAction("drain").Code,
                    Is.EqualTo(Dev_LedgerError.ReentrantWrite));
            }
        }

        [Test]
        public void InvalidApplyOrUndoLeavesBothLedgersUntouched()
        {
            Fixture fixture = new Fixture();
            var entries = new[] { new Dev_ModifierContribution(Dev_ModifierKey.DrainageEfficiency, 2) };
            var tooExpensive = new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -11) };
            var grant = new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, 5) };
            int changes = 0;
            fixture.Modifiers.OnModifierValueChanged += _ => changes++;
            fixture.Resources.OnResourceAmountChanged += _ => changes++;
            int modifierHistory = fixture.Modifiers.GetHistory().Count;
            int resourceHistory = fixture.Resources.GetHistory().Count;

            Assert.That(fixture.Transactions.TryApplyPreparationAction("expensive", "card", entries,
                tooExpensive).Succeeded, Is.False);
            Assert.That(fixture.Modifiers.GetHistory().Count, Is.EqualTo(modifierHistory));
            Assert.That(fixture.Resources.GetHistory().Count, Is.EqualTo(resourceHistory));
            Assert.That(changes, Is.Zero);

            Assert.That(fixture.Transactions.TryApplyPreparationAction("grant", "card", entries, grant).Succeeded,
                Is.True);
            Assert.That(fixture.Resources.TrySetResourceDeltas("upkeep",
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -14) }).Succeeded, Is.True);
            int beforeUndo = changes;
            Assert.That(fixture.Transactions.TryUndoPreparationAction("grant").Succeeded, Is.False);
            Assert.That(changes, Is.EqualTo(beforeUndo));
            Assert.That(fixture.Modifiers.GetModifierValue(Dev_ModifierKey.DrainageEfficiency), Is.EqualTo(2));
            Assert.That(fixture.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(1));
            Assert.That(fixture.Transactions.TryUndoPreparationAction("missing").Code,
                Is.EqualTo(Dev_LedgerError.UnknownAction));
        }

        [Test]
        public void UndoRejectsAnOutOfBoundsResolvedModifierBeforeRefundingResources()
        {
            Fixture fixture = new Fixture();
            Assert.That(fixture.Transactions.TryApplyPreparationAction("reduce", "card",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.DrainageEfficiency, 0.5f) },
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -3) }).Succeeded, Is.True);
            Assert.That(fixture.Modifiers.TrySetModifierContributions("scenario-effect",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.DrainageEfficiency, 200) }).Succeeded, Is.True);

            Assert.That(fixture.Transactions.TryUndoPreparationAction("reduce").Code,
                Is.EqualTo(Dev_LedgerError.OutOfBounds));
            Assert.That(fixture.Modifiers.GetModifierValue(Dev_ModifierKey.DrainageEfficiency), Is.EqualTo(100));
            Assert.That(fixture.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(7));
        }

        [Test]
        public void UndoUsesOneStackAcrossTheLedgersAndExpiresAtTheTurnBoundary()
        {
            Fixture fixture = new Fixture();
            var noModifiers = Array.Empty<Dev_ModifierContribution>();
            var noResources = Array.Empty<Dev_ResourceDelta>();
            Assert.That(fixture.Transactions.TryApplyPreparationAction("first", "card", noModifiers,
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, 1) }).Succeeded, Is.True);
            Assert.That(fixture.Transactions.TryApplyPreparationAction("second", "card",
                new[] { new Dev_ModifierContribution(Dev_ModifierKey.DrainageEfficiency, 2) },
                noResources).Succeeded, Is.True);

            Assert.That(fixture.Transactions.TryUndoPreparationAction("first").Code,
                Is.EqualTo(Dev_LedgerError.NotTopmost));
            Assert.That(fixture.Transactions.TryUndoPreparationAction("second").Succeeded, Is.True);
            Assert.That(fixture.Transactions.CanUndoPreparationAction("first").Succeeded, Is.True);

            int window = fixture.GameState.GetOpenPreparationDecisionWindow().Value;
            fixture.GameState.OnPreparationTurnAdvanced += _ =>
                Assert.That(fixture.Transactions.TryUndoPreparationAction("first").Succeeded, Is.False);
            Assert.That(fixture.GameState.TryAdvancePreparationTurn(window).Succeeded, Is.True);
            Assert.That(fixture.Transactions.TryUndoPreparationAction("first").Code,
                Is.EqualTo(Dev_LedgerError.OutOfWindow));

            Assert.That(fixture.GameState.TryAdvancePreparationTurn(window + 1).Succeeded, Is.True);
            Assert.That(fixture.Transactions.TryApplyPreparationAction("crisis", "card", noModifiers,
                new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, 1) }).Succeeded, Is.False);
            Assert.That(fixture.GameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            Assert.That(fixture.GameState.TryAdvanceCrisisTime(24f).Succeeded, Is.True);
            Assert.That(fixture.Transactions.TryUndoPreparationAction("first").Succeeded, Is.False);
            Assert.That(fixture.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(11));
        }

        [Test]
        public void ApplyRejectsLedgersFromAnotherActiveScenario()
        {
            var active = new Fixture();
            var other = new Fixture();
            var mismatched = new Dev_PreparationTransactionController(active.GameState, other.Modifiers, other.Resources);

            Dev_LedgerResult result = mismatched.TryApplyPreparationAction("misrouted", "card",
                Array.Empty<Dev_ModifierContribution>(), new[] { new Dev_ResourceDelta(Dev_ResourceKey.Money, -1) });

            Assert.That(result.Code, Is.EqualTo(Dev_LedgerError.InvalidState));
            Assert.That(active.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(10));
            Assert.That(other.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(10));
            Assert.That(other.Resources.GetHistory(), Is.Empty);
        }

        private static void AssertActionHistory<T>(IReadOnlyList<Dev_LedgerTransaction<T>> history)
        {
            List<Dev_LedgerTransaction<T>> actionRecords = new List<Dev_LedgerTransaction<T>>();
            foreach (Dev_LedgerTransaction<T> record in history)
            {
                if (record.ActionId == "drain")
                    actionRecords.Add(record);
            }
            Assert.That(actionRecords, Has.Count.EqualTo(1));
            Assert.That(actionRecords[0].SourceId, Is.EqualTo("drainage"));
            Assert.That(actionRecords[0].IsApplied, Is.False);
        }

        private sealed class Fixture
        {
            public Fixture()
            {
                var modifierDefinitions = new List<Dev_ModifierDefinition>();
                foreach (Dev_ModifierKey key in Enum.GetValues(typeof(Dev_ModifierKey)))
                {
                    modifierDefinitions.Add(new Dev_ModifierDefinition(key, key.ToString(),
                        Dev_ModifierCategory.Scenario, 0, 100, 1, Dev_ModifierComposition.Multiplicative));
                }

                var resourceDefinitions = new List<Dev_ResourceDefinition>();
                var startingAmounts = new Dictionary<Dev_ResourceKey, int>();
                foreach (Dev_ResourceKey key in Enum.GetValues(typeof(Dev_ResourceKey)))
                {
                    resourceDefinitions.Add(new Dev_ResourceDefinition(key, 0, 100));
                    startingAmounts.Add(key, 10);
                }

                GameState = new Dev_GameStateController(new Dev_ScenarioInitializerSet(
                    new Dev_ModifierInitializer(Modifiers, _ => new Dev_ModifierScenarioValues(
                        modifierDefinitions, new Dictionary<Dev_ModifierKey, float>())),
                    new Dev_ResourceInitializer(Resources, _ => new Dev_ResourceScenarioValues(
                        resourceDefinitions, startingAmounts))));
                Assert.That(GameState.TryEnterCampaignSelect().Succeeded, Is.True);
                ScenarioInitializationResult result =
                    GameState.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("training",
                        new Dev_PreparationSchedule(new System.DateTime(2030, 1, 1), new System.DateTime(2030, 1, 3), 2), new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));
                Assert.That(result.Succeeded, Is.True, result.Message);
                Transactions = new Dev_PreparationTransactionController(GameState, Modifiers, Resources);
            }

            public Dev_ModifierController Modifiers { get; } = new Dev_ModifierController();
            public Dev_ResourceController Resources { get; } = new Dev_ResourceController();
            public Dev_GameStateController GameState { get; }
            public Dev_PreparationTransactionController Transactions { get; }
        }
    }
}
