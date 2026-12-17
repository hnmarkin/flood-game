# Barrier System

Temporary Dev system for placing barriers along zone boundaries. `BarrierController` owns placement requests and presentation; `ZoneController` resolves zone geometry; `BarrierPhysicsAdapter` translates boundary edges into the modern `WaterController` API. Water is authoritative for the committed simulation barriers.

## Components and responsibilities

- `BarrierController` owns placement mode, placement limits, barrier height and seepage, preview and committed outline settings, placement progress, HUD/toast updates, and placement events.
- `ZoneController` builds the deterministic zone index from the legacy map/terrain data and provides the selected zone's ordered `ZoneBoundaryEdge` list.
- `BarrierPlacementInput`, `BarrierVisuals`, and `BarrierPhysicsAdapter` are companion components used by `BarrierController`. They can be added to the same GameObject; the controller resolves or adds missing companions at runtime. Add them in the scene for explicit, serialized setup.
- `WaterController` owns the live barrier grid and durable committed absolute edge values. The adapter submits complete batches through `TryCommitBarrierBatch`; barrier code must not access Water's internal state or physics grid.
- `BarrierController` still implements `IBarrierProvider` for existing legacy-water compatibility callers. New placement and simulation integration use `BarrierController` and `WaterController` directly.

`FloodDefenseBoxStamp` is retired. Do not add it to a scene or use it as the barrier setup path.

## Scene setup

1. Configure the modern Water system first. Add `WaterController` and assign its `MapDef`, `ScenarioDef`, configuration mode, and `IWaterModifierProvider` component. Production mode requires valid map/scenario profiles and a resolved modifier provider. Initialize Water successfully before enabling barrier placement. The legacy barrier map inputs do not replace these modern Water assets.
2. On the barrier GameObject, add `BarrierController`, `BarrierPlacementInput`, `BarrierVisuals`, and `BarrierPhysicsAdapter`. Assign a `ZoneController` in the scene when possible; if omitted, `BarrierController` resolves one on the same object, searches the scene, or adds one at runtime. The companion input, visuals, and physics adapter are also resolved or added by the controller, though serialized scene components make setup review explicit.
3. On `BarrierController`, assign `TileMapData`, the terrain `Tilemap`, `JsonMapLoader`, camera, and modern `WaterController`. A resolved `ZoneController` is required when placement runs. Assign the preview `Tilemap` and preview `Tile`; both are required for placement mode. The committed outline `Tilemap` and outline `Tile` are optional. Set the zone barrier limit, minimum required count, height, seepage, preview/outline colors, and debug logging as needed. Toast and input/visual/adapter references are resolved from the same scene when left empty.
4. If explicitly adding `ZoneController`, use the same `TileMapData`, terrain tilemap, and `JsonMapLoader` as the barrier controller. Assign outline root, line prefab/material, and rendering settings if zone outlines are wanted. The loader and map must be ready before index construction and placement.
5. On `BarrierPhysicsAdapter`, use the same modern `WaterController` and terrain tilemap. The controller configures these references when it initializes its companion components. The terrain tilemap is used to validate interior edge targets.
6. UI or gameplay code enters placement through `BarrierController.EnablePlaceBarrierMode()` and listens to its placement events. Legacy callers can still use the controller's `IBarrierProvider` implementation; new placement writes use the Water batch path.

## Placement and edge coordinates

When placement starts, the controller waits for zone data, ensures the zone index is ready, and enables placement input. Hover previews use `ZoneController` boundary geometry. A click resolves the complete zone boundary and validates its entries before registration.

Every registered barrier edge is identified by its orientation (X or Y) and the **absolute map tile cell** used by `WaterController`. The adapter submits each edge's absolute cell, orientation, configured barrier height, and seepage as one batch to `TryCommitBarrierBatch`. Do not convert these writes to zone-relative or legacy padded-grid coordinates. Edges touching the map exterior are counted as protected by the map's configured water boundary and are not written as player barriers. The map boundary behavior remains controlled by each Water scenario profile.

A boundary placement is one transaction: the complete batch is validated and staged before Water commits it; Barrier's committed zone/count, visuals, HUD/toast, and notifications are updated only after successful commit. Rejected batches leave the previous Water edges and Barrier placement state unchanged, including when an edge overlaps a committed edge. Only successful placement emits placement notifications and applies placement presentation.

## Water reset behavior

Water retains accepted barrier values by absolute edge coordinate together with height and seepage. On reset/reinitialization it replays those values into the newly constructed barrier grid before publishing `OnWaterSimulationReset`. The replay is staged: a failed replay must not publish a successful reset with a partially restored barrier grid. Reset replay does not count as a new placement and does not repeat placement HUD, outline, toast, or event effects. Placement records and counts remain intact across repeated Water resets.

Barrier placement does not start, pause, step, or select profiles for Water simulation. Simulation lifecycle remains owned by Water/Game State integration. Water reset observers can read the restored committed edges as soon as the reset event is raised.

## Current limitations

- Player barriers are represented on interior map edges. Map-exterior edges rely on the configured Water `Wall`, `Source`, or `Sink` boundary behavior; player barrier seepage is not applied to those exterior edges.
- Zone boundary extraction still consumes the Dev system's legacy map, terrain tilemap, and loader data, while barrier physics writes use the modern Water controller and absolute tile cells. Keep the two map coordinate systems aligned in the scene.
