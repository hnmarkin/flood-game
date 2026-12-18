using NUnit.Framework;

namespace FloodGame.Dev.GameState.Tests
{
    [TestFixture]
    public sealed class Dev_PreparationDecisionWindowTests
    {
        [Test]
        public void HandoffSuspendsTheWindowUntilThatTurnCompletes()
        {
            Dev_GameStateController gameState = StartScenario();
            int window = gameState.GetOpenPreparationDecisionWindow().Value;

            Assert.That(gameState.TryCompletePreparationDecisionWindow(window, false).Succeeded, Is.False);
            Assert.That(gameState.TrySuspendPreparationDecisionWindow(window).Succeeded, Is.True);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(gameState.TryBeginCrisis().Succeeded, Is.False);
            Assert.That(gameState.TrySuspendPreparationDecisionWindow(window).Succeeded, Is.False);
            Assert.That(gameState.TryCompletePreparationDecisionWindow(window + 1, false).Succeeded, Is.False);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.Null);

            Assert.That(gameState.TryCompletePreparationDecisionWindow(window, false).Succeeded, Is.True);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.EqualTo(window + 1));
            Assert.That(gameState.TryCompletePreparationDecisionWindow(window, false).Succeeded, Is.False);
        }

        [Test]
        public void PauseFinalTurnAndCrisisHideTheWindow()
        {
            Dev_GameStateController gameState = StartScenario();
            int window = gameState.GetOpenPreparationDecisionWindow().Value;

            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.EqualTo(window));

            Assert.That(gameState.TrySuspendPreparationDecisionWindow(window).Succeeded, Is.True);
            Assert.That(gameState.TryCompletePreparationDecisionWindow(window, true).Succeeded, Is.True);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.Null);
            Assert.That(gameState.TryBeginCrisis().Succeeded, Is.True);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.Null);

            Assert.That(gameState.TryEndScenario().Succeeded, Is.True);
            StartScenario(gameState);
            Assert.That(gameState.GetOpenPreparationDecisionWindow(), Is.EqualTo(1));
        }

        private static Dev_GameStateController StartScenario(Dev_GameStateController gameState = null)
        {
            gameState ??= new Dev_GameStateController();
            Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);
            Assert.That(gameState.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("test")).Succeeded,
                Is.True);
            return gameState;
        }
    }
}
