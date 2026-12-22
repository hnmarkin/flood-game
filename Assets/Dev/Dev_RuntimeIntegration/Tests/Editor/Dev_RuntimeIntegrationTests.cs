using System;
using System.Collections;
using System.Reflection;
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
using UIToolkit = UnityEngine.UIElements;

public sealed class Dev_RuntimeIntegrationTests
{
    private const string EntryScene = "Assets/Dev/Dev_RuntimeIntegration/Dev_RuntimeEntry.unity";

    private System.Collections.Generic.List<Object> temporaryAssets;
    private InputSettings originalInputSettings;
    private InputSettings testInputSettings;
    private Mouse syntheticMouse;

    [UnityTest]
    public IEnumerator AuthoredZonePresentationFollowsSharedPointerAndClears()
    {
        yield return new EnterPlayMode();
        yield return ExerciseAuthoredZonePresentation();
    }

    private IEnumerator ExerciseAuthoredZonePresentation()
    {
        ResetCleanupState();
        yield return LoadEntryScene();
        ConfigureManualMouse();

        Dev_RuntimeHost host = Object.FindFirstObjectByType<Dev_RuntimeHost>();
        Dev_RuntimeHud hud = Object.FindFirstObjectByType<Dev_RuntimeHud>();
        Assert.That(host, Is.Not.Null);
        Assert.That(hud, Is.Not.Null);
        Click(hud.EnterCampaignSelectButton);
        yield return null;
        Click(hud.StartScenarioButton);
        yield return WaitForGameplay(host);
        yield return null;

        Assert.That(host, Is.Not.Null, "The entry host must survive scenario loading.");
        Dev_RuntimeMap map = host.MountedMap;
        Assert.That(map, Is.Not.Null);
        ZoneController zones = map.GetComponentInChildren<ZoneController>();
        Assert.That(zones, Is.Not.Null);
        BaselineRiskOverlayManager overlay = map.RiskOverlay;
        HoverTileTooltip tooltip = map.ZoneTooltip;
        Assert.That(overlay, Is.Not.Null);
        Assert.That(tooltip, Is.Not.Null);

        Button inspectionButton = hud.ZoneInfoButton;
        Button overlayButton = hud.RiskOverlayButton;
        Click(overlayButton);
        Assert.That(overlay.IsBaselineRiskOverlayVisible, Is.True);
        Assert.That(map.GetComponentsInChildren<TMPro.TextMeshPro>(), Has.Length.EqualTo(zones.ZoneCount));
        Click(overlayButton);
        yield return null;
        Assert.That(overlay.IsBaselineRiskOverlayVisible, Is.False);
        Assert.That(map.GetComponentsInChildren<TMPro.TextMeshPro>(), Is.Empty);

        Vector2 pointer = FindUnblockedZoneScreenPosition(map, zones, hud);
        SendMouse(syntheticMouse, pointer);
        yield return WaitUntil(() => map.GetComponentsInChildren<LineRenderer>().Length > 0,
            "An unblocked shared pointer should show a Zone hover outline.");

        MethodInfo commitTool = typeof(Dev_GameStateController).GetMethod(
            "TrySetToolState", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(commitTool, Is.Not.Null);
        GameStateResult barrierMode = (GameStateResult)commitTool.Invoke(host.GameState, new object[] { ToolState.BarrierPlacement });
        Assert.That(barrierMode.Succeeded, Is.True);
        yield return WaitUntil(() => map.GetComponentsInChildren<LineRenderer>().Length == 0,
            "Committed Barrier placement should suppress hover without a legacy BarrierController.");
        GameStateResult normalMode = (GameStateResult)commitTool.Invoke(host.GameState, new object[] { ToolState.Normal });
        Assert.That(normalMode.Succeeded, Is.True);
        yield return WaitUntil(() => map.GetComponentsInChildren<LineRenderer>().Length > 0,
            "Leaving committed Barrier placement should restore hover.");

        UIToolkit.UIDocument document = tooltip.GetComponent<UIToolkit.UIDocument>();
        Assert.That(document, Is.Not.Null);
        UIToolkit.VisualElement panel = UIToolkit.UQueryExtensions.Q(document.rootVisualElement, "zone_info_panel");
        Assert.That(panel, Is.Not.Null);
        bool IsTooltipVisible() => panel.style.display.value == UIToolkit.DisplayStyle.Flex;
        Click(inspectionButton);
        Assert.That(IsTooltipVisible(), Is.False, "The inspection tooltip must wait for pointer dwell.");
        yield return WaitUntil(IsTooltipVisible, "The enabled inspection should show tile data after pointer dwell.");

        GameObject blocker = CreateModalBlocker(hud);
        yield return WaitUntil(() => !IsTooltipVisible() && map.GetComponentsInChildren<LineRenderer>().Length == 0,
            "Blocking UI must clear the tooltip and Zone hover.");
        blocker.SetActive(false);
        yield return WaitUntil(() => map.GetComponentsInChildren<LineRenderer>().Length > 0,
            "Removing blocking UI must restore Zone hover.");

        map.MapInput.Disable();
        yield return WaitUntil(() => !IsTooltipVisible() && map.GetComponentsInChildren<LineRenderer>().Length == 0,
            "Losing the shared pointer must clear both presentations.");
        map.MapInput.Enable();
        SendMouse(syntheticMouse, pointer + Vector2.one);
        SendMouse(syntheticMouse, pointer);
        yield return WaitUntil(IsTooltipVisible, "Re-enabled shared input should restore tooltip dwell.");
        Click(inspectionButton);
        Assert.That(IsTooltipVisible(), Is.False);

        Click(overlayButton);
        zones.ClearScenarioZones();
        yield return null;
        Assert.That(overlay.IsBaselineRiskOverlayVisible, Is.False);
        Assert.That(map.GetComponentsInChildren<TMPro.TextMeshPro>(), Is.Empty);
    }

    private static Vector2 FindUnblockedZoneScreenPosition(Dev_RuntimeMap map, ZoneController zones, Dev_RuntimeHud hud)
    {
        Camera camera = map.Shelter.MainCamera;
        foreach (var tiles in zones.GetAllZoneTiles().Values)
        {
            foreach (Vector2Int tile in tiles)
            {
                Vector3 world = zones.TerrainTilemap.GetCellCenterWorld(zones.NormalizedTileToCell(tile));
                Vector2 screen = camera.WorldToScreenPoint(world);
                if (camera.pixelRect.Contains(screen) && !hud.BlocksMapAt(screen))
                    return screen;
            }
        }

        throw new AssertionException("No Zone tile was visible outside the authored HUD.");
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
            Assert.That(initializedCount, Is.EqualTo(1));
            Dev_RuntimeMap firstMap = host.MountedMap;
            Dev_MapInputController firstInput = firstMap.MapInput;
            ZoneController firstZones = firstMap.GetComponentInChildren<ZoneController>(true);
            Assert.That(firstZones, Is.Not.Null);
            Assert.That(firstZones.IsInitialized, Is.True);
            Assert.That(firstZones.TryGetCommittedBaselineRiskResults(out var firstRiskResults), Is.True);
            Assert.That(firstRiskResults, Has.Count.EqualTo(firstZones.ZoneCount));
            Assert.That(firstZones.ZoneCount, Is.EqualTo(7),
                "The MapDef adapter must preserve the census GEOIDs instead of replacing them with one runtime zone.");
            Assert.That(firstZones.TryGetCommittedPopulation("01097000702", out int firstZonePopulation), Is.True);
            JsonMapLoader runtimeCensusLoader = firstMap.GetComponentInChildren<JsonMapLoader>(true);
            ZoneBaselineRiskController runtimeRisk = firstZones.GetComponent<ZoneBaselineRiskController>();
            TileMapData runtimeTileData = (TileMapData)typeof(ZoneBaselineRiskController)
                .GetField("tileMapData", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(runtimeRisk);
            Assert.That(firstZones.TryGetZoneTiles("01097000702", out var censusZoneTiles), Is.True);
            int loaderPopulation = 0;
            System.Collections.Generic.List<string> censusAlignment = new();
            foreach (Vector2Int normalizedTile in censusZoneTiles)
            {
                Vector3Int absoluteCell = firstZones.NormalizedTileToCell(normalizedTile);
                if (!runtimeCensusLoader.cellToRC.TryGetValue(absoluteCell, out Vector2Int rc))
                    continue;

                int loaderValue = runtimeCensusLoader.popGrid[rc.x, rc.y];
                int tileDataValue = runtimeTileData.Get(normalizedTile).population;
                Assert.That(tileDataValue, Is.EqualTo(loaderValue),
                    $"TileMapData population must match the census loader at {absoluteCell}.");
                loaderPopulation = Mathf.Max(loaderPopulation, loaderValue);
                censusAlignment.Add($"{absoluteCell} rc={rc} geoid={runtimeCensusLoader.geoidGrid[rc.x, rc.y]}: loader={loaderValue}, tileData={tileDataValue}");
            }
            Assert.That(firstZonePopulation, Is.EqualTo(loaderPopulation),
                "The committed population must come from the authored census source aligned to the selected MapDef.");
            JsonMapLoader.TileCell firstMappedCell = runtimeCensusLoader.payload.tiles[0];
            Assert.That(loaderPopulation, Is.EqualTo(2366),
                $"{runtimeCensusLoader.fileName}; payload00={firstMappedCell.GEOID}/{firstMappedCell.pop_total}; " +
                string.Join("; ", censusAlignment));
            bool populationLookupMatchesRisk = false;
            for (int i = 0; i < firstRiskResults.Count; i++)
            {
                if (firstRiskResults[i].geoid != "01097000702")
                    continue;

                Assert.That(firstRiskResults[i].rawPopulation, Is.EqualTo(firstZonePopulation));
                populationLookupMatchesRisk = true;
                break;
            }
            Assert.That(populationLookupMatchesRisk, Is.True,
                "The risk completion event must publish lookup and ranking data from the same committed assessment.");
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

                Click(hud.PauseButton);
                Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.Pause));
                Assert.That(firstMap.Water.IsSimulationRunning, Is.False);
                double pausedClock = host.GameState.GetCrisisTime().Value.ElapsedHours;
                int pausedWaterSteps = waterSteps;
                for (int frame = 0; frame < 5; frame++)
                    yield return null;
                Assert.That(host.GameState.GetCrisisTime().Value.ElapsedHours, Is.EqualTo(pausedClock));
                Assert.That(waterSteps, Is.EqualTo(pausedWaterSteps));

                Click(hud.ResumeButton);
                Assert.That(host.GameState.GetGameFlow(), Is.EqualTo(GameFlow.Gameplay));
                Assert.That(firstMap.Water.IsSimulationRunning, Is.True);
                yield return WaitUntil(
                    () => host.GameState.GetCrisisTime().Value.ElapsedHours > pausedClock && waterSteps > pausedWaterSteps,
                    "resumed Crisis did not advance both the clock and Water");

                Assert.That(host.GameState.TryAdvanceCrisisTime(100f).Succeeded, Is.True,
                    "The public deterministic time seam should complete the remaining Crisis duration.");
                Assert.That(host.GameState.GetGamePhase(), Is.EqualTo(GamePhase.Scoring));
                Assert.That(host.GameState.IsCrisisTimeAdvancing(), Is.False);
                Assert.That(firstMap.Water.IsSimulationRunning, Is.False);
            }
            finally
            {
                firstMap.Water.OnWaterSimulationStepped -= RecordWaterStep;
                firstMap.WaterLifecycle.OnPreliminaryFloodingApplied -= RecordPreliminaryFlooding;
            }

            Assert.That(host.TryEndScenario().Succeeded, Is.True);
            Assert.That(host.MountedMap, Is.Null);
            Assert.That(firstZones.IsInitialized, Is.False,
                "Zone state from the ended run must be cleared before the map unloads.");
            Assert.That(firstInput.IsMapInputEnabled(), Is.False);
            Assert.Throws<ObjectDisposedException>(() => firstInput.Enable());

            yield return null;
            Click(hud.EnterCampaignSelectButton);
            yield return WaitUntil(() => host.CanStartScenario && hud.StartScenarioButton.interactable,
                "the scenario did not become ready to restart");
            Click(hud.StartScenarioButton);
            yield return WaitForGameplay(host);

            AssertRuntimeMapReady(host, hud);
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
        Assert.That(host.MountedMap.Shelter.GetShelterCandidates(), Has.Count.EqualTo(7),
            "Runtime candidate groups should retain the seven authored census GEOIDs in the MapDef area.");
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
