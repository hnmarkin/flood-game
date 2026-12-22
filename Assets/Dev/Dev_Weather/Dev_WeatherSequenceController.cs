using System.Collections;
using UnityEngine;

public class Dev_WeatherSequenceController : MonoBehaviour
{
    public enum WeatherSequenceState
    {
        Clear,
        LightRain,
        HeavyStorm,
    }

    [Header("References")]
    [SerializeField] private ParticleSystem rainfallParticleSystem;
    [SerializeField] private Dev_LightningController lightningController;

    [Header("Rain Settings")]
    [SerializeField, Min(0f)] private float lightRainEmissionMultiplier = 0.25f;
    [SerializeField, Min(0f)] private float lightRainSpeedMultiplier = 0.55f;
    [SerializeField, Min(0f)] private float heavyRainEmissionMultiplier = 1f;
    [SerializeField, Min(0f)] private float heavyRainSpeedMultiplier = 1f;
    [SerializeField, Min(0f)] private float rainTransitionDuration = 2f;
    [SerializeField, Min(0f)] private float lightningDelayAfterHeavyRainBegins = 1f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private Coroutine _rainTransitionRoutine;
    private Coroutine _lightningDelayRoutine;
    private bool _capturedRainDefaults;
    private float _authoredRateOverTimeMultiplier;
    private float _authoredRateOverDistanceMultiplier;
    private float _authoredStartSpeedMultiplier;
    private bool _ownsLightning;
    private bool _lightningWasEnabled;
    private bool _lightningWasActive;

    public WeatherSequenceState CurrentState { get; private set; } = WeatherSequenceState.Clear;
    public int OwnedLightningStrikeCount => _ownsLightning && lightningController != null
        ? lightningController.SpawnedStrikeCount : 0;

    private FloodGame.Dev.GameState.IDevGameState _gameState;
    private bool _inspectionAccepted;
    private bool _paused;
    private ParticleSystem _boundRain;

    private void Awake()
    {
        ResolveSceneReferences();
        CaptureRainDefaults();
    }

    private void OnDisable()
    {
        DetachGameState();
        StopRainTransition();
        StopLightningDelay();
        StopLightning();
        if (rainfallParticleSystem != null && _capturedRainDefaults)
        {
            rainfallParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ApplyRainSettings(_authoredRateOverTimeMultiplier, _authoredRateOverDistanceMultiplier, _authoredStartSpeedMultiplier);
        }
        CurrentState = WeatherSequenceState.Clear;
    }

    private void OnEnable()
    {
        if (_gameState == null) return;
        AttachGameState();
        ApplyCommittedState();
    }

    private void OnValidate()
    {
        lightRainEmissionMultiplier = Mathf.Max(0f, lightRainEmissionMultiplier);
        lightRainSpeedMultiplier = Mathf.Max(0f, lightRainSpeedMultiplier);
        heavyRainEmissionMultiplier = Mathf.Max(0f, heavyRainEmissionMultiplier);
        heavyRainSpeedMultiplier = Mathf.Max(0f, heavyRainSpeedMultiplier);
        rainTransitionDuration = Mathf.Max(0f, rainTransitionDuration);
        lightningDelayAfterHeavyRainBegins = Mathf.Max(0f, lightningDelayAfterHeavyRainBegins);
    }

    public void ResolveSceneReferences()
    {
        CaptureRainDefaults();
    }

    public void BindEffects(ParticleSystem dedicatedRainfall, Dev_LightningController dedicatedLightning)
    {
        if (CurrentState != WeatherSequenceState.Clear) ClearWeather();
        rainfallParticleSystem = dedicatedRainfall;
        lightningController = dedicatedLightning;
        _capturedRainDefaults = false;
        CaptureRainDefaults();
    }

    public void BindGameState(FloodGame.Dev.GameState.IDevGameState gameState)
    {
        UnbindGameState();
        _gameState = gameState;
        if (_gameState == null || !isActiveAndEnabled) return;
        AttachGameState();
        ApplyCommittedState();
    }

    private void AttachGameState()
    {
        if (_gameState == null) return;
        _gameState.OnGamePhaseChanged += OnGamePhaseChanged;
        _gameState.OnGameFlowChanged += OnGameFlowChanged;
    }

    private void DetachGameState()
    {
        if (_gameState == null) return;
        _gameState.OnGamePhaseChanged -= OnGamePhaseChanged;
        _gameState.OnGameFlowChanged -= OnGameFlowChanged;
    }

    public void UnbindGameState()
    {
        DetachGameState();
        _gameState = null;
        _inspectionAccepted = false;
        ClearWeather();
    }

    public void AcceptRiskInspection()
    {
        if (_inspectionAccepted || _gameState == null || _gameState.GetGameFlow() != FloodGame.Dev.GameState.GameFlow.Gameplay ||
            _gameState.GetGamePhase() != FloodGame.Dev.GameState.GamePhase.Preparation) return;
        _inspectionAccepted = true;
        BeginLightRain();
    }

    public void SetWeatherPaused(bool paused)
    {
        if (_paused == paused) return;
        _paused = paused;
        if (_ownsLightning && lightningController != null)
            lightningController.SetPaused(paused);
        if (rainfallParticleSystem == null) return;
        if (_paused) rainfallParticleSystem.Pause(true);
        else if (CurrentState != WeatherSequenceState.Clear) rainfallParticleSystem.Play(true);
    }

    private void OnGamePhaseChanged(FloodGame.Dev.GameState.GamePhaseChangedEventArgs _) => ApplyCommittedState();
    private void OnGameFlowChanged(FloodGame.Dev.GameState.GameFlowChangedEventArgs _) => ApplyCommittedState();

    private void ApplyCommittedState()
    {
        if (_gameState == null) return;
        if (_gameState.GetGamePhase() == FloodGame.Dev.GameState.GamePhase.Scoring)
        {
            if (_gameState.GetGameFlow() != FloodGame.Dev.GameState.GameFlow.Gameplay)
                _inspectionAccepted = false;
            SetWeatherPaused(false);
            ClearWeather();
            return;
        }
        bool paused = _gameState.GetGameFlow() == FloodGame.Dev.GameState.GameFlow.Pause;
        SetWeatherPaused(paused);
        if (paused) return;
        if (_gameState.GetGameFlow() != FloodGame.Dev.GameState.GameFlow.Gameplay)
        {
            if (_gameState.GetGameFlow() != FloodGame.Dev.GameState.GameFlow.Gameplay)
                _inspectionAccepted = false;
            ClearWeather();
            return;
        }
        if (_gameState.GetGamePhase() == FloodGame.Dev.GameState.GamePhase.Crisis) BeginHeavyStorm();
        else if (_inspectionAccepted) BeginLightRain();
        else ClearWeather();
    }

    public void ClearWeather()
    {
        ResolveSceneReferences();
        CaptureRainDefaults();
        StopRainTransition();
        StopLightningDelay();
        StopLightning();

        if (rainfallParticleSystem != null && _capturedRainDefaults)
        {
            rainfallParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ApplyRainSettings(_authoredRateOverTimeMultiplier, _authoredRateOverDistanceMultiplier, _authoredStartSpeedMultiplier);
        }

        CurrentState = WeatherSequenceState.Clear;

        if (debugLogs)
            Debug.Log("[WeatherSequenceController] Weather state set to CLEAR.");
    }

    public void BeginLightRain()
    {
        if (CurrentState == WeatherSequenceState.LightRain) return;
        ResolveSceneReferences();
        StopLightningDelay();
        StopLightning();
        CaptureRainDefaults();
        BeginRainState(
            WeatherSequenceState.LightRain,
            _authoredRateOverTimeMultiplier * lightRainEmissionMultiplier,
            _authoredRateOverDistanceMultiplier * lightRainEmissionMultiplier,
            _authoredStartSpeedMultiplier * lightRainSpeedMultiplier);
    }

    public void BeginHeavyStorm()
    {
        if (CurrentState == WeatherSequenceState.HeavyStorm) return;
        ResolveSceneReferences();
        CaptureRainDefaults();
        StopLightningDelay();
        if (!BeginRainState(
            WeatherSequenceState.HeavyStorm,
            _authoredRateOverTimeMultiplier * heavyRainEmissionMultiplier,
            _authoredRateOverDistanceMultiplier * heavyRainEmissionMultiplier,
            _authoredStartSpeedMultiplier * heavyRainSpeedMultiplier))
            return;

        _lightningDelayRoutine = StartCoroutine(StartLightningAfterDelayRoutine());
    }

    private bool BeginRainState(WeatherSequenceState state, float targetRateOverTime, float targetRateOverDistance, float targetStartSpeed)
    {
        CaptureRainDefaults();

        if (!isActiveAndEnabled || rainfallParticleSystem == null)
        {
            Debug.LogWarning($"[WeatherSequenceController] Cannot enter {state}: assign the dedicated rainfall ParticleSystem.", this);
            return false;
        }

        if (!rainfallParticleSystem.gameObject.activeSelf)
            rainfallParticleSystem.gameObject.SetActive(true);

        if (CurrentState == WeatherSequenceState.Clear)
            ApplyRainSettings(0f, 0f, _authoredStartSpeedMultiplier);

        ParticleSystem.EmissionModule emission = rainfallParticleSystem.emission;
        emission.enabled = true;

        if (!rainfallParticleSystem.isPlaying)
            rainfallParticleSystem.Play(true);

        StopRainTransition();
        if (CurrentState == state) return true;
        _rainTransitionRoutine = StartCoroutine(TransitionRainRoutine(targetRateOverTime, targetRateOverDistance, targetStartSpeed));
        CurrentState = state;

        if (debugLogs)
            Debug.Log($"[WeatherSequenceController] Weather state set to {state}.");
        return true;
    }

    private IEnumerator TransitionRainRoutine(float targetRateOverTime, float targetRateOverDistance, float targetStartSpeed)
    {
        ParticleSystem.EmissionModule emission = rainfallParticleSystem.emission;
        ParticleSystem.MainModule main = rainfallParticleSystem.main;

        float startRateOverTime = emission.rateOverTimeMultiplier;
        float startRateOverDistance = emission.rateOverDistanceMultiplier;
        float startSpeed = main.startSpeedMultiplier;

        if (rainTransitionDuration <= 0f)
        {
            ApplyRainSettings(targetRateOverTime, targetRateOverDistance, targetStartSpeed);
            _rainTransitionRoutine = null;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < rainTransitionDuration)
        {
            if (_paused) { yield return null; continue; }
            float t = Mathf.Clamp01(elapsed / rainTransitionDuration);
            ApplyRainSettings(
                Mathf.Lerp(startRateOverTime, targetRateOverTime, t),
                Mathf.Lerp(startRateOverDistance, targetRateOverDistance, t),
                Mathf.Lerp(startSpeed, targetStartSpeed, t));

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        ApplyRainSettings(targetRateOverTime, targetRateOverDistance, targetStartSpeed);
        _rainTransitionRoutine = null;
    }

    private IEnumerator StartLightningAfterDelayRoutine()
    {
        float elapsed = 0f;
        while (elapsed < lightningDelayAfterHeavyRainBegins)
        {
            if (!_paused) elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        _lightningDelayRoutine = null;

        if (CurrentState != WeatherSequenceState.HeavyStorm)
            yield break;

        StartLightning();
    }

    private void ApplyRainSettings(float rateOverTimeMultiplier, float rateOverDistanceMultiplier, float startSpeedMultiplier)
    {
        if (rainfallParticleSystem == null)
            return;

        ParticleSystem.EmissionModule emission = rainfallParticleSystem.emission;
        ParticleSystem.MainModule main = rainfallParticleSystem.main;

        emission.rateOverTimeMultiplier = Mathf.Max(0f, rateOverTimeMultiplier);
        emission.rateOverDistanceMultiplier = Mathf.Max(0f, rateOverDistanceMultiplier);
        main.startSpeedMultiplier = Mathf.Max(0f, startSpeedMultiplier);
    }

    private void CaptureRainDefaults()
    {
        if (_capturedRainDefaults)
        {
            if (_boundRain == rainfallParticleSystem) return;
            _capturedRainDefaults = false;
        }

        if (rainfallParticleSystem == null)
            return;

        ParticleSystem.EmissionModule emission = rainfallParticleSystem.emission;
        ParticleSystem.MainModule main = rainfallParticleSystem.main;

        _authoredRateOverTimeMultiplier = emission.rateOverTimeMultiplier;
        _authoredRateOverDistanceMultiplier = emission.rateOverDistanceMultiplier;
        _authoredStartSpeedMultiplier = main.startSpeedMultiplier;
        _boundRain = rainfallParticleSystem;
        _capturedRainDefaults = true;
    }

    private void StopLightning()
    {
        if (lightningController == null || !_ownsLightning)
            return;

        lightningController.StopLightningSequence();
        lightningController.SetPaused(false);
        lightningController.enabled = _lightningWasEnabled;
        lightningController.gameObject.SetActive(_lightningWasActive);
        _ownsLightning = false;
    }

    private void StartLightning()
    {
        if (lightningController == null)
        {
            Debug.LogWarning("[WeatherSequenceController] Cannot start lightning because LightningController was not found.");
            return;
        }

        _lightningWasActive = lightningController.gameObject.activeSelf;
        _lightningWasEnabled = lightningController.enabled;
        if (!_lightningWasActive)
            lightningController.gameObject.SetActive(true);

        lightningController.enabled = true;

        bool alreadyRunning = lightningController.IsSequenceRunning;
        if (!alreadyRunning)
        {
            lightningController.StartLightningSequence();
            _ownsLightning = lightningController.IsSequenceRunning;
            if (_ownsLightning) lightningController.SetPaused(_paused);
            else
            {
                lightningController.enabled = _lightningWasEnabled;
                lightningController.gameObject.SetActive(_lightningWasActive);
            }
        }
    }

    private void StopRainTransition()
    {
        if (_rainTransitionRoutine == null)
            return;

        StopCoroutine(_rainTransitionRoutine);
        _rainTransitionRoutine = null;
    }

    private void StopLightningDelay()
    {
        if (_lightningDelayRoutine == null)
            return;

        StopCoroutine(_lightningDelayRoutine);
        _lightningDelayRoutine = null;
    }

}
