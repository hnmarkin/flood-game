# Zone System setup

## Components and ownership

`ZoneController` is the public zone-data and outline gateway. It owns a
`ZoneIndex` built from the scene's map data, terrain Tilemap, and JSON map
loader. It also prepares boundary geometry and forwards outline requests to its
pooled `ZoneOutlineRenderer`. The renderer owns the `LineRenderer` instances it
creates and an optional fallback material; callers own the map and authored
assets assigned in the Inspector.

`ZoneHoverInputController` handles pointer-to-zone lookup and hover outline
requests. `ZoneOutlineVisibilityController` coordinates hover processing and
visibility policy, including optional suppression during Barrier boundary
placement. `BarrierController` remains the owner of Barrier interaction state.

`ZoneBaselineRiskController` owns the unmitigated calculation and the
mitigation-adjusted result fields for compatibility. `ZoneController` exposes
explicit `InitializeScenarioZones` / `ClearScenarioZones` lifecycle methods and
passive committed-result and population queries. Reads do not trigger a risk
calculation. `BaselineRiskOverlayManager` owns startup highlights and the full
inspection overlay, including its palette, display limits, labels, and optional
markers. It sends colored outlines through `ZoneController`; rendering
availability does not gate the completed assessment. Existing scenes retain
their serialized startup palette and limit on `ZoneBaselineRiskController`,
which the legacy `HighRiskManager` component copies into the presentation
manager. The authored Dev runtime prefab provides its own overlay settings
and uses the shared pointer and tool state for Zone interaction.

`GlobalHUDController` keeps its serialized identity and public API after
relocation. Reevaluate its singleton and additive-scene lifetime in the broader
UI refactor, including overlap with Resource and Time presenters and its
dependencies from Barrier progress and route/tower tooltip document lookup.

## Scene setup

1. Add `ZoneController` to the scene object that owns zone queries. Assign:
   - **Tile Map Data**: the active `TileMapData` for the map.
   - **Terrain Tilemap**: the terrain Tilemap used for cell/world conversion.
   - **Json Map Loader**: the loader containing the map and census-zone data.
2. Create or choose an outline root `Transform` in the same scene as the
   `ZoneController` and assign it to **Outline Root**. The renderer creates its
   pooled line objects under this root. A missing or cross-scene root disables
   outline rendering; `Awake` initializes it and `Start` makes one bounded
   retry.
3. Optionally assign **Line Prefab** and **Line Material**. With no prefab, the
   renderer creates a GameObject with a `LineRenderer`. With no assigned
   material, it tries `Universal Render Pipeline/2D/Sprite-Unlit-Default`, then
   `Sprites/Default`, then `Unlit/Color`. It caches and destroys only the
   fallback material it creates. Configure **Line Color**, **Line Width**,
   **Z Offset**, **Sorting Layer Name**, and **Sorting Order** as needed. These
   settings apply when line pool entries are created.
4. To enable hover outlines, add `ZoneHoverInputController` and assign its
   **Zone Controller**, **Main Camera**, and **Visibility Policy**. If the camera
   is omitted, it tries `Camera.main` in `Awake`. Set **Line Color** and
   **Outlining Enabled** for hover behavior.
5. Add `ZoneOutlineVisibilityController` and assign **Zone Controller** and
   **Hover Input**. Assign **Barrier Controller** when Barrier mode should
   coordinate outline visibility. Configure **Hide While Barrier Mode Is
   Active** and **Hide Persistent While Barrier Mode Is Active** for the desired
   policy. The shared Tool State callback can provide Barrier placement state
   without a `BarrierController`; leaving that state restores persistent outline
   visibility.

The hover and visibility components coordinate through serialized references;
they need not be attached to the same GameObject. Ensure references point to the
same ZoneController. The outline root, unlike those components, must belong to
the same scene as that controller.

## Readiness and rendering availability

Zone data readiness and outline rendering availability are independent. Map
references and loader data must be ready before the index can be built. Call
`EnsureZoneIndexReadyForExternalUse()` at an operation boundary that needs zone
data and handle `false` as not ready. The method explicitly builds an uninitialized
index; after success, `GetAllZoneTiles()` passively returns the existing borrowed
lookup when it is initialized and nonempty, otherwise `null`. A getter call does
not build the index. Rebuild intentionally with `RebuildZoneIndex()` or mark it
stale with `InvalidateZoneIndex()` when appropriate.

Outline requests additionally require an available renderer and a ready map.
`IsOutlineRenderingAvailable` reports renderer availability only; it does not
imply that zone data is ready. A missing outline root prevents rendering while
zone indexing and data queries can still work. Conversely, an available renderer
does not make a zone query ready. Handle failed outline requests and retry after
the relevant renderer or map prerequisite is available.

Consumers should use `ZoneController` methods such as `TryGetZoneTiles`,
`TryGetBoundaryEdges`, `SetZoneOutline`, `SetZoneOutlines`, `SetTileOutlines`,
`SetOutlineVisibility`, and `ClearOutlines`, rather than accessing the index or
renderer directly. Outline channels keep hover and persistent requests separate.

## Historical note

`FloodDefenseBoxStamp` was the former compatibility adapter in the Stage 1
refactor notes. It is retired and is not required for current Zone setup.
