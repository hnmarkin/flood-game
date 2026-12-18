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
            int presses = 0;
            controller.PrimaryPressed += () => presses++;
            controller.Enable();

            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.Zero);

            StartGameplay(gameState);
            PressAndRelease(mouse.leftButton);

            Assert.That(presses, Is.EqualTo(1));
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
            var positions = new List<Vector2>();
            var primary = new List<string>();
            var pan = new List<Vector2>();
            var zoom = new List<float>();
            int secondaryPresses = 0;
            controller.PointerPositionChanged += positions.Add;
            controller.PrimaryPressed += () => primary.Add("press");
            controller.PrimaryReleasedOrCanceled += () => primary.Add("release");
            controller.SecondaryPressed += () => secondaryPresses++;
            controller.PanChanged += pan.Add;
            controller.Zoomed += zoom.Add;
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

            Assert.That(positions, Is.EqualTo(new[] { screenPoint, Vector2.zero }));
            Assert.That(primary, Is.EqualTo(new[] { "press", "release" }));
            Assert.That(secondaryPresses, Is.EqualTo(2));
            Assert.That(pan, Is.EqualTo(new[]
            {
                Vector2.up, Vector2.zero, Vector2.up, Vector2.zero,
                Vector2.left, Vector2.zero, Vector2.left, Vector2.zero,
                Vector2.down, Vector2.zero, Vector2.down, Vector2.zero,
                Vector2.right, Vector2.zero, Vector2.right, Vector2.zero
            }));
            Assert.That(zoom, Is.EqualTo(new[] { 3f, -3f }));
        }

        [Test]
        public void CampaignSelectLoadingAndFailedInitializationSuppressInput()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            int presses = 0;
            bool visitedLoading = false;
            controller.PrimaryPressed += () => presses++;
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
                var failed = gameState.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("", null));
                Assert.That(failed.Succeeded, Is.False);
                Assert.That(visitedLoading, Is.True);
                Assert.That(gameState.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
                PressAndRelease(mouse.leftButton);
                Assert.That(presses, Is.Zero);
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
            int presses = 0;
            int releases = 0;
            var pan = new List<Vector2>();
            controller.PrimaryPressed += () => presses++;
            controller.PrimaryReleasedOrCanceled += () => releases++;
            controller.PanChanged += pan.Add;
            controller.Enable();

            Assert.That(gameState.TryPause().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.Zero);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(1));

            Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value)
                .Succeeded, Is.True);
            Assert.That(gameState.GetGamePhase(), Is.EqualTo(GamePhase.Crisis));
            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            Assert.That(gameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            Press(mouse.leftButton);
            Press(keyboard.wKey);
            Assert.That(presses, Is.EqualTo(2));
            Assert.That(pan, Is.EqualTo(new[] { Vector2.up }));

            Assert.That(gameState.TryReportCrisisDurationElapsed().Succeeded, Is.True);
            Assert.That(gameState.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
            Release(mouse.leftButton);
            Release(keyboard.wKey);
            PressAndRelease(mouse.leftButton);
            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(2));
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(pan, Is.EqualTo(new[] { Vector2.up }));
        }

        [Test]
        public void ScenarioExitDoesNotReopenInputWhenPhaseResetsBeforeFlow()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value)
                .Succeeded, Is.True);
            Assert.That(gameState.TryAcknowledgeCrisisStart().Succeeded, Is.True);
            Assert.That(gameState.TryReportCrisisDurationElapsed().Succeeded, Is.True);

            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            int presses = 0;
            controller.PrimaryPressed += () => presses++;
            controller.Enable();

            void TryInputDuringPhaseReset(GamePhaseChangedEventArgs args)
            {
                if (args.Current == GamePhase.Preparation)
                    PressAndRelease(mouse.leftButton);
            }

            gameState.OnGamePhaseChanged += TryInputDuringPhaseReset;
            try
            {
                Assert.That(gameState.TryEndScenario().Succeeded, Is.True);
                Assert.That(gameState.GetGameFlow(), Is.EqualTo(GameFlow.MainMenu));
                PressAndRelease(mouse.leftButton);
                Assert.That(presses, Is.Zero);
            }
            finally
            {
                gameState.OnGamePhaseChanged -= TryInputDuringPhaseReset;
            }

            StartGameplay(gameState);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(1));
        }

        [Test]
        public void ToolModeChangesDoNotControlDeliveryAndInputDoesNotChangeTheActiveTool()
        {
            var mouse = InputDevices.AddDevice<Mouse>();
            var gameState = new Dev_GameStateController();
            StartGameplay(gameState);
            using var controller = new Dev_MapInputController(LoadAsset(), gameState);
            int presses = 0;
            controller.PrimaryPressed += () => presses++;
            controller.Enable();

            Assert.That(gameState.TrySetToolState(ToolState.Placement, "barrier").Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(1));
            Assert.That(gameState.GetToolState(), Is.EqualTo(ToolState.Placement));
            Assert.That(gameState.GetActiveToolId(), Is.EqualTo("barrier"));

            Assert.That(gameState.TryAdvancePreparationTurn(gameState.GetOpenPreparationDecisionWindow().Value)
                .Succeeded, Is.True);
            Assert.That(gameState.TrySetToolState(ToolState.Inspection, "tower").Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(2));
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
            int presses = 0;
            int releases = 0;
            int otherPresses = 0;
            controller.PrimaryPressed += () => presses++;
            controller.PrimaryReleasedOrCanceled += () => releases++;
            otherController.PrimaryPressed += () => otherPresses++;
            controller.Enable();
            controller.Enable();
            otherController.Enable();
            Press(mouse.leftButton);

            controller.Disable();
            controller.Disable();
            Release(mouse.leftButton);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(1));
            Assert.That(releases, Is.Zero);
            Assert.That(otherPresses, Is.EqualTo(2));

            controller.Enable();
            PressAndRelease(mouse.leftButton);
            controller.Dispose();
            controller.Dispose();
            Assert.That(gameState.TryPause().Succeeded, Is.True);
            Assert.That(gameState.TryResume().Succeeded, Is.True);
            PressAndRelease(mouse.leftButton);
            Assert.That(presses, Is.EqualTo(2));
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(otherPresses, Is.EqualTo(4));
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
            var result = gameState.TryBeginScenarioInitialization(new Dev_ScenarioConfiguration("test", schedule));
            Assert.That(result.Succeeded, Is.True, result.Message);
        }
    }
}
