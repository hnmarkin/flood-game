using System;
using System.Collections.Generic;
using FloodGame.Dev.GameState;
using FloodGame.Dev.InputSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using InputDevices = UnityEngine.InputSystem.InputSystem;

namespace FloodGame.Dev.ToolSystem.Tests
{
    public sealed class Dev_ToolControllerTests : InputTestFixture
    {
        private const string InputPath = "Assets/Dev/Dev_InputSystem/Dev_MapInputActions.inputactions";
        private Dev_GameStateController _game;
        private Dev_MapInputController _input;
        private Dev_ToolController _router;
        private Mouse _mouse;
        private Keyboard _keyboard;
        private RecordingHandler _first;
        private RecordingHandler _second;
        private List<string> _calls;
        private bool _blockingUi;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            _mouse = InputDevices.AddDevice<Mouse>();
            _keyboard = InputDevices.AddDevice<Keyboard>();
            _calls = new List<string>();
            _blockingUi = false;
            _first = new RecordingHandler("first", _calls);
            _second = new RecordingHandler("second", _calls);
            _game = new Dev_GameStateController();
            Assert.That(_game.TryEnterCampaignSelect().Succeeded, Is.True);
            var date = new DateTime(2026, 1, 1);
            var scenario = new Dev_ScenarioConfiguration("tools",
                new Dev_PreparationSchedule(date, date, 1), new Dev_CrisisSchedule(TimeSpan.Zero, 24, 1));
            Assert.That(_game.TryBeginScenarioInitialization(scenario).Succeeded, Is.True);
            _input = new Dev_MapInputController(AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath), _game);
            _router = new Dev_ToolController(_game, _input, new Dictionary<ToolState, IDevMapToolHandler>
            {
                { ToolState.BarrierPlacement, _first },
                { ToolState.Inspection, _second }
            }, _ => _blockingUi);
            _input.Enable();
            _router.Enable();
        }

        [TearDown]
        public override void TearDown()
        {
            _router?.Dispose();
            _input?.Dispose();
            base.TearDown();
        }

        [Test]
        public void RefusedSwitchesKeepTheActiveGestureAndAcceptedSwitchReleasesOwnership()
        {
            Activate(ToolState.BarrierPlacement);
            _calls.Clear();
            Set(_mouse.position, new Vector2(20, 40));
            Press(_mouse.leftButton);

            Assert.That(_router.TryActivate(ToolState.EvacuationSelection).Succeeded, Is.False);
            _second.Refusal = "Unavailable for inspection.";
            Assert.That(_router.TryActivate(ToolState.Inspection).Message, Is.EqualTo(_second.Refusal));
            Assert.That(_router.TryActivate(ToolState.BarrierPlacement).FailureCode,
                Is.EqualTo(GameStateFailureCode.RedundantRequest));
            Assert.That(_game.GetToolState(), Is.EqualTo(ToolState.BarrierPlacement));
            Release(_mouse.leftButton);
            Assert.That(_calls, Is.EqualTo(new[] { "first:PointerMoved", "first:PrimaryPressed", "first:PrimaryReleased" }));

            _second.Refusal = null;
            _calls.Clear();
            Press(_mouse.leftButton);
            Activate(ToolState.Inspection);
            Release(_mouse.leftButton);
            PressAndRelease(_mouse.leftButton);
            Assert.That(_calls, Is.EqualTo(new[]
            {
                "first:PrimaryPressed", "first:Exit", "second:Enter", "second:PointerMoved",
                "second:PrimaryPressed", "second:PrimaryReleased"
            }));
        }

        [TestCase("pause")]
        [TestCase("phase")]
        [TestCase("scenario")]
        [TestCase("router")]
        [TestCase("source")]
        public void ResetClearsInteractionAndRejectsLateRelease(string reset)
        {
            Activate(ToolState.BarrierPlacement);
            _calls.Clear();
            Press(_mouse.leftButton);

            switch (reset)
            {
                case "pause":
                    Assert.That(_game.TryPause().Succeeded, Is.True);
                    Assert.That(_router.TryActivate(ToolState.Inspection).Succeeded, Is.False);
                    Assert.That(_game.TryResume().Succeeded, Is.True);
                    break;
                case "phase":
                    Assert.That(_game.TryAdvancePreparationTurn(_game.GetOpenPreparationDecisionWindow().Value)
                        .Succeeded, Is.True);
                    Assert.That(_game.GetGamePhase(), Is.EqualTo(GamePhase.Crisis));
                    break;
                case "scenario":
                    Assert.That(_game.TryEndScenario().Succeeded, Is.True);
                    break;
                case "router":
                    _router.Disable();
                    _router.Enable();
                    break;
                case "source":
                    _input.Disable();
                    _input.Enable();
                    break;
            }

            Assert.That(_game.GetToolState(), Is.EqualTo(ToolState.Normal));
            Assert.That(_calls, Is.EqualTo(new[] { "first:PrimaryPressed", "first:Exit" }));
            if (reset != "scenario")
                Activate(ToolState.Inspection);
            _calls.Clear();
            Release(_mouse.leftButton);
            Assert.That(_calls, Is.Empty);
        }

        [Test]
        public void EscapeCancelsThenDeselectsAndRightClickStaysSecondary()
        {
            Activate(ToolState.BarrierPlacement);
            _calls.Clear();
            Press(_mouse.leftButton);
            PressAndRelease(_mouse.rightButton);
            PressAndRelease(_keyboard.escapeKey);
            Release(_mouse.leftButton);

            Assert.That(_game.GetToolState(), Is.EqualTo(ToolState.BarrierPlacement));
            Assert.That(_calls, Is.EqualTo(new[]
                { "first:PrimaryPressed", "first:SecondaryPressed", "first:CancelGesture" }));

            PressAndRelease(_keyboard.escapeKey);
            Assert.That(_game.GetToolState(), Is.EqualTo(ToolState.Normal));
            Assert.That(_calls[^1], Is.EqualTo("first:Exit"));
        }

        [Test]
        public void UiKeepsThePressAfterDismissalAndCameraInputRemainsIndependent()
        {
            var pan = new List<Vector2>();
            var zoom = new List<float>();
            _input.PanChanged += pan.Add;
            _input.Zoomed += zoom.Add;
            Activate(ToolState.BarrierPlacement);
            _calls.Clear();

            _blockingUi = true;
            Press(_mouse.leftButton);
            _blockingUi = false;
            Release(_mouse.leftButton);
            Assert.That(_calls, Is.Empty);
            PressAndRelease(_mouse.leftButton);
            PressAndRelease(_keyboard.wKey);
            Set(_mouse.scroll, new Vector2(0, 2));
            Assert.That(_calls, Is.EqualTo(new[] { "first:PrimaryPressed", "first:PrimaryReleased" }));
            Assert.That(pan, Is.EqualTo(new[] { Vector2.up, Vector2.zero }));
            Assert.That(zoom, Is.EqualTo(new[] { 2f }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlockedReleaseAndDeviceResetCancelWithoutCommitting(bool resetDevice)
        {
            Activate(ToolState.BarrierPlacement);
            _calls.Clear();
            Press(_mouse.leftButton);
            if (resetDevice)
                InputDevices.ResetDevice(_mouse);
            else
            {
                _blockingUi = true;
                Release(_mouse.leftButton);
            }

            Assert.That(_calls, Is.EqualTo(new[] { "first:PrimaryPressed", "first:CancelGesture" }));
            Assert.That(_game.GetToolState(), Is.EqualTo(ToolState.BarrierPlacement));
        }

        private void Activate(ToolState state)
        {
            GameStateResult result = _router.TryActivate(state);
            Assert.That(result.Succeeded, Is.True, result.Message);
        }

        private sealed class RecordingHandler : IDevMapToolHandler
        {
            private readonly string _name;
            private readonly List<string> _calls;
            private bool _held;

            public RecordingHandler(string name, List<string> calls)
            {
                _name = name;
                _calls = calls;
            }

            public string Refusal { get; set; }

            public bool CanEnter(out string reason)
            {
                reason = Refusal;
                return reason == null;
            }

            public void Enter() => _calls.Add(_name + ":Enter");

            public void Exit()
            {
                _held = false;
                _calls.Add(_name + ":Exit");
            }

            public Dev_MapToolInputResult HandleMapInput(Dev_MapToolInput input)
            {
                if (input.Kind == Dev_MapToolInputKind.CancelGesture && !_held)
                    return Dev_MapToolInputResult.Ignored;

                _calls.Add(_name + ":" + input.Kind);
                if (input.Kind == Dev_MapToolInputKind.CancelGesture)
                {
                    _held = false;
                    return Dev_MapToolInputResult.GestureCanceled;
                }

                if (input.Kind == Dev_MapToolInputKind.PrimaryPressed)
                    _held = true;
                else if (input.Kind == Dev_MapToolInputKind.PrimaryReleased)
                    _held = false;
                return Dev_MapToolInputResult.Handled;
            }
        }
    }
}
