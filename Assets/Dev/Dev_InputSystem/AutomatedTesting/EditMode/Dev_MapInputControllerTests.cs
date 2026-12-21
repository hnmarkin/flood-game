using System;
using System.Collections.Generic;
using FloodGame.Dev.GameState;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using InputDevices = UnityEngine.InputSystem.InputSystem;

namespace FloodGame.Dev.InputSystem.Tests
{
    public sealed class Dev_MapInputControllerTests : InputTestFixture
    {
        private const string AssetPath = "Assets/Dev/Dev_InputSystem/Dev_MapInputActions.inputactions";
        private static readonly DateTime ScenarioDate = new DateTime(2026, 1, 1);

        [Test]
        public void PrimaryPressIsDeliveredOnlyDuringGameplay()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.Zero);

            StartGameplay(gameState);
            PressAndRelease(mouse.leftButton);

            Assert.That(input.Presses, Is.EqualTo(1));
        }

        [Test]
        public void MapActionsPublishTypedValuesFromKeyboardAndMouse()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var keyboard = InputDevices.AddDevice<Keyboard>();
            var asset = LoadAsset();
            var scheme = asset.FindControlScheme("KeyboardMouse");
            Assert.That(scheme.HasValue, Is.True);
            Assert.That(scheme.Value.SupportsDevice(mouse), Is.True);
            Assert.That(scheme.Value.SupportsDevice(keyboard), Is.True);

            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(asset, gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            var screenPoint = new Vector2(96, 54);
            Set(mouse.position, screenPoint);
            Set(mouse.position, Vector2.zero);
            PressAndRelease(mouse.leftButton);
            PressAndRelease(mouse.rightButton);
            PressAndRelease(keyboard.escapeKey);
            PressAndRelease(keyboard.wKey);
            PressAndRelease(keyboard.upArrowKey);
            PressAndRelease(keyboard.aKey);
            PressAndRelease(keyboard.leftArrowKey);
            PressAndRelease(keyboard.sKey);
            PressAndRelease(keyboard.downArrowKey);
            PressAndRelease(keyboard.dKey);
            PressAndRelease(keyboard.rightArrowKey);
            Set(mouse.scroll, new Vector2(0, 3));
            Set(mouse.scroll, new Vector2(0, -3));
            Set(mouse.scroll, new Vector2(3, 0));

            Assert.That(input.Positions, Is.EqualTo(new[] { screenPoint, Vector2.zero }));
            Assert.That(input.Presses, Is.EqualTo(1));
            Assert.That(input.Releases, Is.EqualTo(1));
            Assert.That(input.SecondaryPresses, Is.EqualTo(2));
            Assert.That(input.Pan, Is.EqualTo(new[]
            {
                Vector2.up, Vector2.zero, Vector2.up, Vector2.zero,
                Vector2.left, Vector2.zero, Vector2.left, Vector2.zero,
                Vector2.down, Vector2.zero, Vector2.down, Vector2.zero,
                Vector2.right, Vector2.zero, Vector2.right, Vector2.zero
            }));
            Assert.That(input.Zoom, Is.EqualTo(new[] { 3f, -3f }));
        }

        [Test]
        public void HoldingWAcrossInputUpdatesPublishesOnlyPressAndReleaseDirections()
        {
            var keyboard = InputDevices.AddDevice<Keyboard>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            Press(keyboard.wKey);
            for (var frame = 0; frame < 5; frame++)
            {
                currentTime += 1.0 / 60.0;
                InputDevices.Update();
            }

            Assert.That(input.Pan, Is.EqualTo(new[] { Vector2.up }));

            Release(keyboard.wKey);

            Assert.That(input.Pan, Is.EqualTo(new[] { Vector2.up, Vector2.zero }));
        }

        [TestCase(Key.W, Key.D)]
        [TestCase(Key.UpArrow, Key.RightArrow)]
        public void DiagonalPanIsNormalizedAndReturnsToTheRemainingDirection(Key up, Key right)
        {
            var keyboard = InputDevices.AddDevice<Keyboard>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            Press(keyboard[up]);
            Press(keyboard[right]);
            Release(keyboard[up]);
            Release(keyboard[right]);

            Assert.That(input.Pan.Count, Is.EqualTo(4));
            Assert.That(input.Pan[0], Is.EqualTo(Vector2.up));
            Assert.That(input.Pan[1].x, Is.EqualTo(0.7071068f).Within(0.00001f));
            Assert.That(input.Pan[1].y, Is.EqualTo(0.7071068f).Within(0.00001f));
            Assert.That(input.Pan[2], Is.EqualTo(Vector2.right));
            Assert.That(input.Pan[3], Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void EdgePanPublishesDirectionChangesAndStopsOutsideTheViewport()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(
                LoadAsset(), gameState, () => new Rect(100, 50, 200, 100), 20);
            using var input = new InputLog(controller);
            controller.Enable();

            Set(mouse.position, new Vector2(200, 100));
            Assert.That(input.EdgePan, Is.Empty);

            Set(mouse.position, new Vector2(285, 100));
            InputDevices.Update();
            Assert.That(controller.GetEdgePanDirection(), Is.EqualTo(Vector2.right));
            Assert.That(input.EdgePan, Is.EqualTo(new[] { Vector2.right }));

            Set(mouse.position, new Vector2(285, 140));
            Set(mouse.position, new Vector2(305, 140));
            Assert.That(input.EdgePan.Count, Is.EqualTo(3));
            Assert.That(input.EdgePan[1].x, Is.EqualTo(0.7071068f).Within(0.00001f));
            Assert.That(input.EdgePan[1].y, Is.EqualTo(0.7071068f).Within(0.00001f));
            Assert.That(input.EdgePan[2], Is.EqualTo(Vector2.zero));
            Assert.That(controller.GetEdgePanDirection(), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void EdgePanReevaluatesAStationaryPointerAfterPauseAndViewportChanges()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            Set(mouse.position, new Vector2(10, 50));
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            var viewport = new Rect(0, 0, 200, 100);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState, () => viewport);
            using var input = new InputLog(controller);
            controller.Enable();
            InputDevices.Update();

            Assert.That(gameState.TryPause().Succeeded, Is.True);
            InputDevices.Update();
            Assert.That(controller.GetEdgePanDirection(), Is.EqualTo(Vector2.zero));
            Assert.That(input.EdgePan, Is.EqualTo(new[] { Vector2.left }));

            Assert.That(gameState.TryResume().Succeeded, Is.True);
            InputDevices.Update();
            viewport = new Rect(-100, 0, 300, 100);
            InputDevices.Update();

            Assert.That(input.EdgePan, Is.EqualTo(new[] { Vector2.left, Vector2.left, Vector2.zero }));
        }

        [Test]
        public void FirstPrimaryPressCanReadTheStationaryPointerPosition()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var point = new Vector2(96, 54);
            Set(mouse.position, point);
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            Vector2? pressedAt = null;
            void RecordPosition()
            {
                if (controller.TryGetPointerPosition(out var position))
                    pressedAt = position;
            }

            controller.PrimaryPressed += RecordPosition;
            try
            {
                controller.Enable();
                PressAndRelease(mouse.leftButton);
                Assert.That(pressedAt, Is.EqualTo(point));

                Assert.That(gameState.TryPause().Succeeded, Is.True);
                Assert.That(controller.TryGetPointerPosition(out _), Is.False);
                Assert.That(gameState.TryResume().Succeeded, Is.True);
                pressedAt = null;
                PressAndRelease(mouse.leftButton);
                Assert.That(pressedAt, Is.EqualTo(point));
            }
            finally
            {
                controller.PrimaryPressed -= RecordPosition;
            }
        }

        [Test]
        public void ZoomReportsTheNetScrollAcrossEventsInOneInputUpdate()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            Set(mouse.scroll, new Vector2(0, 3), queueEventOnly: true);
            Set(mouse.scroll, new Vector2(0, 3), queueEventOnly: true);
            InputDevices.Update();
            Set(mouse.scroll, new Vector2(0, 3), queueEventOnly: true);
            Set(mouse.scroll, new Vector2(0, -3), queueEventOnly: true);
            InputDevices.Update();

            Assert.That(input.Zoom, Is.EqualTo(new[] { 6f }));
        }

        [Test]
        public void CampaignSelectLoadingAndFailedInitializationSuppressInput()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            bool visitedLoading = false;
            controller.Enable();
            Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            void TryInputDuringLoading(GameFlowChangedEventArgs args)
            {
                if (args.Current != GameFlow.Loading)
                    return;

                visitedLoading = true;
                PressAndRelease(mouse.leftButton);
            }

            gameState.OnGameFlowChanged += TryInputDuringLoading;
            try
            {
                var failed = gameState.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("", null, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));
                Assert.That(failed.Succeeded, Is.False);
                Assert.That(visitedLoading, Is.True);
                Assert.That(gameState.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
                PressAndRelease(mouse.leftButton);
                Assert.That(input.Presses, Is.Zero);
            }
            finally
            {
                gameState.OnGameFlowChanged -= TryInputDuringLoading;
            }
        }

        [Test]
        public void PauseAndScoringSuppressInput()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var keyboard = InputDevices.AddDevice<Keyboard>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            Assert.That(gameState.TryPause().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.Zero);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(1));

            Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value)
                .Succeeded, Is.True);
            Assert.That(gameState.GetGamePhase(), Is.EqualTo(GamePhase.Crisis));
            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            Assert.That(gameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            Press(mouse.leftButton);
            Press(keyboard.wKey);
            Assert.That(input.Presses, Is.EqualTo(2));
            Assert.That(input.Pan, Is.EqualTo(new[] { Vector2.up }));

            Assert.That(gameState.TryAdvanceCrisisTime(24f).Succeeded, Is.True);
            Assert.That(gameState.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
            Release(mouse.leftButton);
            Release(keyboard.wKey);
            PressAndRelease(mouse.leftButton);
            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(2));
            Assert.That(input.Releases, Is.EqualTo(1));
            Assert.That(input.Pan, Is.EqualTo(new[] { Vector2.up }));
        }

        [TestCase(GamePhase.Preparation)]
        [TestCase(GamePhase.Scoring)]
        public void ScenarioExitStopsInputThroughTeardownAndPhaseReset(GamePhase startingPhase)
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            if (startingPhase == GamePhase.Scoring)
            {
                Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value)
                    .Succeeded, Is.True);
                Assert.That(gameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
                Assert.That(gameState.TryAdvanceCrisisTime(24f).Succeeded, Is.True);
            }

            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            void TryInputDuringScenarioEnding(ScenarioEndingEventArgs args)
            {
                PressAndRelease(mouse.leftButton);
            }

            void TryInputDuringPhaseReset(GamePhaseChangedEventArgs args)
            {
                if (args.Current == GamePhase.Preparation)
                    PressAndRelease(mouse.leftButton);
            }

            gameState.OnScenarioEnding += TryInputDuringScenarioEnding;
            gameState.OnGamePhaseChanged += TryInputDuringPhaseReset;
            try
            {
                Assert.That(gameState.TryEndScenario().Succeeded, Is.True);
                Assert.That(gameState.GetGameFlow(), Is.EqualTo(GameFlow.MainMenu));
                PressAndRelease(mouse.leftButton);
                Assert.That(input.Presses, Is.Zero);
            }
            finally
            {
                gameState.OnGamePhaseChanged -= TryInputDuringPhaseReset;
                gameState.OnScenarioEnding -= TryInputDuringScenarioEnding;
            }

            StartGameplay(gameState);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(1));
        }

        [Test]
        public void ToolModeChangesDoNotControlDeliveryAndInputDoesNotChangeTheActiveTool()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            using var input = new InputLog(controller);
            controller.Enable();

            Assert.That(gameState.TrySetToolState(ToolState.Placement, "barrier").Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(1));
            Assert.That(gameState.GetToolState(), Is.EqualTo(ToolState.Placement));
            Assert.That(gameState.GetActiveToolId(), Is.EqualTo("barrier"));

            Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value)
                .Succeeded, Is.True);
            Assert.That(gameState.TrySetToolState(ToolState.Inspection, "tower").Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(2));
            Assert.That(gameState.GetToolState(), Is.EqualTo(ToolState.Inspection));
            Assert.That(gameState.GetActiveToolId(), Is.EqualTo("tower"));
        }

        [Test]
        public void RepeatedEnableDisableAndDisposalKeepEachAssetInstanceIndependent()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var asset = LoadAsset();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(asset, gameState);
            using var otherController = new Dev_MapInputController(asset, gameState);
            using var input = new InputLog(controller);
            using var otherInput = new InputLog(otherController);
            controller.Enable();
            controller.Enable();
            otherController.Enable();
            Press(mouse.leftButton);

            controller.Disable();
            controller.Disable();
            Release(mouse.leftButton);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(1));
            Assert.That(input.Releases, Is.Zero);
            Assert.That(otherInput.Presses, Is.EqualTo(2));

            controller.Enable();
            PressAndRelease(mouse.leftButton);
            controller.Dispose();
            controller.Dispose();
            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(input.Presses, Is.EqualTo(2));
            Assert.That(input.Releases, Is.EqualTo(1));
            Assert.That(otherInput.Presses, Is.EqualTo(4));
            Assert.That(asset.FindActionMap("Map").enabled, Is.False);
            Assert.Throws<ObjectDisposedException>(controller.Enable);
        }

        private static InputActionAsset LoadAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            return asset;
        }

        private static void StartGameplay(Dev_GameStateController gameState)
        {
            Assert.That(gameState.TryEnterCampaignSelect().Succeeded, Is.True);
            var schedule = new Dev_PreparationSchedule(ScenarioDate, ScenarioDate, 1);
            var result = gameState.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("test", schedule, new Dev_CrisisSchedule(System.TimeSpan.Zero, 24, 1)));
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        private sealed class InputLog : IDisposable
        {
            private readonly Dev_MapInputController _controller;

            public InputLog(Dev_MapInputController controller)
            {
                _controller = controller;
                _controller.PointerPositionChanged += Positions.Add;
                _controller.PrimaryPressed += RecordPress;
                _controller.PrimaryReleasedOrCanceled += RecordRelease;
                _controller.SecondaryPressed += RecordSecondaryPress;
                _controller.PanChanged += Pan.Add;
                _controller.EdgePanChanged += EdgePan.Add;
                _controller.Zoomed += Zoom.Add;
            }

            public List<Vector2> Positions { get; } = new List<Vector2>();
            public List<Vector2> Pan { get; } = new List<Vector2>();
            public List<Vector2> EdgePan { get; } = new List<Vector2>();
            public List<float> Zoom { get; } = new List<float>();
            public int Presses { get; private set; }
            public int Releases { get; private set; }
            public int SecondaryPresses { get; private set; }

            public void Dispose()
            {
                _controller.PointerPositionChanged -= Positions.Add;
                _controller.PrimaryPressed -= RecordPress;
                _controller.PrimaryReleasedOrCanceled -= RecordRelease;
                _controller.SecondaryPressed -= RecordSecondaryPress;
                _controller.PanChanged -= Pan.Add;
                _controller.EdgePanChanged -= EdgePan.Add;
                _controller.Zoomed -= Zoom.Add;
            }

            private void RecordPress() => Presses++;
            private void RecordRelease() => Releases++;
            private void RecordSecondaryPress() => SecondaryPresses++;
        }
    }
}
