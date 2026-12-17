using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class AlertsController : MonoBehaviour
{
    private const string HighRiskZonesLabelName = "high_risk_zones_alert_label";
    private const string BarrierUnitsLabelName = "barrier_units_alert_label";
    private const string TimeBeforeFloodLabelName = "time_before_flood_alert_label";

    [Header("References")]
    [SerializeField] private UIDocument alertsUIDocument;
    [SerializeField] private ZoneBaselineRiskController baselineRiskController;

    [Header("Alert Values")]
    [SerializeField] private int barrierUnitsAvailable = 8;
    [SerializeField] private int turnsBeforeFlood = 3;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private Label _highRiskZonesLabel;
    private Label _barrierUnitsLabel;
    private Label _timeBeforeFloodLabel;
    private Coroutine _bindRoutine;

    private void Awake()
    {
        if (alertsUIDocument == null)
            alertsUIDocument = GetComponent<UIDocument>();

        if (baselineRiskController == null)
            baselineRiskController = FindFirstObjectByType<ZoneBaselineRiskController>();
    }

    private void OnEnable()
    {
        BindMissingLabels();

        if (!AreAllLabelsBound() && _bindRoutine == null)
            _bindRoutine = StartCoroutine(BindUIWhenReady());

        if (baselineRiskController != null)
            baselineRiskController.BaselineRiskCalculated += OnBaselineRiskCalculated;

        RefreshAlerts();
    }

    private void OnDisable()
    {
        if (baselineRiskController != null)
            baselineRiskController.BaselineRiskCalculated -= OnBaselineRiskCalculated;

        if (_bindRoutine != null)
        {
            StopCoroutine(_bindRoutine);
            _bindRoutine = null;
        }

        _highRiskZonesLabel = null;
        _barrierUnitsLabel = null;
        _timeBeforeFloodLabel = null;
    }

    public void RefreshAlerts()
    {
        SetAlertText(_highRiskZonesLabel, BuildHighRiskZonesText(GetRiskResults()));
        SetAlertText(_barrierUnitsLabel, $"Barrier units available: {Mathf.Max(0, barrierUnitsAvailable)}");
        SetAlertText(_timeBeforeFloodLabel, BuildTurnsText(Mathf.Max(0, turnsBeforeFlood)));

        if (debugLogs)
            Debug.Log("[AlertsController] Refreshed strategy-phase alerts.");
    }

    public void SetBarrierUnitsAvailable(int available)
    {
        barrierUnitsAvailable = Mathf.Max(0, available);
        RefreshAlerts();
    }

    public void SetTurnsBeforeFlood(int turns)
    {
        turnsBeforeFlood = Mathf.Max(0, turns);
        RefreshAlerts();
    }

    private IEnumerator BindUIWhenReady()
    {
        const int maxFramesToWait = 30;
        int waitedFrames = 0;

        while (!AreAllLabelsBound() && waitedFrames < maxFramesToWait)
        {
            BindMissingLabels();
            waitedFrames++;
            yield return null;
        }

        BindMissingLabels();
        LogMissingLabels();

        _bindRoutine = null;
    }

    private void BindMissingLabels()
    {
        if (alertsUIDocument == null)
            return;

        VisualElement root = alertsUIDocument.rootVisualElement;

        if (root == null)
            return;

        bool boundAnyLabel = false;

        if (_highRiskZonesLabel == null)
        {
            _highRiskZonesLabel = root.Q<Label>(HighRiskZonesLabelName);
            boundAnyLabel |= _highRiskZonesLabel != null;
        }

        if (_barrierUnitsLabel == null)
        {
            _barrierUnitsLabel = root.Q<Label>(BarrierUnitsLabelName);
            boundAnyLabel |= _barrierUnitsLabel != null;
        }

        if (_timeBeforeFloodLabel == null)
        {
            _timeBeforeFloodLabel = root.Q<Label>(TimeBeforeFloodLabelName);
            boundAnyLabel |= _timeBeforeFloodLabel != null;
        }

        if (boundAnyLabel)
            RefreshAlerts();
    }

    private bool AreAllLabelsBound()
    {
        return _highRiskZonesLabel != null &&
               _barrierUnitsLabel != null &&
               _timeBeforeFloodLabel != null;
    }

    private void LogMissingLabels()
    {
        if (_highRiskZonesLabel == null)
            Debug.LogWarning($"[AlertsController] Could not find Label named '{HighRiskZonesLabelName}'.");

        if (_barrierUnitsLabel == null)
            Debug.LogWarning($"[AlertsController] Could not find Label named '{BarrierUnitsLabelName}'.");

        if (_timeBeforeFloodLabel == null)
            Debug.LogWarning($"[AlertsController] Could not find Label named '{TimeBeforeFloodLabelName}'.");
    }

    private IReadOnlyList<ZoneBaselineRiskData> GetRiskResults()
    {
        if (baselineRiskController == null)
            return null;

        return baselineRiskController.TryGetCompletedBaselineRiskResults(out IReadOnlyList<ZoneBaselineRiskData> results)
            ? results
            : null;
    }

    private string BuildHighRiskZonesText(IReadOnlyList<ZoneBaselineRiskData> riskResults)
    {
        if (riskResults == null)
            return "High-risk zones pending assessment";

        int highRiskCount = 0;

        for (int i = 0; i < riskResults.Count; i++)
        {
            if (riskResults[i].riskLevel == RiskLevel.High || riskResults[i].riskLevel == RiskLevel.Critical)
                highRiskCount++;
        }

        return $"{highRiskCount} high-risk {(highRiskCount == 1 ? "zone" : "zones")} identified";
    }

    private string BuildTurnsText(int turns)
    {
        string suffix = turns == 1 ? "turn" : "turns";
        return $"Time before flood: {turns} {suffix}";
    }

    private void SetAlertText(Label label, string value)
    {
        if (label != null)
            label.text = value;
    }

    private void OnBaselineRiskCalculated()
    {
        RefreshAlerts();
    }
}
