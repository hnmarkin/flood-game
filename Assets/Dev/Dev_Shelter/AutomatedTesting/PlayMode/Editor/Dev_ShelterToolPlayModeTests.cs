using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using FloodGame.Dev.GameState;
using FloodGame.Dev.InputSystem;
using FloodGame.Dev.ToolSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using InputDevices = UnityEngine.InputSystem.InputSystem;

public sealed class Dev_ShelterToolPlayModeTests
{
    [UnityTest]
    public IEnumerator ModalDismissalAndPlacementUseExclusiveInputAndClearPreview()
    {
        yield return new EnterPlayMode();
        RunFixture();
        yield return null;
        yield return new ExitPlayMode();
    }

    private static void RunFixture()
    {
        var root = new GameObject("Shelter fixture");
        var dependencies = new GameObject("Dependencies");
        dependencies.SetActive(false);
        var mapData = ScriptableObject.CreateInstance<TileMapData>();
        var tile = ScriptableObject.CreateInstance<Tile>();
        InputSettings previousInputSettings = InputDevices.settings;
        var inputSettings = Object.Instantiate(previousInputSettings);
        inputSettings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        inputSettings.editorInputBehaviorInPlayMode =
            InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputDevices.settings = inputSettings;
        var mouse = InputDevices.AddDevice<Mouse>();
        Dev_MapInputController input = null;
        Dev_ToolController router = null;
        ShelterController shelter = null;
        int placed = 0;
        int attempts = 0;
        int presses = 0;
        int releases = 0;
        void RecordPlacement(PlacedShelterData _) => placed++;
        void RecordAttempt(Vector3Int _) => attempts++;
        void RecordPress() => presses++;
        void RecordRelease() => releases++;
        try
        {
            var grid = root.AddComponent<Grid>();
            var terrainObject = new GameObject("Terrain", typeof(Tilemap), typeof(TilemapRenderer));
            terrainObject.transform.SetParent(grid.transform);
            var terrain = terrainObject.GetComponent<Tilemap>();
            terrain.SetTile(Vector3Int.zero, tile);
            var cameraObject = new GameObject("Camera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform);
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            cameraObject.AddComponent<Physics2DRaycaster>();
            mapData.N = 1;
            mapData.Set(Vector2Int.zero, new TileInstance { category = "land", geoid = "zone", elevation = 1 });
            var loader = dependencies.AddComponent<JsonMapLoader>();
            loader.payload = new JsonMapLoader.TilemapDoc { rows = 1, cols = 1 };
            loader.rows = loader.cols = 1;
            loader.geoidGrid = new[,] { { "zone" } };
            loader.catGrid = new[,] { { "land" } };
            loader.cellToRC[Vector3Int.zero] = Vector2Int.zero;
            var zone = dependencies.AddComponent<ZoneController>();
            zone.Configure(mapData, terrain, loader, false);
            var barrier = dependencies.AddComponent<BarrierController>();
            var shelterHost = new GameObject("Shelter");
            shelterHost.transform.SetParent(root.transform);
            shelterHost.SetActive(false);
            var presentation = shelterHost.AddComponent<ShelterPresentation>();
            shelter = shelterHost.AddComponent<ShelterController>();
            Set(shelter, "barrierController", barrier);
            Set(shelter, "zoneController", zone);
            Set(shelter, "jsonMapLoader", loader);
            Set(shelter, "tileMapData", mapData);
            Set(shelter, "terrainTilemap", terrain);
            Set(shelter, "targetTilemap", terrain);
            Set(shelter, "mainCamera", camera);
            Set(shelter, "presentation", presentation);
            Set(shelter, "showCandidateHighlightsDuringPlacement", false);
            Set(shelter, "debugLogs", false);
            Set(shelter, "candidateSettings", new ShelterCandidateSettings { allowSingleZoneShelters = true });
            Set(presentation, "zoneController", zone);
            shelterHost.SetActive(true);
            shelter.RefreshShelterCandidates();
            Assert.That(shelter.GetShelterCandidates(), Has.Count.EqualTo(1));
            var candidate = shelter.GetShelterCandidates()[0];
            Assert.That(candidate.isValid, Is.True);
            Assert.That(shelter.CanEnterShelterPlacementMode(out var reason), Is.True, reason);

            var game = new Dev_GameStateController();
            Assert.That(game.TryEnterCampaignSelect().Succeeded, Is.True);
            var date = new DateTime(2026, 1, 1);
            var scenario = new Dev_ScenarioConfiguration("fixture", new Dev_PreparationSchedule(date, date, 1),
                new Dev_CrisisSchedule(TimeSpan.Zero, 24, 1));
            Assert.That(game.TryBeginScenarioInitialization(scenario).Succeeded, Is.True);
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Dev/Dev_InputSystem/Dev_MapInputActions.inputactions");
            input = new Dev_MapInputController(asset, game);
            input.PrimaryPressed += RecordPress;
            input.PrimaryReleased += RecordRelease;
            var events = new GameObject("UI events", typeof(EventSystem));
            events.transform.SetParent(root.transform);
            var eventSystem = events.GetComponent<EventSystem>();
            var modal = CreateModal(root.transform);
            var hits = new List<RaycastResult>();
            bool BlocksMapAt(Vector2 position)
            {
                eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, hits);
                return hits.Exists(hit => hit.gameObject == modal);
            }

            router = new Dev_ToolController(game, input,
                new Dictionary<ToolState, IDevMapToolHandler> { [ToolState.ShelterPlacement] = new Dev_ShelterToolHandler(shelter) },
                BlocksMapAt);
            input.Enable();
            router.Enable();
            Assert.That(router.TryActivate(ToolState.ShelterPlacement).Succeeded, Is.True);
            var screen = (Vector2)camera.WorldToScreenPoint(terrain.GetCellCenterWorld(candidate.tileCell));
            SendMouse(mouse, screen);
            var ghost = shelterHost.transform.Find("ShelterPlacementGhost");
            Assert.That(ghost, Is.Not.Null);
            Assert.That(ghost.gameObject.activeSelf, Is.True);
            shelter.OnShelterPlaced += RecordPlacement;
            shelter.OnShelterPlacementAttempted += RecordAttempt;
            modal.SetActive(true);
            Physics2D.SyncTransforms();
            var pointerDown = new PointerEventData(eventSystem)
            {
                position = screen,
                button = PointerEventData.InputButton.Left
            };
            Assert.That(BlocksMapAt(screen), Is.True);
            SendMouse(mouse, screen, held: true);
            // Dispatch to the hit modal after the Input System has reported the
            // press, matching the player loop without depending on editor focus.
            Assert.That(ExecuteEvents.Execute(hits.Find(hit => hit.gameObject == modal).gameObject,
                pointerDown, ExecuteEvents.pointerDownHandler), Is.True);
            Assert.That(modal.activeSelf, Is.False, "Pointer down should dismiss the blocking modal.");
            SendMouse(mouse, screen);
            Assert.That(presses, Is.EqualTo(1));
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(placed, Is.Zero);
            Assert.That(attempts, Is.Zero);
            var invalid = (Vector2)camera.WorldToScreenPoint(terrain.GetCellCenterWorld(new Vector3Int(3, 3, 0)));
            SendMouse(mouse, invalid, held: true);
            SendMouse(mouse, invalid);
            Assert.That(placed, Is.Zero);
            Assert.That(attempts, Is.EqualTo(1));
            SendMouse(mouse, screen, held: true);
            SendMouse(mouse, screen);
            Assert.That(placed, Is.EqualTo(1));
            Assert.That(attempts, Is.EqualTo(2));
            Assert.That(shelter.GetAllPlacedShelters(), Has.Count.EqualTo(1));
            Assert.That(ghost.gameObject.activeSelf, Is.False);
            Assert.That(game.GetToolState(), Is.EqualTo(ToolState.Normal));
        }
        finally
        {
            if (shelter != null)
            {
                shelter.OnShelterPlaced -= RecordPlacement;
                shelter.OnShelterPlacementAttempted -= RecordAttempt;
            }

            if (input != null)
            {
                input.PrimaryPressed -= RecordPress;
                input.PrimaryReleased -= RecordRelease;
            }

            router?.Dispose();
            input?.Dispose();
            InputDevices.RemoveDevice(mouse);
            InputDevices.settings = previousInputSettings;
            Object.Destroy(inputSettings);
            Object.Destroy(root);
            Object.Destroy(dependencies);
            Object.Destroy(mapData);
            Object.Destroy(tile);
        }
    }

    private static GameObject CreateModal(Transform parent)
    {
        var overlay = new GameObject("Overlay", typeof(Canvas));
        overlay.transform.SetParent(parent);
        overlay.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        // A collider provides UI event hits in the headless runner, where a Graphic
        // can remain unrendered and unavailable to the GraphicRaycaster.
        var modal = new GameObject("Dismissible modal", typeof(Image), typeof(BoxCollider2D), typeof(EventTrigger));
        modal.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)modal.transform;
        rect.sizeDelta = new Vector2(8, 8);
        modal.GetComponent<BoxCollider2D>().size = rect.sizeDelta;
        var dismiss = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        dismiss.callback.AddListener(_ => modal.SetActive(false));
        modal.GetComponent<EventTrigger>().triggers.Add(dismiss);
        modal.SetActive(false);
        return modal;
    }

    private static void SendMouse(Mouse mouse, Vector2 position, bool held = false)
    {
        InputDevices.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left, held));
        InputDevices.Update();
    }

    private static void Set(object target, string field, object value)
    {
        var member = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(member, Is.Not.Null, field);
        member.SetValue(target, value);
    }
}
