# W1 — Spec

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](W1-standards.md)

Evidence basis: PR24 names six systems but supplies no acceptance criteria or linked issue. The following finding uses the narrower source claim, not an invented product requirement. Base `d2956f773a717cbafa03419472bd094e6c617ea3`; reviewed head `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`.

**No demonstrated new Spec finding; acceptance completeness unknown.** Loader and interface, including their metadata, are R100 moves. Loader blob identity was verified against its old base path. The legacy change adds a debug gate, a trigger entry point returning success/failure, and a running query; no supplied acceptance criterion contradicts these changes.

**Inherited readiness risk, not a new finding:** loader `Awake()` calls `PaintFromJson()` (119–122), whose stated responsibility is “configure tileMapData for WaterSimulator” (173). Missing files, invalid JSON, and invalid dimensions return/log failure (144–167, 195–198, 365–367), without exposing readiness. Legacy startup checks only an assigned asset and an existing run (111–126), skips missing tiles, and marks initialized/running (187–204, 129–139). Thus an assigned asset can start after failed loading. The new bool trigger inherits this limitation; whether startup must reject such data is acceptance-unknown.

Public contract checked: JSON `(r,c)` becomes tile cell `(c,rows-1-r)` and reverse lookup stores the original row/column (276, 346, 448–466). Legacy water adds one padding cell (WaterSimulator 194–198, 556–560). `IBarrierProvider` X/Y edge orientation agrees with legacy flow neighbors (interface 3–9; simulator 320–368); its coordinates are padded simulation coordinates at this consumer. The legacy simulation is square (`N=min(rows,cols)`); rectangular simulation acceptance is unknown, so no truncation finding. Changing loader dimensions does not resize `TileMapData.tiles`, but the supplied static prerequisite's current 64-cell map fits the existing capacity; no current-map capacity finding.

Modern water remains a separate `MapDef` runtime through `WaterController`/`MapAccessor`, consistent with refactor README 52 and 129–135. That migration restriction is not applied to the separate legacy simulator. The supplied prerequisite reports separate modern 64×64/origin-zero auto-start; map-authority agreement with legacy consumers remains Pending.

Actual verification: static diff/source inspection only; native baseline Pending; no Unity execution or tests run. Advisory future checks: deterministic invalid/missing-payload startup rejection and row/cell/padding/edge round trips; native scene startup showing both water consumers use the intended map and lifecycle.

## Exact coverage appendix

Owned diff inspected in full (all seven paths; metadata included):

- [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs](../../../Scripts/MapLoader/JsonMapLoader.cs) — R100 from [Assets/Dev/Scripts/JsonMapLoader.cs](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/JsonMapLoader.cs); unchanged 469-line source, public painting/query contract and startup reviewed.
- [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs.meta](../../../Scripts/MapLoader/JsonMapLoader.cs.meta) — R100 from [Assets/Dev/Scripts/JsonMapLoader.cs.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/JsonMapLoader.cs.meta); GUID `ccb87baceffa24218947b8368bac3e99`; execution order 100.
- [Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs](../../../Scripts/Flood/Interface/IBarrierProvider.cs) — R100 from [Assets/Dev/Scripts/IBarrierProvider.cs](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/IBarrierProvider.cs); unchanged 14-line source, X/Y orientation and six methods.
- [Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs.meta](../../../Scripts/Flood/Interface/IBarrierProvider.cs.meta) — R100 from [Assets/Dev/Scripts/IBarrierProvider.cs.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/IBarrierProvider.cs.meta); GUID `5165fb3174b83461c9f66d93b22ae010`.
- [Assets/Game/Features/LegacyWaterSystem/WaterSimulator.cs](../../../../Game/Features/LegacyWaterSystem/WaterSimulator.cs) — all changed hunks (25 additions/5 removals); focused initialization, stepping-edge and seeding context.
- [Assets/Game/Features/WaterSystem.meta](../../../../Game/Features/WaterSystem.meta) — folder GUID `1a6c1caf75a9c45c3ae5a07778d48f92`.
- [Assets/Game/Features/WaterSystem/ScriptableObjects.meta](../../../../Game/Features/WaterSystem/ScriptableObjects.meta) — folder GUID `f959f5d29d4c848268801bd4e5a4bea7`.

Exact final scoped command: `git diff --find-renames d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b -- Assets/Dev/Scripts/JsonMapLoader.cs Assets/Dev/Scripts/JsonMapLoader.cs.meta Assets/Dev/Scripts/IBarrierProvider.cs Assets/Dev/Scripts/IBarrierProvider.cs.meta Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs.meta Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs Assets/Dev/Scripts/Flood/Interface/IBarrierProvider.cs.meta Assets/Game/Features/LegacyWaterSystem/WaterSimulator.cs Assets/Game/Features/WaterSystem.meta Assets/Game/Features/WaterSystem/ScriptableObjects.meta`.

Rename-aware correction executed with `--find-renames` and the same seven paths plus the four old source/meta paths listed above. All four moves report 100% similarity. Both old-base and new-head loader blobs resolve to `89ea0ecd5db109dbbf6826fb6eed6a7f71f7d90d`; initial path-only addition counts are not treated as new implementation.

Assigned commit set: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`; no additional history reviewed.

Guidance read: root [AGENTS.md](../../../../../AGENTS.md), [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), [Assets/README.md](../../../../README.md), architecture Water/data/runtime sections, refactor README. Requested `Assets/Game/Features/WaterSystem/README.md` is absent.

Read-only expansion, not subsystem review: legacy [ScriptableObjects/TileMapData.cs](../../../../Game/Features/LegacyWaterSystem/ScriptableObjects/TileMapData.cs) allocation/indexing; modern [Assets/Dev/WaterSystemRefactor/Scripts/WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs) initialization/barrier entry points and [Assets/Dev/WaterSystemRefactor/Scripts/MapAccessor.cs](../../../WaterSystemRefactor/Scripts/MapAccessor.cs) coordinate conversion; [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs) provider forwarding, [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementState.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementState.cs) edge lookup references and [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs) modern target conversion; FloodImpactController/FloodDamageCalculator dependency and readiness references. No scene, inventory, test, other review report, full PR, or full plan inspection.

Pending owner edges: Z1/Z2/Z4 zone origin/bounds and legacy data readiness; B1/B2 provider and modern barrier registration; U3 startup gating; F1 modern impact versus legacy damage map authority; L1 lookup consistency; P1/P2 resource/preparation map assumptions. These owners and their full implementations are not claimed reviewed here. No Standards assessment.
