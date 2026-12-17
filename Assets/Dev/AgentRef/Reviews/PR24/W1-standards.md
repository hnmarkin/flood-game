# W1 Standards

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](W1-spec.md)

Pinned HEAD `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; base `d2956f773a717cbafa03419472bd094e6c617ea3`. Scoped three-dot diff includes the four rename-source paths. Loader/interface source and metadata are R100 moves, not newly introduced implementations.

## Findings

- **No newly established hard breach.** The four R100 moves preserve implementation and GUIDs. The absent `Dev_` filename prefixes predate the moves ([Assets/README.md](../../../../README.md), “Dev”). [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), “Dev Folder Policy,” directs Codex to dedicated feature folders and makes shared `Scripts` read-only; authorship/authorization was not established, so the relocation is not asserted as a hard actor-specific breach. Future placement/naming should reconcile the Dev prefix requirement with controller naming conventions.
- **Inherited ownership concern.** [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs:177–186,315](../../../Scripts/MapLoader/JsonMapLoader.cs#L177) directly writes legacy water dimensions, simulation size, and tile storage. Controller Script Rules 1/3 favor access through the owning gateway. This is unchanged initialization code, not a new controller-validation breach; modern immutable `MapDef` restrictions are not applied to legacy `TileMapData`.
- **Inherited conditional readiness risk / possible Feature Envy (judgement).** `TileMapData.OnEnable()` allocates backing tiles, but the loader changes geometry without reallocating. An over-capacity first load can throw after tilemaps/grids change; nonpositive dimensions are rejected after asset fields change. Validate dimensions/capacity before publication. The saved 256×256×10 allocation accommodates the current 64×64 payload, so this does not establish current-scene failure. Runtime replacement is outside the fixed-map-per-session policy. No native reproduction was run.
- **Inherited possible Repeated Switches (judgement).** [JsonMapLoader.cs:95–119,394–412,419–442](../../../Scripts/MapLoader/JsonMapLoader.cs#L95) repeats category classification across simulation type, visual tile, and an unused target-tilemap selector. Consolidate category mapping and remove the unused selector when this legacy seam is next changed.

The start path sets `_simulationEnabled` before notifying `OnSimulationStarted`; no newly introduced subscription cleanup issue was found. No controller-gateway Middle Man smell is asserted. The Game-path prohibition is actor-specific; authorship/authorization was not established, so changed Game paths are not called a hard breach here.

## Coverage appendix

**Owned paths (all assessed):**

- [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs](../../../Scripts/MapLoader/JsonMapLoader.cs): fields/DTOs; `CategoryToTileType`, `Awake`, `PaintFromJson`, `FrameCameraToTilemap`, `CategoryToTile`, `TargetTilemapForCategory`, `TryGetTileInfoAtWorld`.
- [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs.meta](../../../Scripts/MapLoader/JsonMapLoader.cs.meta): GUID/importer/execution order 100.
- [Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs](../../../Scripts/Flood/Interface/IBarrierProvider.cs): all six getters/predicates and edge comments.
- [Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs.meta](../../../Scripts/Flood/Interface/IBarrierProvider.cs.meta): GUID/import metadata.
- [Assets/Game/Features/LegacyWaterSystem/WaterSimulator.cs](../../../../Game/Features/LegacyWaterSystem/WaterSimulator.cs): changed fields/property; `BeginSimulationFromUI`, `BeginSimulationFromBarrierTrigger`, `TryBeginSimulation`, `BeginSimulationInternal`; supporting `Awake`, `Start`, `Initialize`, `InitializeActiveRegion`, `ApplyVisualWaterState`, `Update`, `StepSimulation` provider calls.
- [Assets/Game/Features/WaterSystem.meta](../../../../Game/Features/WaterSystem.meta): folder identity/import metadata.
- [Assets/Game/Features/WaterSystem/ScriptableObjects.meta](../../../../Game/Features/WaterSystem/ScriptableObjects.meta): folder identity/import metadata.

**Secondary paths, narrow contract checks:**

- Rename sources: [Assets/Dev/Scripts/JsonMapLoader.cs](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/JsonMapLoader.cs), [Assets/Dev/Scripts/JsonMapLoader.cs.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/JsonMapLoader.cs.meta), [Assets/Dev/Scripts/IBarrierProvider.cs](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/IBarrierProvider.cs), [Assets/Dev/Scripts/IBarrierProvider.cs.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/IBarrierProvider.cs.meta); scoped diff summary confirms four R100 moves. Source/metadata content is identical to owned destinations.
- [Assets/Game/Features/LegacyWaterSystem/ScriptableObjects/TileMapData.cs](../../../../Game/Features/LegacyWaterSystem/ScriptableObjects/TileMapData.cs) (W1 dependency): `OnEnable`, `Idx`, `Get`, `Set`, `SetTileInstanceAt`, `SetWater`, grid dimensions.
- [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs) (B1/B2): only `IsBlockedX/Y`, `GetBarrierHeightX/Y`, `GetSeepageX/Y` forwarding. No placement review.

**Contract:** loader maps JSON `(r,c)` to absolute cell `(c,rows-1-r)` and reverse lookup consistently. Legacy water arrays add one padding cell; its provider queries pass padded indices directly. Interface comments do not specify origin/padding. Modern controller's absolute-cell seam is a separate contract; no runtime bridge from legacy loader data was established.

**Verification actually run:** pinned revisions resolved; scoped diff/static reads and expanded rename-source diff summary; four owned GUIDs searched across asset metadata (each unique); `git diff --check` (reports whitespace, omitted from findings as tooling-enforced). No compilation, native Unity execution, EditMode or PlayMode tests run. Native baseline remains **Pending**.

**Advisory tests, unrun:** invalid/over-capacity first load leaves no published partial state; nonzero-origin asymmetric barrier mapping; start failure publishes no event; successful start emits one event after committed state. No tests created.

**Pending edges:** B1/B2 must confirm padded legacy provider coordinates versus placement storage; Z1/Z2 own normalized zone coordinates, Z4 owns risk startup; U3/F1/L1 own resource/damage/intro dependencies on dormant legacy water; P1/P2 own serialized identity and shared asset persistence. Modern automatic startup against a distinct MapDef means legacy loader success alone cannot establish modern simulation readiness.
