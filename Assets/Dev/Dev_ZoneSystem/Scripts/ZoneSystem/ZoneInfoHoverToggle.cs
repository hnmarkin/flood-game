using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ZoneInfoHoverToggle : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;

    public bool IsEnabled { get; private set; }
    public event Action<bool> EnabledChanged;

    private void Reset()
    {
        button = GetComponent<Button>();
        label = GetComponentInChildren<TMP_Text>();
    }

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (label == null) label = GetComponentInChildren<TMP_Text>();

        SetEnabled(false);
    }

    private void OnEnable()
    {
        if (button != null && !HasAuthoredToggle())
            button.onClick.AddListener(Toggle);
    }

    private bool HasAuthoredToggle()
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) is HoverTileTooltip &&
                button.onClick.GetPersistentMethodName(i) == nameof(HoverTileTooltip.ToggleZoneInfoFromUI) &&
                button.onClick.GetPersistentListenerState(i) != UnityEngine.Events.UnityEventCallState.Off)
                return true;
        }
        return false;
    }

    private void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(Toggle);
        SetEnabled(false);
    }

    private void Toggle() => SetEnabled(!IsEnabled);

    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        if (label != null)
            label.text = enabled ? "Zone Info:ON" : "Zone Info:OFF";
        EnabledChanged?.Invoke(enabled);
    }
}
