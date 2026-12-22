using System;
using System.Collections.Generic;
using FloodGame.Dev.GameState;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Runtime-only controls and status for the disposable scenario integration scene.</summary>
public sealed class Dev_RuntimeHud : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.035f, 0.075f, 0.12f, 0.96f);
    private static readonly Color ButtonColor = new Color(0.10f, 0.30f, 0.42f, 1f);
    private static readonly Color DisabledColor = new Color(0.10f, 0.15f, 0.19f, 1f);
    private static readonly Color AccentColor = new Color(0.16f, 0.68f, 0.76f, 1f);

    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private Dev_RuntimeHost host;
    private GameObject canvasObject;
    private GameObject crisisModal;
    private Text statusText;
    private Text errorText;
    private Button enterCampaignSelectButton;
    private Button startScenarioButton;
    private Button applyDrillButton;
    private Button undoDrillButton;
    private Button advancePreparationButton;
    private Button retryPreparationButton;
    private Button acknowledgeCrisisButton;
    private Button activateShelterButton;
    private Button zoneInfoButton;
    private Button riskOverlayButton;
    private Text zoneInfoButtonText;
    private Text riskOverlayButtonText;
    private Button pauseButton;
    private Button pauseCrisisButton;
    private Button resumeButton;
    private Button endScenarioButton;
    private bool built;
    private bool dirty = true;
    private bool loading;
    private string errorMessage;

    public Button EnterCampaignSelectButton => enterCampaignSelectButton;
    public Button StartScenarioButton => startScenarioButton;
    public Button ApplyDrillButton => applyDrillButton;
    public Button UndoDrillButton => undoDrillButton;
    public Button AdvancePreparationButton => advancePreparationButton;
    public Button RetryPreparationButton => retryPreparationButton;
    public Button AcknowledgeCrisisButton => acknowledgeCrisisButton;
    public Button ActivateShelterButton => activateShelterButton;
    public Button PauseButton => pauseButton;
    public Button ResumeButton => resumeButton;
    public Button EndScenarioButton => endScenarioButton;
    public Button ZoneInfoButton => zoneInfoButton;
    public Button RiskOverlayButton => riskOverlayButton;

    public void Bind(Dev_RuntimeHost runtimeHost)
    {
        Unsubscribe();
        host = runtimeHost;
        EnsureBuilt();
        Subscribe();
        RefreshNow();
    }

    private void Awake() => EnsureBuilt();

    private void OnEnable()
    {
        Subscribe();
        dirty = true;
    }

    private void OnDisable() => Unsubscribe();

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void LateUpdate()
    {
        if (dirty)
            RefreshNow();
    }

    public bool BlocksMapAt(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        var pointer = new PointerEventData(eventSystem) { position = screenPosition };
        raycastResults.Clear();
        eventSystem.RaycastAll(pointer, raycastResults);
        for (int i = 0; i < raycastResults.Count; i++)
        {
            if (raycastResults[i].module is GraphicRaycaster)
                return true;
        }
        return false;
    }

    public void ShowLoading()
    {
        loading = true;
        dirty = true;
    }

    public void ClearError()
    {
        errorMessage = null;
        loading = false;
        dirty = true;
    }

    public void ShowError(ScenarioInitializationResult result)
    {
        if (result == null)
        {
            ShowError("Scenario initialization failed without a result.");
            return;
        }

        string detail = result.FailedInitializer == null
            ? result.Message
            : result.FailedInitializer + " failed: " + result.Message;
        if (result.TeardownErrors.Count > 0)
            detail += "\nCleanup: " + string.Join("\n", result.TeardownErrors);
        ShowError(result.FailureCode + ": " + detail);
    }

    public void ShowError(string message)
    {
        loading = false;
        errorMessage = string.IsNullOrWhiteSpace(message) ? "The operation failed." : message;
        dirty = true;
    }

    public void RefreshNow()
    {
        if (!built)
            return;

        dirty = false;
        if (host == null || host.GameState == null)
        {
            statusText.text = loading ? "Loading scenario…" : "Runtime host is not ready.";
            errorText.text = errorMessage ?? string.Empty;
            errorText.gameObject.SetActive(!string.IsNullOrEmpty(errorMessage));
            return;
        }

        IDevGameState game = host.GameState;
        GameStateSnapshot snapshot = game.GetSnapshot();
        string scenarioName = host.Scenario == null ? "No scenario assigned" : host.Scenario.DisplayName;
        string status = loading ? "Loading scenario…\n" : string.Empty;
        status += $"{snapshot.GameFlow}  ·  {snapshot.GamePhase}\n{scenarioName}";

        Dev_PreparationTime? preparation = game.GetPreparationTime();
        if (preparation.HasValue)
        {
            Dev_PreparationTime time = preparation.Value;
            status += $"\nTurn {time.CurrentTurn}/{time.TotalTurns}  ·  {time.Date:yyyy-MM-dd}";
        }

        if (game.GetCrisisTime() is Dev_CrisisTime crisis)
            status += $"\nCrisis {crisis.ClockTime:hh\\:mm}";

        status += "\nMoney: " + (host.Resources.TryGetResourceAmount(Dev_ResourceKey.Money, out int money)
            ? money.ToString()
            : "—");
        status += "  ·  Event pacing: " +
            (host.Modifiers.TryGetModifierValue(Dev_ModifierKey.EventPacing, out float pacing)
                ? pacing.ToString("0.##") + "×"
                : "—");
        statusText.text = status;
        errorText.text = errorMessage ?? string.Empty;
        errorText.gameObject.SetActive(!string.IsNullOrEmpty(errorMessage));

        GameFlow flow = snapshot.GameFlow;
        bool inGameplay = flow == GameFlow.Gameplay;
        bool inPause = flow == GameFlow.Pause;
        bool inPreparation = inGameplay && snapshot.GamePhase == GamePhase.Preparation;
        bool awaitingCrisis = game.IsCrisisAwaitingAcknowledgement();
        bool crisisActive = inGameplay && snapshot.GamePhase == GamePhase.Crisis;
        crisisModal.SetActive(awaitingCrisis && inGameplay);

        enterCampaignSelectButton.interactable = flow == GameFlow.MainMenu;
        startScenarioButton.interactable = host.CanStartScenario;
        applyDrillButton.interactable = inPreparation && host.CanApplyDrill();
        undoDrillButton.interactable = inPreparation && host.CanUndoDrill();
        advancePreparationButton.interactable = inPreparation && game.GetOpenPreparationDecisionWindow().HasValue;
        retryPreparationButton.interactable = inPreparation && host.CanRetry;
        activateShelterButton.interactable = inGameplay && !awaitingCrisis &&
            (snapshot.GamePhase == GamePhase.Preparation || crisisActive);
        HoverTileTooltip tooltip = host.MountedMap?.ZoneTooltip;
        BaselineRiskOverlayManager overlay = host.MountedMap?.RiskOverlay;
        zoneInfoButton.interactable = inGameplay && !awaitingCrisis && tooltip != null;
        riskOverlayButton.interactable = inGameplay && !awaitingCrisis && overlay != null;
        zoneInfoButtonText.text = tooltip != null && tooltip.IsInspectionEnabled ? "Zone Info On" : "Zone Info Off";
        riskOverlayButtonText.text = overlay != null && overlay.IsBaselineRiskOverlayVisible
            ? "Hide Risk Overlay"
            : "Show Risk Overlay";
        pauseButton.interactable = inGameplay;
        resumeButton.interactable = inPause;
        endScenarioButton.interactable = inGameplay || inPause;
        acknowledgeCrisisButton.interactable = awaitingCrisis && inGameplay;
        pauseCrisisButton.interactable = awaitingCrisis && inGameplay;
    }

    private void EnsureBuilt()
    {
        if (built)
            return;

        canvasObject = new GameObject("DevRuntimeCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.8f;

        GameObject panel = CreateUiObject("RuntimeControlPanel", canvasObject.transform, typeof(Image));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        SetTopLeft(panelRect, new Vector2(16f, -16f), new Vector2(440f, 650f));
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-16f, -16f);
        panel.GetComponent<Image>().color = PanelColor;

        CreateText("TitleText", panel.transform, "FLOOD GAME  /  DEV PLAY LOOP", 19,
            TextAnchor.MiddleLeft, Color.white, new Vector2(20f, -18f), new Vector2(400f, 30f), true);
        statusText = CreateText("StatusText", panel.transform, string.Empty, 15,
            TextAnchor.UpperLeft, new Color(0.84f, 0.93f, 0.95f), new Vector2(20f, -58f),
            new Vector2(400f, 120f));
        errorText = CreateText("ErrorText", panel.transform, string.Empty, 14,
            TextAnchor.UpperLeft, new Color(1f, 0.73f, 0.58f), new Vector2(20f, -184f),
            new Vector2(400f, 78f));
        errorText.gameObject.SetActive(false);

        enterCampaignSelectButton = CreateButton("EnterCampaignSelectButton", "Campaign Select",
            panel.transform, 0, 0, () => Run(host.TryEnterCampaignSelect()));
        startScenarioButton = CreateButton("StartScenarioButton", "Start Scenario",
            panel.transform, 0, 1, () => host.RequestStartScenario());
        applyDrillButton = CreateButton("ApplyDrillButton", "Apply Drill  (−$20 / ×1.25)",
            panel.transform, 1, 0, () => Run(host.TryApplyDrill()));
        undoDrillButton = CreateButton("UndoDrillButton", "Undo Drill",
            panel.transform, 1, 1, () => Run(host.TryUndoDrill()));
        advancePreparationButton = CreateButton("AdvancePreparationButton", "Advance Turn",
            panel.transform, 2, 0, () => Run(host.TryAdvancePreparation()));
        retryPreparationButton = CreateButton("RetryPreparationButton", "Retry Turn / Crisis",
            panel.transform, 2, 1, () => Run(host.TryRetryPreparation()));
        activateShelterButton = CreateButton("ActivateShelterButton", "Place Shelter",
            panel.transform, 3, 0, () => Run(host.TryActivateShelter()));
        pauseButton = CreateButton("PauseButton", "Pause",
            panel.transform, 3, 1, () => Run(host.TryPause()));
        resumeButton = CreateButton("ResumeButton", "Resume",
            panel.transform, 4, 0, () => Run(host.TryResume()));
        endScenarioButton = CreateButton("EndScenarioButton", "End Scenario",
            panel.transform, 4, 1, () => Run(host.TryEndScenario()));

        zoneInfoButton = CreateButton("ZoneInfoButton", "Zone Info Off", panel.transform, 5, 0, () =>
        {
            host.ToggleZoneInfo();
            RefreshNow();
        });
        zoneInfoButtonText = zoneInfoButton.GetComponentInChildren<Text>();
        riskOverlayButton = CreateButton("RiskOverlayButton", "Show Risk Overlay", panel.transform, 5, 1, () =>
        {
            host.ToggleRiskOverlay();
            RefreshNow();
        });
        riskOverlayButtonText = riskOverlayButton.GetComponentInChildren<Text>();

        BuildCrisisModal(canvasObject.transform);
        built = true;
        dirty = true;
    }

    private void BuildCrisisModal(Transform parent)
    {
        crisisModal = CreateUiObject("CrisisModal", parent, typeof(Image));
        RectTransform overlayRect = crisisModal.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        Image overlay = crisisModal.GetComponent<Image>();
        overlay.color = new Color(0.015f, 0.035f, 0.055f, 0.76f);
        overlay.raycastTarget = true;

        GameObject dialog = CreateUiObject("CrisisDialog", crisisModal.transform, typeof(Image));
        RectTransform dialogRect = dialog.GetComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.anchoredPosition = Vector2.zero;
        dialogRect.sizeDelta = new Vector2(560f, 270f);
        dialog.GetComponent<Image>().color = PanelColor;

        CreateText("CrisisPromptTitle", dialog.transform, "THE FLOOD IS RISING", 28,
            TextAnchor.MiddleCenter, Color.white, new Vector2(30f, -28f), new Vector2(500f, 52f), true);
        CreateText("CrisisPromptText", dialog.transform,
            "Preparation is complete. Acknowledge the crisis to start the live water simulation.",
            17, TextAnchor.MiddleCenter, new Color(0.84f, 0.93f, 0.95f),
            new Vector2(40f, -92f), new Vector2(480f, 72f));
        acknowledgeCrisisButton = CreateButton("AcknowledgeCrisisButton", "Acknowledge Crisis",
            dialog.transform, 0, 0, () => Run(host.GameState.TryAcknowledgeCrisisStart()),
            new Vector2(260f, 46f), new Vector2(90f, -184f), centered: true);
        pauseCrisisButton = CreateButton("PauseCrisisButton", "Pause",
            dialog.transform, 0, 0, () => Run(host.TryPause()),
            new Vector2(120f, 46f), new Vector2(-150f, -184f), centered: true);
        crisisModal.SetActive(false);
    }

    private Button CreateButton(string objectName, string label, Transform parent,
        int row, int column, Action clicked, Vector2? sizeOverride = null,
        Vector2? positionOverride = null, bool centered = false)
    {
        GameObject buttonObject = CreateUiObject(objectName, parent, typeof(Image), typeof(Button));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        Vector2 size = sizeOverride ?? new Vector2(190f, 42f);
        if (centered)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = positionOverride ?? Vector2.zero;
            rect.sizeDelta = size;
        }
        else
        {
            SetTopLeft(rect, new Vector2(20f + column * 198f, -272f - row * 48f), size);
        }
        Image image = buttonObject.GetComponent<Image>();
        image.color = ButtonColor;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = AccentColor;
        colors.selectedColor = AccentColor;
        colors.pressedColor = new Color(0.08f, 0.44f, 0.52f, 1f);
        colors.disabledColor = DisabledColor;
        button.colors = colors;
        button.onClick.AddListener(() => clicked?.Invoke());

        Text buttonText = CreateText(objectName + "Label", buttonObject.transform, label, 14,
            TextAnchor.MiddleCenter, Color.white, Vector2.zero, size - new Vector2(12f, 4f));
        buttonText.raycastTarget = false;
        return button;
    }

    private static Text CreateText(string objectName, Transform parent, string value, int fontSize,
        TextAnchor anchor, Color color, Vector2 topLeft, Vector2 size, bool bold = false)
    {
        GameObject textObject = CreateUiObject(objectName, parent, typeof(Text));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        SetTopLeft(rect, topLeft, size);
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = anchor;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateUiObject(string objectName, Transform parent, params Type[] components)
    {
        GameObject gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        foreach (Type component in components)
            if (component != typeof(RectTransform))
                gameObject.AddComponent(component);
        return gameObject;
    }

    private static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void Subscribe()
    {
        if (!isActiveAndEnabled || host == null || host.GameState == null)
            return;
        IDevGameState game = host.GameState;
        game.OnGameFlowChanged -= OnGameStateChanged;
        game.OnGamePhaseChanged -= OnGameStateChanged;
        game.OnPreparationTurnAdvanced -= OnPreparationTurnAdvanced;
        game.OnCrisisTimeAdvanced -= OnCrisisTimeAdvanced;
        game.OnCrisisPresentationRequested -= OnCrisisPresentationRequested;
        game.OnCrisisStartAcknowledged -= OnCrisisStartAcknowledged;
        game.OnGameFlowChanged += OnGameStateChanged;
        game.OnGamePhaseChanged += OnGameStateChanged;
        game.OnPreparationTurnAdvanced += OnPreparationTurnAdvanced;
        game.OnCrisisTimeAdvanced += OnCrisisTimeAdvanced;
        game.OnCrisisPresentationRequested += OnCrisisPresentationRequested;
        game.OnCrisisStartAcknowledged += OnCrisisStartAcknowledged;
        host.Resources.OnResourceAmountChanged -= OnResourceChanged;
        host.Modifiers.OnModifierValueChanged -= OnModifierChanged;
        host.Resources.OnResourceAmountChanged += OnResourceChanged;
        host.Modifiers.OnModifierValueChanged += OnModifierChanged;
    }

    private void Unsubscribe()
    {
        if (host == null || host.GameState == null)
            return;
        IDevGameState game = host.GameState;
        game.OnGameFlowChanged -= OnGameStateChanged;
        game.OnGamePhaseChanged -= OnGameStateChanged;
        game.OnPreparationTurnAdvanced -= OnPreparationTurnAdvanced;
        game.OnCrisisTimeAdvanced -= OnCrisisTimeAdvanced;
        game.OnCrisisPresentationRequested -= OnCrisisPresentationRequested;
        game.OnCrisisStartAcknowledged -= OnCrisisStartAcknowledged;
        if (host.Resources != null)
            host.Resources.OnResourceAmountChanged -= OnResourceChanged;
        if (host.Modifiers != null)
            host.Modifiers.OnModifierValueChanged -= OnModifierChanged;
    }

    private void OnGameStateChanged(GameFlowChangedEventArgs _) => dirty = true;
    private void OnGameStateChanged(GamePhaseChangedEventArgs _) => dirty = true;
    private void OnPreparationTurnAdvanced(Dev_PreparationTime _) => dirty = true;
    private void OnCrisisTimeAdvanced(Dev_CrisisTimeAdvance _) => dirty = true;
    private void OnResourceChanged(Dev_LedgerValueChange<Dev_ResourceKey, int> _) => dirty = true;
    private void OnModifierChanged(Dev_LedgerValueChange<Dev_ModifierKey, float> _) => dirty = true;

    private void OnCrisisPresentationRequested(CrisisPresentationRequestedEventArgs _)
    {
        dirty = true;
    }

    private void OnCrisisStartAcknowledged(CrisisStartAcknowledgedEventArgs _)
    {
        dirty = true;
    }

    private void Run(GameStateResult result)
    {
        if (!result.Succeeded)
            ShowError(result.Message);
        else
            ClearError();
        dirty = true;
    }

    private void Run(Dev_LedgerResult result)
    {
        if (!result.Succeeded)
            ShowError(result.Message);
        else
            ClearError();
        dirty = true;
    }
}
