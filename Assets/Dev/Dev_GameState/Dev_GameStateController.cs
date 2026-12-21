using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    /// <summary>
    /// Authoritative, scene-independent Game State implementation for the Dev lifecycle foundation.
    /// The owner of this object is responsible for keeping the instance alive across scene changes.
    /// </summary>
    public sealed class Dev_GameStateController : IDevGameState
    {
        private readonly Dev_ScenarioInitializerSet _initializers;
        private readonly List<IDevScenarioInitializer> _initializedScenarioSystems =
            new List<IDevScenarioInitializer>();

        private GameFlow _gameFlow = GameFlow.MainMenu;
        private GamePhase _gamePhase = GamePhase.Preparation;
        private ToolState _toolState = ToolState.Normal;
        private string _activeToolId;
        private string _scenarioId;
        private bool _scenarioActive;
        private Dev_ScenarioInitializationContext _scenarioContext;
        private int _preparationDecisionWindow;
        private PreparationWindowState _preparationWindowState;
        private bool _beginningCrisis;
        private bool _changingCrisisTime;
        private bool _advancingPreparation;
        private bool _changingFlow;
        private Dev_TimeController _time;

        internal bool IsPublishingPreparationTransaction { get; set; }

        private bool IsPublishingLedgerChange => IsPublishingPreparationTransaction ||
            _scenarioContext?.Modifiers?.IsPublishing == true ||
            _scenarioContext?.Resources?.IsPublishing == true;

        internal bool OwnsPreparationLedgers(Dev_ModifierController modifiers, Dev_ResourceController resources) =>
            _scenarioContext?.Modifiers == modifiers && _scenarioContext?.Resources == resources;

        private enum PreparationWindowState
        {
            Closed,
            Open,
            Completing
        }

        public Dev_GameStateController(Dev_ScenarioInitializerSet initializers = null)
        {
            _initializers = initializers ?? new Dev_ScenarioInitializerSet();
        }

        public event Action<GameFlowChangedEventArgs> OnGameFlowChanged;
        public event Action<GamePhaseChangedEventArgs> OnGamePhaseChanged;
        public event Action<ToolStateChangedEventArgs> OnToolStateChanged;
        public event Action<ScenarioInitializedEventArgs> OnScenarioInitialized;
        public event Action<ScenarioInitializationFailedEventArgs> OnScenarioInitializationFailed;
        public event Action<ScenarioEndingEventArgs> OnScenarioEnding;
        public event Action<CrisisPresentationRequestedEventArgs> OnCrisisPresentationRequested;
        public event Action<CrisisStartAcknowledgedEventArgs> OnCrisisStartAcknowledged;
        public event Action<Dev_CrisisTimeAdvance> OnCrisisTimeAdvanced;
        public event Action<Dev_CrisisTime> OnCrisisDurationElapsed;
        public event Action<Dev_PreparationTime> OnPreparationTurnAdvanced;

        public GameFlow GetGameFlow()
        {
            return _gameFlow;
        }

        public GamePhase GetGamePhase()
        {
            return _gamePhase;
        }

        public ToolState GetToolState()
        {
            return _toolState;
        }

        public string GetActiveToolId()
        {
            return _activeToolId;
        }

        public string GetScenarioId()
        {
            return _scenarioId;
        }

        public bool IsCrisisAwaitingAcknowledgement()
        {
            return _time?.IsCrisisAwaitingAcknowledgement == true;
        }

        public bool IsCrisisTimeAdvancing() =>
            _gameFlow == GameFlow.Gameplay && _gamePhase == GamePhase.Crisis && _time?.IsCrisisRunning == true;

        public Dev_CrisisTime? GetCrisisTime() => _scenarioActive ? _time?.GetCrisisTime() : null;

        public double? GetCrisisDurationHours() => _scenarioActive ? _time?.CrisisDurationHours : null;

        public GameStateSnapshot GetSnapshot()
        {
            return new GameStateSnapshot(
                _gameFlow,
                _gamePhase,
                _toolState,
                _activeToolId,
                _scenarioId,
                IsCrisisAwaitingAcknowledgement());
        }

        public GameStateResult TryEnterCampaignSelect()
        {
            if (_gameFlow != GameFlow.MainMenu)
                return FailureForCurrentFlow(GameFlow.CampaignSelect);

            return TryChangeFlow(GameFlow.CampaignSelect);
        }

        public ScenarioInitializationResult TryBeginScenarioInitialization(
            IScenarioConfiguration scenario)
        {
            if (_gameFlow != GameFlow.CampaignSelect)
            {
                return ScenarioInitializationResult.Failure(
                    GameStateFailureCode.InvalidTransition,
                    "Scenario initialization requires Campaign Select.",
                    null,
                    Array.Empty<string>());
            }

            if (scenario == null)
            {
                return ScenarioInitializationResult.Failure(
                    GameStateFailureCode.MissingScenario,
                    "Scenario configuration is required.",
                    null,
                    Array.Empty<string>());
            }

            GameStateResult loadingResult = TryChangeFlow(GameFlow.Loading);
            if (!loadingResult.Succeeded)
            {
                return FailedInitialization(
                    scenario.ScenarioId,
                    loadingResult.FailureCode,
                    loadingResult.Message,
                    null,
                    new List<IDevScenarioInitializer>());
            }

            ResetTransientScenarioState();

            if (!scenario.TryValidate(out string scenarioError))
            {
                return FailedInitialization(
                    scenario.ScenarioId,
                    GameStateFailureCode.InvalidScenario,
                    scenarioError ?? "Scenario configuration is invalid.",
                    null,
                    new List<IDevScenarioInitializer>());
            }

            Dev_PreparationSchedule schedule = scenario.PreparationSchedule;
            if (schedule == null || !schedule.TryValidate(out scenarioError))
            {
                return FailedInitialization(scenario.ScenarioId, GameStateFailureCode.InvalidScenario,
                    schedule == null ? "A Preparation schedule is required." : scenarioError, null,
                    new List<IDevScenarioInitializer>());
            }

            Dev_CrisisSchedule crisisSchedule = scenario.CrisisSchedule;
            if (crisisSchedule == null || !crisisSchedule.TryValidate(out scenarioError))
            {
                return FailedInitialization(scenario.ScenarioId, GameStateFailureCode.InvalidScenario,
                    crisisSchedule == null ? "A Crisis schedule is required." : scenarioError, null,
                    new List<IDevScenarioInitializer>());
            }

            _scenarioId = scenario.ScenarioId;
            _time = new Dev_TimeController(schedule, crisisSchedule);
            List<IDevScenarioInitializer> attemptedInitializers =
                new List<IDevScenarioInitializer>();

            if (_initializers.Water != null)
            {
                GameStateResult newRunResult = _initializers.Water.NotifyNewRun();
                if (!newRunResult.Succeeded)
                {
                    attemptedInitializers.Add(_initializers.Water);
                    return FailedInitialization(
                        scenario.ScenarioId,
                        GameStateFailureCode.WaterAdapterFailed,
                        "Water new-run reset failed: " + newRunResult.Message,
                        _initializers.Water.Name,
                        attemptedInitializers);
                }
            }

            var context = new Dev_ScenarioInitializationContext(scenario, GetSnapshot(),
                (id, dueTurn, complete) => _time.TrySchedulePreparationWork(id, dueTurn, complete));
            _scenarioContext = context;
            context.IsInitializing = true;
            try
            {
                foreach (IDevScenarioInitializer initializer in _initializers.InDocumentedOrder())
                {
                    attemptedInitializers.Add(initializer);
                    GameStateResult initializerResult = initializer.Initialize(context);
                    if (initializerResult.Succeeded)
                        continue;

                    return FailedInitialization(
                        scenario.ScenarioId,
                        GameStateFailureCode.InitializerFailed,
                        initializer.Name + " initialization failed: " + initializerResult.Message,
                        initializer.Name,
                        attemptedInitializers);
                }
            }
            finally
            {
                context.IsInitializing = false;
            }

            _initializedScenarioSystems.Clear();
            _initializedScenarioSystems.AddRange(attemptedInitializers);
            _scenarioActive = true;
            _preparationDecisionWindow = 1;
            _preparationWindowState = PreparationWindowState.Open;

            GameStateResult gameplayResult = TryChangeFlow(GameFlow.Gameplay);
            if (!gameplayResult.Succeeded)
            {
                return FailedInitialization(
                    scenario.ScenarioId,
                    gameplayResult.FailureCode,
                    gameplayResult.Message,
                    null,
                    attemptedInitializers);
            }

            OnScenarioInitialized?.Invoke(new ScenarioInitializedEventArgs(
                scenario.ScenarioId,
                GetSnapshot()));
            return ScenarioInitializationResult.Success();
        }

        public GameStateResult TryPause()
        {
            if (_gameFlow != GameFlow.Gameplay)
                return FailureForCurrentFlow(GameFlow.Pause);

            return TryChangeFlow(GameFlow.Pause);
        }

        public GameStateResult TryResume()
        {
            if (_gameFlow != GameFlow.Pause)
                return FailureForCurrentFlow(GameFlow.Gameplay);

            return TryChangeFlow(GameFlow.Gameplay);
        }

        public int? GetOpenPreparationDecisionWindow()
        {
            return CanChangePreparationWindow() && _preparationWindowState == PreparationWindowState.Open
                ? _preparationDecisionWindow
                : (int?)null;
        }

        public Dev_PreparationTime? GetPreparationTime()
        {
            return _scenarioActive ? _time?.GetPreparationTime() : null;
        }

        /// <summary>Registers work whose handler leaves its effects untouched on failure.</summary>
        public GameStateResult TrySchedulePreparationWork(string id, int dueCompletedTurn, Func<GameStateResult> complete)
        {
            return CanEditPreparationQueue()
                ? _time.TrySchedulePreparationWork(id, dueCompletedTurn, complete)
                : GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Scheduling work requires an open Preparation decision window in Gameplay.");
        }

        public GameStateResult TryCancelPreparationWork(string id)
        {
            return CanEditPreparationQueue()
                ? _time.TryCancelPreparationWork(id)
                : GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Canceling work requires an open Preparation decision window in Gameplay.");
        }

        private bool CanEditPreparationQueue()
        {
            return !_advancingPreparation && !_changingFlow && !IsPublishingLedgerChange &&
                GetOpenPreparationDecisionWindow().HasValue;
        }

        public GameStateResult TryAdvancePreparationTurn(int expectedWindow)
        {
            return TryCompletePreparationTurn(expectedWindow, PreparationWindowState.Open);
        }

        public GameStateResult TryRetryPreparationTurn(int expectedWindow)
        {
            return TryCompletePreparationTurn(expectedWindow, PreparationWindowState.Completing);
        }

        private GameStateResult TryCompletePreparationTurn(int expectedWindow, PreparationWindowState expectedState)
        {
            if (_advancingPreparation || _changingFlow || IsPublishingLedgerChange || !CanChangePreparationWindow() ||
                _preparationWindowState != expectedState || _preparationDecisionWindow != expectedWindow)
            {
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "The request requires the matching Preparation decision window in active Gameplay.");
            }

            _advancingPreparation = true;
            _preparationWindowState = PreparationWindowState.Completing;
            bool suspendedWindow = expectedState == PreparationWindowState.Open;
            try
            {
                int prospectiveCompletedTurns = _time.GetPreparationTime().CompletedTurns + 1;
                GameStateResult work = _time.TryCommitDueWork(prospectiveCompletedTurns);
                if (!work.Succeeded)
                    return GameStateResult.Failure(work.FailureCode, work.Message, suspendedWindow || work.Changed);

                if (_initializers.Water != null)
                {
                    GameStateResult water = _initializers.Water.NotifyCompletedPreparationTurn(prospectiveCompletedTurns);
                    if (!water.Succeeded)
                    {
                        return GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed,
                            $"Water handoff for completed Preparation turn {prospectiveCompletedTurns} failed: {water.Message}",
                            suspendedWindow || work.Changed);
                    }
                }

                Dev_PreparationTime time = _time.CompletePreparationTurn(prospectiveCompletedTurns);
                bool isFinalTurn = time.CompletedTurns == time.TotalTurns;
                GameStateResult crisis = null;
                try
                {
                    OnPreparationTurnAdvanced?.Invoke(time);
                }
                finally
                {
                    if (isFinalTurn)
                    {
                        _preparationWindowState = PreparationWindowState.Closed;
                        crisis = BeginCrisis();
                    }
                    else
                    {
                        _preparationDecisionWindow++;
                        _preparationWindowState = PreparationWindowState.Open;
                    }
                }

                return crisis != null && !crisis.Succeeded
                    ? GameStateResult.Failure(crisis.FailureCode,
                        "Final Preparation turn committed. " + crisis.Message, changed: true)
                    : GameStateResult.Success(true);
            }
            finally
            {
                _advancingPreparation = false;
            }
        }

        private bool CanChangePreparationWindow()
        {
            return _scenarioActive && !_beginningCrisis && GetSnapshot() is
                { GameFlow: GameFlow.Gameplay, GamePhase: GamePhase.Preparation };
        }

        public GameStateResult TrySetToolState(ToolState toolState, string activeToolId)
        {
            if (_advancingPreparation || _changingCrisisTime)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Tool State cannot change during a time transition.");

            if (!Enum.IsDefined(typeof(ToolState), toolState))
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidArgument,
                    "Tool State is not defined.");
            }

            if (_gameFlow != GameFlow.Gameplay)
                return FailureForCurrentFlow(GameFlow.Gameplay);

            if (toolState == ToolState.Normal)
            {
                activeToolId = null;
            }
            else if (string.IsNullOrWhiteSpace(activeToolId))
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidArgument,
                    "A non-Normal Tool State requires an active tool ID.");
            }

            if (_toolState == toolState && _activeToolId == activeToolId)
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.RedundantRequest,
                    "The requested Tool State is already active.");
            }

            PublishToolState(toolState, activeToolId);
            return GameStateResult.Success(true);
        }

        public GameStateResult TryBeginCrisis()
        {
            if (_gameFlow != GameFlow.Gameplay)
                return FailureForCurrentFlow(GameFlow.Gameplay);

            if (_gamePhase != GamePhase.Preparation)
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidTransition,
                    "Crisis can begin only from Preparation.");
            }

            Dev_PreparationTime? time = GetPreparationTime();
            if (_beginningCrisis || _advancingPreparation || _changingFlow || IsPublishingLedgerChange ||
                _preparationWindowState != PreparationWindowState.Closed || !time.HasValue ||
                time.Value.CompletedTurns != time.Value.TotalTurns)
            {
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Crisis requires the final Preparation turn to be complete.");
            }

            return BeginCrisis();
        }

        private GameStateResult BeginCrisis()
        {
            GamePhase previous = _gamePhase;
            _beginningCrisis = true;
            try
            {
                if (_initializers.Water != null)
                {
                    GameStateResult waterResult =
                        _initializers.Water.NotifyGamePhaseChanged(GamePhase.Crisis);
                    if (!waterResult.Succeeded)
                    {
                        return GameStateResult.Failure(
                            GameStateFailureCode.WaterAdapterFailed,
                            "Water Crisis transition failed: " + waterResult.Message);
                    }
                }

                _preparationWindowState = PreparationWindowState.Closed;
                PublishToolState(ToolState.Normal, null);
                _gamePhase = GamePhase.Crisis;
                _time.EnterCrisis();
                OnGamePhaseChanged?.Invoke(new GamePhaseChangedEventArgs(previous, _gamePhase, GetSnapshot()));
                OnCrisisPresentationRequested?.Invoke(new CrisisPresentationRequestedEventArgs(GetSnapshot()));
                return GameStateResult.Success(true);
            }
            finally
            {
                _beginningCrisis = false;
            }
        }

        public GameStateResult TryAcknowledgeCrisisStart()
        {
            if (_advancingPreparation || _beginningCrisis || _changingCrisisTime || _changingFlow ||
                IsPublishingLedgerChange || _gameFlow != GameFlow.Gameplay || _gamePhase != GamePhase.Crisis)
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidTransition,
                    "Crisis acknowledgement requires active Gameplay and Crisis.");
            }

            if (!IsCrisisAwaitingAcknowledgement())
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.RedundantRequest,
                    "Crisis start has already been acknowledged.");
            }

            _changingCrisisTime = true;
            try
            {
                if (_initializers.Water != null)
                {
                    GameStateResult waterResult = _initializers.Water.NotifyCrisisTimeStarted();
                    if (!waterResult.Succeeded)
                    {
                        return GameStateResult.Failure(
                            GameStateFailureCode.WaterAdapterFailed,
                            "Water Crisis start failed: " + waterResult.Message);
                    }
                }

                _time.AcknowledgeCrisisStart();
                OnCrisisStartAcknowledged?.Invoke(new CrisisStartAcknowledgedEventArgs(GetSnapshot()));
                return GameStateResult.Success(true);
            }
            finally
            {
                _changingCrisisTime = false;
            }
        }

        public GameStateResult TryAdvanceCrisisTime(float unscaledDeltaSeconds)
        {
            if (_changingCrisisTime || _changingFlow || _advancingPreparation || IsPublishingLedgerChange ||
                !IsCrisisTimeAdvancing())
            {
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Crisis time can advance only during acknowledged Crisis Gameplay.");
            }

            if (!Dev_CrisisSchedule.IsPositiveFinite(unscaledDeltaSeconds))
                return GameStateResult.Failure(GameStateFailureCode.InvalidArgument,
                    "The wall-clock delta must be finite and positive.");

            float eventPacing = 1f;
            if (_scenarioContext?.Modifiers is Dev_ModifierController modifiers)
                eventPacing = modifiers.GetModifierValue(Dev_ModifierKey.EventPacing);

            if (!_time.TryPlanCrisisAdvance(unscaledDeltaSeconds, eventPacing, out var advance))
                return GameStateResult.Failure(GameStateFailureCode.InvalidArgument,
                    "The wall-clock delta is too small to advance the Crisis clock.");

            _changingCrisisTime = true;
            try
            {
                if (_initializers.Water != null)
                {
                    float waterSeconds = (float)advance.WaterSimulationSeconds;
                    if (!Dev_CrisisSchedule.IsPositiveFinite(waterSeconds))
                        return GameStateResult.Failure(GameStateFailureCode.InvalidArgument,
                            "The Crisis delta does not translate into a finite, positive Water duration.");

                    GameStateResult waterResult = _initializers.Water.NotifyCrisisTimeAdvanced(waterSeconds);
                    if (!waterResult.Succeeded)
                        return GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed,
                            "Water Crisis advance failed: " + waterResult.Message);
                }

                _time.CommitCrisisAdvance(advance);
                if (!advance.IsFinal)
                {
                    OnCrisisTimeAdvanced?.Invoke(advance);
                    return GameStateResult.Success(true);
                }

                return CompleteCrisis(advance);
            }
            finally
            {
                _changingCrisisTime = false;
            }
        }

        private GameStateResult CompleteCrisis(Dev_CrisisTimeAdvance advance)
        {
            _gamePhase = GamePhase.Scoring;
            GameStateResult waterStop = _initializers.Water?.NotifyCrisisTimeStopped();
            GameStateResult waterPhase = _initializers.Water?.NotifyGamePhaseChanged(GamePhase.Scoring);
            try
            {
                PublishToolState(ToolState.Normal, null);
                OnGamePhaseChanged?.Invoke(new GamePhaseChangedEventArgs(GamePhase.Crisis, _gamePhase, GetSnapshot()));
                OnCrisisTimeAdvanced?.Invoke(advance);
            }
            finally
            {
                OnCrisisDurationElapsed?.Invoke(advance.Current);
            }

            if (waterStop?.Succeeded == false || waterPhase?.Succeeded == false)
                return GameStateResult.Failure(GameStateFailureCode.WaterAdapterFailed,
                    $"Scoring began with a Water lifecycle failure. Stop: {waterStop?.Message} Phase: {waterPhase?.Message}",
                    changed: true);

            return GameStateResult.Success(true);
        }

        public GameStateResult TryEndScenario()
        {
            if (_beginningCrisis || _changingCrisisTime || _advancingPreparation || _changingFlow || IsPublishingLedgerChange)
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidTransition,
                    "The scenario cannot end during a phase transition or ledger notification.");
            }
            if (!_scenarioActive ||
                (_gameFlow != GameFlow.Gameplay && _gameFlow != GameFlow.Pause))
            {
                return GameStateResult.Failure(
                    GameStateFailureCode.InvalidTransition,
                    "Scenario ending requires an active Gameplay or Pause state.");
            }

            _preparationWindowState = PreparationWindowState.Closed;
            OnScenarioEnding?.Invoke(new ScenarioEndingEventArgs(_scenarioId, GetSnapshot()));

            List<string> teardownErrors = TeardownInitializers(_initializedScenarioSystems);
            GameStateFailureCode failureCode = teardownErrors.Count > 0
                ? GameStateFailureCode.TeardownFailed
                : GameStateFailureCode.None;

            if (_initializers.Water != null)
            {
                GameStateResult waterResult =
                    _initializers.Water.NotifyGameFlowChanged(GameFlow.MainMenu);
                if (!waterResult.Succeeded)
                {
                    teardownErrors.Add("Water Main Menu transition failed: " + waterResult.Message);
                    if (failureCode == GameStateFailureCode.None)
                        failureCode = GameStateFailureCode.WaterAdapterFailed;
                }
            }

            PublishToolState(ToolState.Normal, null);
            PublishPhase(GamePhase.Preparation);
            _scenarioActive = false;
            _time = null;
            _scenarioId = null;
            _initializedScenarioSystems.Clear();

            PublishFlow(GameFlow.MainMenu);
            return failureCode == GameStateFailureCode.None
                ? GameStateResult.Success(true)
                : GameStateResult.Failure(failureCode, string.Join(" ", teardownErrors), changed: true);
        }

        private GameStateResult TryChangeFlow(GameFlow next)
        {
            if (_advancingPreparation || _beginningCrisis || _changingCrisisTime || _changingFlow)
                return GameStateResult.Failure(GameStateFailureCode.InvalidTransition,
                    "Game Flow cannot change during a turn or lifecycle transition.");

            _changingFlow = true;
            try
            {
                return ChangeFlow(next);
            }
            finally
            {
                _changingFlow = false;
            }
        }

        private GameStateResult ChangeFlow(GameFlow next)
        {
            if (!IsLegalFlowTransition(_gameFlow, next))
            {
                return GameStateResult.Failure(
                    _gameFlow == next
                        ? GameStateFailureCode.RedundantRequest
                        : GameStateFailureCode.InvalidTransition,
                    _gameFlow == next
                        ? "The requested Game Flow is already active."
                        : string.Format(
                            "The Game Flow transition {0} -> {1} is not legal.",
                            _gameFlow,
                            next));
            }

            if (_initializers.Water != null)
            {
                GameStateResult waterResult = _initializers.Water.NotifyGameFlowChanged(next);
                if (!waterResult.Succeeded)
                {
                    return GameStateResult.Failure(
                        GameStateFailureCode.WaterAdapterFailed,
                        "Water Game Flow transition failed: " + waterResult.Message);
                }
            }

            if (next == GameFlow.Pause)
                PublishToolState(ToolState.Normal, null);

            PublishFlow(next);
            return GameStateResult.Success(true);
        }

        private ScenarioInitializationResult FailedInitialization(
            string scenarioId,
            GameStateFailureCode failureCode,
            string message,
            string failedInitializer,
            List<IDevScenarioInitializer> attemptedInitializers)
        {
            List<string> teardownErrors = TeardownInitializers(attemptedInitializers);
            _scenarioActive = false;
            _time = null;
            _scenarioId = null;
            _initializedScenarioSystems.Clear();
            _preparationWindowState = PreparationWindowState.Closed;
            PublishToolState(ToolState.Normal, null);
            PublishPhase(GamePhase.Preparation);

            if (_gameFlow == GameFlow.Loading)
            {
                GameStateResult campaignResult = TryChangeFlow(GameFlow.CampaignSelect);
                if (!campaignResult.Succeeded)
                {
                    teardownErrors.Add("Water notification during recovery failed: " + campaignResult.Message);
                    PublishFlow(GameFlow.CampaignSelect);
                }
            }

            ScenarioInitializationResult result = ScenarioInitializationResult.Failure(
                failureCode,
                message,
                failedInitializer,
                teardownErrors);
            OnScenarioInitializationFailed?.Invoke(new ScenarioInitializationFailedEventArgs(
                scenarioId,
                result,
                GetSnapshot()));
            return result;
        }

        private List<string> TeardownInitializers(
            IList<IDevScenarioInitializer> initializers)
        {
            Dev_ScenarioInitializationContext context = _scenarioContext;
            if (context != null)
            {
                context.IsInitializing = false;
                context.IsTearingDown = true;
            }

            List<string> errors = new List<string>();
            try
            {
                for (int i = initializers.Count - 1; i >= 0; i--)
                {
                    IDevScenarioInitializer initializer = initializers[i];
                    GameStateResult result = initializer.Teardown();
                    if (!result.Succeeded)
                    {
                        errors.Add(initializer.Name + " teardown failed: " + result.Message);
                    }
                }
            }
            finally
            {
                if (context != null)
                    context.IsTearingDown = false;
            }

            _scenarioContext = null;
            return errors;
        }

        private void ResetTransientScenarioState()
        {
            PublishToolState(ToolState.Normal, null);
            PublishPhase(GamePhase.Preparation);
            _scenarioActive = false;
            _time = null;
            _preparationWindowState = PreparationWindowState.Closed;
            _scenarioId = null;
        }

        private void PublishToolState(ToolState next, string nextActiveToolId)
        {
            if (_toolState == next && _activeToolId == nextActiveToolId)
                return;

            ToolState previous = _toolState;
            string previousActiveToolId = _activeToolId;
            _toolState = next;
            _activeToolId = nextActiveToolId;
            OnToolStateChanged?.Invoke(new ToolStateChangedEventArgs(
                previous,
                _toolState,
                previousActiveToolId,
                _activeToolId,
                GetSnapshot()));
        }

        private void PublishFlow(GameFlow next)
        {
            GameFlow previous = _gameFlow;
            _gameFlow = next;
            OnGameFlowChanged?.Invoke(new GameFlowChangedEventArgs(
                previous,
                _gameFlow,
                GetSnapshot()));
        }

        private void PublishPhase(GamePhase next)
        {
            if (_gamePhase == next)
                return;

            GamePhase previous = _gamePhase;
            _gamePhase = next;
            OnGamePhaseChanged?.Invoke(new GamePhaseChangedEventArgs(
                previous,
                _gamePhase,
                GetSnapshot()));
        }

        private GameStateResult FailureForCurrentFlow(GameFlow requestedFlow)
        {
            return GameStateResult.Failure(
                _gameFlow == requestedFlow
                    ? GameStateFailureCode.RedundantRequest
                    : GameStateFailureCode.InvalidTransition,
                _gameFlow == requestedFlow
                    ? "The requested Game Flow is already active."
                    : string.Format(
                        "The operation requires {0}, but the current Game Flow is {1}.",
                        requestedFlow,
                        _gameFlow));
        }

        private static bool IsLegalFlowTransition(GameFlow current, GameFlow next)
        {
            if (current == next)
                return false;

            switch (current)
            {
                case GameFlow.MainMenu:
                    return next == GameFlow.CampaignSelect;
                case GameFlow.CampaignSelect:
                    return next == GameFlow.Loading;
                case GameFlow.Loading:
                    return next == GameFlow.Gameplay || next == GameFlow.CampaignSelect;
                case GameFlow.Gameplay:
                    return next == GameFlow.Pause;
                case GameFlow.Pause:
                    return next == GameFlow.Gameplay;
                default:
                    return false;
            }
        }
    }
}
