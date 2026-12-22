using System;
using System.Collections;
using FloodGame.Dev.GameState;
using FloodGame.Dev.InputSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class Dev_RuntimeIntegrationTests
{
    private const string EntryScene = "Assets/Dev/Dev_RuntimeIntegration/Dev_RuntimeEntry.unity";

    private System.Collections.Generic.List<Object> temporaryAssets;
    private InputSettings originalInputSettings;
    private InputSettings testInputSettings;
    private Mouse syntheticMouse;

    [UnityTest]
    public IEnumerator ExplicitWeatherBindingTransitionsAndRestoresAuthoredRainValues()
    {
        var root = new GameObject("Weather test root");
        var rainObject = new GameObject("Dedicated rain emitter");
        rainObject.transform.SetParent(root.transform);
        ParticleSystem rain = rainObject.AddComponent<ParticleSystem>();
        var weather = root.AddComponent<Dev_WeatherSequenceController>();
        var lightning = root.AddComponent<Dev_LightningController>();
        var serializedWeather = new SerializedObject(weather);
        serializedWeather.FindProperty("rainTransitionDuration").floatValue = 0f;
        serializedWeather.FindProperty("lightningDelayAfterHeavyRainBegins").floatValue = 0f;
        serializedWeather.ApplyModifiedPropertiesWithoutUndo();

        ParticleSystem.EmissionModule emission = rain.emission;
        emission.rateOverTimeMultiplier = 17f;
        emission.rateOverDistanceMultiplier = 3f;
        rain.main.startSpeedMultiplier = 4f;
        weather.BindEffects(rain, lightning);
        weather.BeginLightRain();
        yield return null;

        Assert.That(weather.CurrentState, Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.LightRain));
        Assert.That(emission.rateOverTimeMultiplier, Is.EqualTo(4.25f).Within(0.01f));
        weather.ClearWeather();
        Assert.That(emission.rateOverTimeMultiplier, Is.EqualTo(17f));
        Assert.That(emission.rateOverDistanceMultiplier, Is.EqualTo(3f));
        Assert.That(rain.main.startSpeedMultiplier, Is.EqualTo(4f));
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest]
    public IEnumerator HeavyStormWithoutPlayableLightningKeepsRainActive()
    {
        var root = new GameObject("Weather missing lightning fixture");
        var rain = root.AddComponent<ParticleSystem>();
        var weather = root.AddComponent<Dev_WeatherSequenceController>();
        var serializedWeather = new SerializedObject(weather);
        serializedWeather.FindProperty("rainTransitionDuration").floatValue = 0f;
        serializedWeather.FindProperty("lightningDelayAfterHeavyRainBegins").floatValue = 0f;
        serializedWeather.ApplyModifiedPropertiesWithoutUndo();
        weather.BindEffects(rain, null);

        LogAssert.Expect(LogType.Warning,
            "[WeatherSequenceController] Cannot start lightning because LightningController was not found.");
        weather.BeginHeavyStorm();
        yield return null;

        Assert.That(weather.CurrentState, Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.HeavyStorm));
        Assert.That(rain.isPlaying, Is.True);
        weather.ClearWeather();
        Assert.That(rain.isPlaying, Is.False);
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest]
    public IEnumerator MissingRainRejectsHeavyStormWithoutArmingLightning()
    {
        var root = new GameObject("Weather missing rain fixture");
        var strikePrefab = new GameObject("Unarmed lightning strike");
        var lightning = root.AddComponent<Dev_LightningController>();
        lightning.ConfigureWeatherStrikes(strikePrefab);
        var weather = root.AddComponent<Dev_WeatherSequenceController>();
        weather.BindEffects(null, lightning);

        LogAssert.Expect(LogType.Warning,
            "[WeatherSequenceController] Cannot enter HeavyStorm: assign the dedicated rainfall ParticleSystem.");
        weather.BeginHeavyStorm();
        yield return null;

        Assert.That(weather.CurrentState, Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.Clear));
        Assert.That(lightning.IsSequenceRunning, Is.False);
        Object.Destroy(root);
        Object.Destroy(strikePrefab);
        yield return null;
    }

    [UnityTest]
    public IEnumerator PauseHoldsRainBlendUntilResume()
    {
        var root = new GameObject("Weather paused blend fixture");
        var rain = root.AddComponent<ParticleSystem>();
        rain.main.playOnAwake = false;
        rain.emission.rateOverTimeMultiplier = 20f;
        var weather = root.AddComponent<Dev_WeatherSequenceController>();
        var serializedWeather = new SerializedObject(weather);
        serializedWeather.FindProperty("rainTransitionDuration").floatValue = 0.2f;
        serializedWeather.ApplyModifiedPropertiesWithoutUndo();
        weather.BindEffects(rain, null);

        weather.BeginLightRain();
        Assert.That(rain.emission.rateOverTimeMultiplier, Is.Zero,
            "A transition out of Clear should ramp in from zero emission.");
        weather.SetWeatherPaused(true);
        float pausedEmission = rain.emission.rateOverTimeMultiplier;
        for (int frame = 0; frame < 5; frame++) yield return null;
        Assert.That(rain.emission.rateOverTimeMultiplier, Is.EqualTo(pausedEmission));

        weather.SetWeatherPaused(false);
        for (int frame = 0; frame < 20 && rain.emission.rateOverTimeMultiplier > 5f; frame++)
            yield return null;
        Assert.That(rain.emission.rateOverTimeMultiplier, Is.EqualTo(5f).Within(0.01f));
        weather.ClearWeather();
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest]
    public IEnumerator HeavyStormOwnsAndCleansItsLightningStrikes()
    {
        var root = new GameObject("Weather strike ownership fixture");
        var strikePrefab = new GameObject("Test owned lightning strike");
        var independentRoot = new GameObject("Independent lightning fixture");
        var independentPrefab = new GameObject("Independent lightning strike");
        temporaryAssets ??= new System.Collections.Generic.List<Object>();
        temporaryAssets.Add(strikePrefab);
        temporaryAssets.Add(independentPrefab);
        var rain = new GameObject("Owned rain emitter", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
        rain.transform.SetParent(root.transform);
        var unrelatedRain = new GameObject("Unrelated rain emitter", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
        unrelatedRain.transform.SetParent(root.transform);
        unrelatedRain.Play();
        var independentLightning = independentRoot.AddComponent<Dev_LightningController>();
        independentLightning.ConfigureWeatherStrikes(independentPrefab);
        independentLightning.StartLightningSequence();
        var lightning = root.AddComponent<Dev_LightningController>();
        lightning.ConfigureWeatherStrikes(strikePrefab);
        var weather = root.AddComponent<Dev_WeatherSequenceController>();
        var serializedWeather = new SerializedObject(weather);
        serializedWeather.FindProperty("rainTransitionDuration").floatValue = 0f;
        serializedWeather.FindProperty("lightningDelayAfterHeavyRainBegins").floatValue = 0f;
        serializedWeather.ApplyModifiedPropertiesWithoutUndo();
        weather.BindEffects(rain, lightning);

        weather.BeginHeavyStorm();
        yield return null;
        Assert.That(GameObject.Find("Test owned lightning strike(Clone)"), Is.Not.Null);
        weather.SetWeatherPaused(true);
        yield return null;
        weather.SetWeatherPaused(false);
        weather.ClearWeather();
        yield return null;
        Assert.That(GameObject.Find("Test owned lightning strike(Clone)"), Is.Null);
        Assert.That(unrelatedRain.isPlaying, Is.True);
        Assert.That(independentLightning.IsSequenceRunning, Is.True);
        Assert.That(GameObject.Find("Independent lightning strike(Clone)"), Is.Not.Null);

        Object.Destroy(root);
        Object.Destroy(independentRoot);
        Object.Destroy(strikePrefab);
        Object.Destroy(independentPrefab);
        yield return null;
    }

    [UnityTest]
    public IEnumerator EntryUiRunsWaterShelterAndRestartWithoutStaleState()
    {
        yield return new EnterPlayMode();
        yield return ExerciseEntryUiRunsWaterShelterAndRestartWithoutStaleState();
    }

    private IEnumerator ExerciseEntryUiRunsWaterShelterAndRestartWithoutStaleState()
    {
        ResetCleanupState();
        yield return LoadEntryScene();

        Dev_RuntimeHost host = Object.FindFirstObjectByType<Dev_RuntimeHost>();
        Dev_RuntimeHud hud = Object.FindFirstObjectByType<Dev_RuntimeHud>();
        Assert.That(host, Is.Not.Null);
        Assert.That(hud, Is.Not.Null);
        Assert.That(host.Scenario, Is.Not.Null);

        int initializedCount = 0;
        void RecordInitialized(ScenarioInitializedEventArgs _) => initializedCount++;
        host.GameState.OnScenarioInitialized += RecordInitialized;

        try
        {
            Click(hud.EnterCampaignSelectButton);
            Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
            yield return null;
            Click(hud.StartScenarioButton);
            yield return WaitForGameplay(host);
            yield return null;

            AssertRuntimeMapReady(host, hud);
            Assert.That(host.Weather, Is.Not.Null);
            Assert.That(host.Weather.CurrentState,
                Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.Clear));
            host.NotifyRiskInspectionAccepted();
            Assert.That(host.Weather.CurrentState,
                Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.LightRain));
            host.NotifyRiskInspectionAccepted();
            Assert.That(host.Weather.CurrentState,
                Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.LightRain),
                "A repeated accepted inspection must not restart the rain blend.");
            Assert.That(initializedCount, Is.EqualTo(1));
            Dev_RuntimeMap firstMap = host.MountedMap;
            Dev_MapInputController firstInput = firstMap.MapInput;
            int startingMoney = host.Resources.GetResourceAmount(Dev_ResourceKey.Money);
            float startingPacing = host.Modifiers.GetModifierValue(Dev_ModifierKey.EventPacing);
            int waterSteps = 0;
            int preliminaryRuns = 0;
            void RecordWaterStep(WaterStepSummary _) => waterSteps++;
            void RecordPreliminaryFlooding() => preliminaryRuns++;
            firstMap.Water.OnWaterSimulationStepped += RecordWaterStep;
            firstMap.WaterLifecycle.OnPreliminaryFloodingApplied += RecordPreliminaryFlooding;

            try
            {
                Assert.That(host.TryApplyDrill().Succeeded, Is.True);
                Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney - 20));
                Assert.That(host.Modifiers.GetModifierValue(Dev_ModifierKey.EventPacing),
                    Is.EqualTo(startingPacing * 1.25f).Within(0.0001f));

                Assert.That(host.TryUndoDrill().Succeeded, Is.True);
                Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney));
                Assert.That(host.Modifiers.GetModifierValue(Dev_ModifierKey.EventPacing),
                    Is.EqualTo(startingPacing).Within(0.0001f));

                Assert.That(host.TryApplyDrill().Succeeded, Is.True);
                Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney - 20));

                Assert.That(host.TryAdvancePreparation().Succeeded, Is.True);
                Assert.That(host.CanUndoDrill(), Is.False,
                    "The previous decision window must close the applied drill transaction.");
                Assert.That(host.TryUndoDrill().Succeeded, Is.False);
                Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney - 20));
                Assert.That(host.Modifiers.GetModifierValue(Dev_ModifierKey.EventPacing),
                    Is.EqualTo(startingPacing * 1.25f).Within(0.0001f));
                Assert.That(firstMap.WaterLifecycle.HasAppliedPreliminaryFlooding, Is.False);

                Assert.That(host.TryAdvancePreparation().Succeeded, Is.True);
                Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney - 10),
                    "The scheduled turn-two grant should apply once after the retained drill cost.");
                Assert.That(firstMap.WaterLifecycle.HasAppliedPreliminaryFlooding, Is.True);
                Assert.That(preliminaryRuns, Is.EqualTo(1));

                Assert.That(host.TryAdvancePreparation().Succeeded, Is.True);
                Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney - 10));
                Assert.That(preliminaryRuns, Is.EqualTo(1),
                    "The turn-two grant and preliminary flooding must not run again on turn three.");

                Assert.That(host.GameState.GetGamePhase(), Is.EqualTo(GamePhase.Crisis));
                Assert.That(host.Weather.CurrentState,
                    Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.HeavyStorm));
                Assert.That(firstMap.Water.ActiveProfileStage, Is.EqualTo(WaterProfileStage.Crisis));
                Assert.That(firstMap.Water.IsSimulationRunning, Is.False,
                    "Water must wait for the crisis announcement acknowledgement.");
                int stepsBeforeAcknowledgement = waterSteps;
                yield return null;

                double awaitingAcknowledgementTime = host.GameState.GetCrisisTime().Value.ElapsedHours;
                for (int frame = 0; frame < 5; frame++)
                    yield return null;
                Assert.That(host.GameState.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(awaitingAcknowledgementTime));
                Assert.That(waterSteps, Is.EqualTo(stepsBeforeAcknowledgement),
                    "Water and the Crisis clock must stay still while awaiting acknowledgement.");

                Button acknowledgeButton = hud.AcknowledgeCrisisButton;
                RectTransform buttonRect = (RectTransform)acknowledgeButton.transform;
                Assert.That(buttonRect.rect.size, Is.EqualTo(new Vector2(260f, 46f)));
                Vector2 clickPosition = RectTransformUtility.WorldToScreenPoint(null,
                    buttonRect.TransformPoint(new Vector3(buttonRect.rect.xMax - 12f, 0f, 0f)));
                var pointer = new PointerEventData(EventSystem.current) { position = clickPosition };
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                Assert.That(hits, Is.Not.Empty);
                Assert.That(hits[0].gameObject, Is.SameAs(acknowledgeButton.gameObject),
                    "The visible edge of Acknowledge Crisis should receive the click.");
                Click(acknowledgeButton);
                Assert.That(firstMap.Water.IsSimulationRunning, Is.True);
                yield return WaitUntil(
                    () => host.GameState.GetCrisisTime().Value.ElapsedHours > awaitingAcknowledgementTime &&
                          waterSteps > stepsBeforeAcknowledgement,
                    "acknowledged Crisis did not advance both the clock and Water on Play Mode frames");
                yield return WaitUntil(() => host.Weather.OwnedLightningStrikeCount > 0,
                    "HeavyStorm did not start its explicitly bound lightning sequence", 5f);

                Click(hud.PauseButton);
                Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.Pause));
                Assert.That(host.Weather.CurrentState,
                    Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.HeavyStorm));
                Assert.That(firstMap.Water.IsSimulationRunning, Is.False);
                int pausedLightningStrikes = host.Weather.OwnedLightningStrikeCount;
                double pausedClock = host.GameState.GetCrisisTime().Value.ElapsedHours;
                int pausedWaterSteps = waterSteps;
                for (int frame = 0; frame < 5; frame++)
                    yield return null;
                Assert.That(host.GameState.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(pausedClock));
                Assert.That(waterSteps, Is.EqualTo(pausedWaterSteps));
                Assert.That(host.Weather.OwnedLightningStrikeCount, Is.EqualTo(pausedLightningStrikes));

                Click(hud.ResumeButton);
                Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
                Assert.That(firstMap.Water.IsSimulationRunning, Is.True);
                yield return WaitUntil(
                    () => host.GameState.GetCrisisTime().Value.ElapsedHours > pausedClock && waterSteps > pausedWaterSteps,
                    "resumed Crisis did not advance both the clock and Water");

                Assert.That(host.GameState.TryAdvanceCrisisTime(100f).Succeeded, Is.True,
                    "The public deterministic time seam should complete the remaining Crisis duration.");
                Assert.That(host.GameState.GetGamePhase(), Is.EqualTo(GamePhase.Scoring));
                Assert.That(host.Weather.CurrentState,
                    Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.Clear));
                Assert.That(host.Weather.OwnedLightningStrikeCount, Is.Zero,
                    "Scoring must remove lightning instances owned by the weather controller.");
                Assert.That(host.GameState.IsCrisisTimeAdvancing(), Is.False);
                Assert.That(firstMap.Water.IsSimulationRunning, Is.False);
            }
            finally
            {
                firstMap.Water.OnWaterSimulationStepped -= RecordWaterStep;
                firstMap.WaterLifecycle.OnPreliminaryFloodingApplied -= RecordPreliminaryFlooding;
            }

            Assert.That(host.TryEndScenario().Succeeded, Is.True);
            Assert.That(host.Weather.CurrentState,
                Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.Clear));
            Assert.That(host.MountedMap, Is.Null);
            Assert.That(firstInput.IsMapInputEnabled(), Is.False);
            Assert.Throws<ObjectDisposedException>(() => firstInput.Enable());

            yield return null;
            Click(hud.EnterCampaignSelectButton);
            yield return WaitUntil(() => host.CanStartScenario && hud.StartScenarioButton.interactable,
                "the scenario did not become ready to restart");
            Click(hud.StartScenarioButton);
            yield return WaitForGameplay(host);

            AssertRuntimeMapReady(host, hud);
            Assert.That(host.Weather.CurrentState,
                Is.EqualTo(Dev_WeatherSequenceController.WeatherSequenceState.Clear),
                "A fresh scenario should start with clear weather.");
            Assert.That(host.MountedMap, Is.Not.SameAs(firstMap));
            Assert.That(host.MountedMap.MapInput, Is.Not.SameAs(firstInput));
            Assert.That(host.Resources.GetResourceAmount(Dev_ResourceKey.Money), Is.EqualTo(startingMoney));
            Assert.That(host.Resources.GetHistory(), Is.Empty,
                "Resource transactions from the completed run must not survive a restart.");
            Assert.That(initializedCount, Is.EqualTo(2));
        }
        finally
        {
            host.GameState.OnScenarioInitialized -= RecordInitialized;
        }
    }

    [UnityTest]
    public IEnumerator LateWaterInitializationFailureRollsBackAndAllowsRetry()
    {
        yield return new EnterPlayMode();
        yield return ExerciseLateWaterInitializationFailureRollsBackAndAllowsRetry();
    }

    private IEnumerator ExerciseLateWaterInitializationFailureRollsBackAndAllowsRetry()
    {
        ResetCleanupState();
        yield return LoadEntryScene();

        Dev_RuntimeHost host = Object.FindFirstObjectByType<Dev_RuntimeHost>();
        Dev_RuntimeHud hud = Object.FindFirstObjectByType<Dev_RuntimeHud>();
        Assert.That(host, Is.Not.Null);
        Assert.That(hud, Is.Not.Null);
        Assert.That(host.Scenario, Is.Not.Null);

        Click(hud.EnterCampaignSelectButton);
        yield return null;

        Dev_RuntimeScenario validScenario = host.Scenario;
        var scenarioAsset = Object.Instantiate(validScenario);
        scenarioAsset.name = "Invalid Water Retry Scenario";
        temporaryAssets.Add(scenarioAsset);

        var scenarioSerialized = new SerializedObject(scenarioAsset);
        var waterProperty = scenarioSerialized.FindProperty("water");
        var sourceWater = waterProperty.objectReferenceValue as ScenarioDef;
        Assert.That(sourceWater, Is.Not.Null);

        var invalidWater = Object.Instantiate(sourceWater);
        invalidWater.name = "Invalid Crisis Profile";
        temporaryAssets.Add(invalidWater);
        var waterSerialized = new SerializedObject(invalidWater);
        SerializedProperty settings = waterSerialized
            .FindProperty("crisisProfile")
            .FindPropertyRelative("simulationSettings");
        Assert.That(settings, Is.Not.Null);
        settings.FindPropertyRelative("dt").floatValue = 0f;
        waterSerialized.ApplyModifiedPropertiesWithoutUndo();

        waterProperty.objectReferenceValue = invalidWater;
        scenarioSerialized.FindProperty("scenarioId").stringValue = "runtime-invalid-water";
        scenarioSerialized.ApplyModifiedPropertiesWithoutUndo();

        LogAssert.Expect(
            LogType.Error,
            "[WaterController] Production configuration rejected Crisis profile: The Crisis water profile is invalid: dx, dy, and dt must be finite positive values.");
        GameStateResult failed = host.TryStartScenario(scenarioAsset);
        Assert.That(failed.Succeeded, Is.False);
        Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.CampaignSelect));
        Assert.That(host.MountedMap, Is.Null);
        Assert.That(host.Modifiers.IsInitialized, Is.False);
        Assert.That(host.Resources.IsInitialized, Is.False);

        yield return WaitUntil(() => host.CanStartScenario, "failed map unload did not finish");
        GameStateResult retried = host.TryStartScenario(validScenario);
        Assert.That(retried.Succeeded, Is.True, retried.Message);
        yield return WaitForGameplay(host);
        yield return null;

        AssertRuntimeMapReady(host, hud);
        Assert.That(host.Resources.IsInitialized, Is.True);
    }

    [UnityTest]
    public IEnumerator ModalPressCannotAcquireLateMapReleaseAndFreshPressPlacesShelter()
    {
        yield return new EnterPlayMode();
        yield return ExerciseModalPressCannotAcquireLateMapReleaseAndFreshPressPlacesShelter();
    }

    private IEnumerator ExerciseModalPressCannotAcquireLateMapReleaseAndFreshPressPlacesShelter()
    {
        ResetCleanupState();
        yield return LoadEntryScene();

        Dev_RuntimeHost host = Object.FindFirstObjectByType<Dev_RuntimeHost>();
        Dev_RuntimeHud hud = Object.FindFirstObjectByType<Dev_RuntimeHud>();
        Assert.That(host, Is.Not.Null);
        Assert.That(hud, Is.Not.Null);

        ConfigureManualMouse();
        Click(hud.EnterCampaignSelectButton);
        yield return null;
        Click(hud.StartScenarioButton);
        yield return WaitForGameplay(host);
        yield return null;
        AssertRuntimeMapReady(host, hud);

        Click(hud.ActivateShelterButton);
        Dev_RuntimeMap map = host.MountedMap;
        ShelterCandidateResult candidate = map.Shelter.GetShelterCandidates()[0];
        Vector2 screenPosition = map.Shelter.MainCamera.WorldToScreenPoint(
            map.Shelter.PlacementTilemap.GetCellCenterWorld(candidate.tileCell));

        // A map press held across Pause is canceled with the old tool state. Its
        // release after Resume cannot become a fresh Shelter placement gesture.
        SendMouse(syntheticMouse, screenPosition, held: true);
        Click(hud.PauseButton);
        yield return null;
        Click(hud.ResumeButton);
        yield return null;
        SendMouse(syntheticMouse, screenPosition);
        Assert.That(map.Shelter.GetAllPlacedShelters(), Is.Empty);
        Click(hud.ActivateShelterButton);

        int placementAttempts = 0;
        void RecordAttempt(Vector3Int _) => placementAttempts++;
        map.Shelter.OnShelterPlacementAttempted += RecordAttempt;
        try
        {
            Vector3Int invalidCell = candidate.tileCell + new Vector3Int(100, 100, 0);
            Vector2 invalidScreen = map.Shelter.MainCamera.WorldToScreenPoint(
                map.Shelter.PlacementTilemap.GetCellCenterWorld(invalidCell));
            SendMouse(syntheticMouse, invalidScreen, held: true);
            SendMouse(syntheticMouse, invalidScreen);
            Assert.That(placementAttempts, Is.EqualTo(1),
                "Invalid map occupancy should still go through Shelter's placement attempt validation.");
            Assert.That(map.Shelter.GetAllPlacedShelters(), Is.Empty);

            placementAttempts = 0;
            Canvas.ForceUpdateCanvases();
            Assert.That(hud.BlocksMapAt(screenPosition), Is.False, "The candidate should be over the map.");
            GameObject modal = CreateModalBlocker(hud);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)modal.transform, screenPosition), Is.True,
                $"The projected candidate at {screenPosition} should be inside the overlay modal.");
            Image modalImage = modal.GetComponent<Image>();
            Assert.That(hud.BlocksMapAt(screenPosition), Is.True,
                $"The modal should block {screenPosition}. Graphic depth: {modalImage.depth}, " +
                $"canvas: {modalImage.canvas.pixelRect}, display: {Display.main.renderingWidth}x{Display.main.renderingHeight}.");

            SendMouse(syntheticMouse, screenPosition, held: true);
            var pointerDown = new PointerEventData(EventSystem.current)
            {
                position = screenPosition,
                button = PointerEventData.InputButton.Left,
            };
            Assert.That(ExecuteEvents.Execute(
                modal,
                pointerDown,
                ExecuteEvents.pointerDownHandler), Is.True,
                "The modal should receive the pointer down before dismissing.");
            Assert.That(modal.activeSelf, Is.False);
            Assert.That(hud.BlocksMapAt(screenPosition), Is.False);

            SendMouse(syntheticMouse, screenPosition);
            Assert.That(placementAttempts, Is.Zero, "A modal press must never reach Shelter placement.");
            Assert.That(map.Shelter.GetAllPlacedShelters(), Is.Empty);

            SendMouse(syntheticMouse, screenPosition, held: true);
            SendMouse(syntheticMouse, screenPosition);
            Assert.That(placementAttempts, Is.EqualTo(1), "A fresh map gesture should attempt placement once.");
        }
        finally
        {
            map.Shelter.OnShelterPlacementAttempted -= RecordAttempt;
        }

        Assert.That(map.Shelter.GetAllPlacedShelters(), Has.Count.EqualTo(1));
        Assert.That(map.Shelter.IsShelterPlacementModeActive, Is.False);
        Assert.That(host.GameState.GetToolState(), Is.EqualTo(ToolState.Normal));
    }

    [UnityTearDown]
    public IEnumerator RestorePlayModeAndTemporaryAssets()
    {
        if (syntheticMouse != null && syntheticMouse.added)
            InputSystem.RemoveDevice(syntheticMouse);

        if (originalInputSettings != null)
            InputSystem.settings = originalInputSettings;

        if (testInputSettings != null)
            Object.Destroy(testInputSettings);
        testInputSettings = null;
        syntheticMouse = null;
        originalInputSettings = null;

        for (int i = 0; temporaryAssets != null && i < temporaryAssets.Count; i++)
        {
            if (temporaryAssets[i] != null)
                Object.Destroy(temporaryAssets[i]);
        }
        temporaryAssets?.Clear();

        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }

    private void ResetCleanupState()
    {
        temporaryAssets = new System.Collections.Generic.List<Object>();
        originalInputSettings = null;
        testInputSettings = null;
        syntheticMouse = null;
    }

    private void ConfigureManualMouse()
    {
        originalInputSettings = InputSystem.settings;
        testInputSettings = Object.Instantiate(originalInputSettings);
        testInputSettings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        testInputSettings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = testInputSettings;
        syntheticMouse = InputSystem.AddDevice<Mouse>();
    }

    private static IEnumerator LoadEntryScene()
    {
        AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(
            EntryScene,
            new LoadSceneParameters(LoadSceneMode.Single));
        Assert.That(load, Is.Not.Null);
        float deadline = Time.realtimeSinceStartup + 30f;
        while ((!load.isDone || SceneManager.GetActiveScene().path != EntryScene) &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.That(load.isDone, Is.True, "Entry scene load did not finish.");
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(EntryScene));
        yield return null;
    }

    private static IEnumerator WaitForGameplay(Dev_RuntimeHost host)
    {
        yield return WaitUntil(
            () => host.GameState.GetGameFlow() == GameFlow.Gameplay,
            "scenario did not reach Gameplay");
    }

    private static IEnumerator WaitUntil(Func<bool> predicate, string failure, float timeoutSeconds = 10f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSeconds;
        while (!predicate() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(predicate(), Is.True, failure);
    }

    private static void AssertRuntimeMapReady(Dev_RuntimeHost host, Dev_RuntimeHud hud)
    {
        Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
        Assert.That(host.MountedMap, Is.Not.Null);
        Assert.That(host.MountedMap.Water, Is.Not.Null);
        Assert.That(host.MountedMap.WaterLifecycle, Is.Not.Null);
        Assert.That(host.MountedMap.Water.IsInitialized, Is.True);
        Assert.That(host.MountedMap.Shelter, Is.Not.Null);
        Assert.That(host.MountedMap.Shelter.GetShelterCandidates(), Has.Count.EqualTo(1));
        Assert.That(host.MountedMap.Shelter.CanEnterShelterPlacementMode(out string reason), Is.True, reason);
        Assert.That(host.MountedMap.MapInput, Is.Not.Null);
        Assert.That(host.MountedMap.MapInput.IsMapInputEnabled(), Is.True);
        Assert.That(hud.ActivateShelterButton.interactable, Is.True);
    }

    private static void Click(Button button)
    {
        Assert.That(button, Is.Not.Null);
        Assert.That(button.interactable, Is.True);
        Assert.That(EventSystem.current, Is.Not.Null);

        var pointer = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left,
        };
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static GameObject CreateModalBlocker(Dev_RuntimeHud hud)
    {
        Canvas canvas = hud.GetComponentInChildren<Canvas>();
        Assert.That(canvas, Is.Not.Null);

        var modal = new GameObject("Test modal", typeof(RectTransform), typeof(Image), typeof(EventTrigger));
        modal.transform.SetParent(canvas.transform, false);
        RectTransform rect = (RectTransform)modal.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = modal.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.4f);
        image.raycastTarget = true;

        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        entry.callback.AddListener(_ => modal.SetActive(false));
        modal.GetComponent<EventTrigger>().triggers.Add(entry);
        return modal;
    }

    private static void SendMouse(Mouse mouse, Vector2 position, bool held = false)
    {
        InputSystem.QueueStateEvent(
            mouse,
            new MouseState { position = position }.WithButton(MouseButton.Left, held));
        InputSystem.Update();
    }
}
