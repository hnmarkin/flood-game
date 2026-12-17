# P0 Spec baseline

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](P0-standards.md)

HEAD verified `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; scoped comparison base `d2956f773a717cbafa03419472bd094e6c617ea3`. Acceptance criteria unknown: coordinator reports PR body lists systems without criteria or closing issues. Module guides below are claims, not independent specifications. Standards not evaluated.

**Contract/state ownership:** [J:119](../../../Scripts/MapLoader/JsonMapLoader.cs#L119) loads in Awake; [J:177–186](../../../Scripts/MapLoader/JsonMapLoader.cs#L177) sets legacy dimensions and `N=min(rows,cols)`; [J:276](../../../Scripts/MapLoader/JsonMapLoader.cs#L276) flips JSON to cell `(c,rows-1-r)`. [ZI:91–113](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L91) subtracts TileOrigin and filters an N-square. Legacy [WS:194–198](../../../../Game/Features/LegacyWaterSystem/WaterSimulator.cs#L194) pads arrays by +1; modern [S:62–79](../../../WaterSystemRefactor/Scripts/WaterState.cs#L62) accepts absolute cells, subtracts MapDef origin, then pads internally. [FI:460–472](../../../Scripts/Flood/FloodImpactController.cs#L460) restores absolute cells before modern queries. Preserve working base bindings when reconciling owners.

**Partial composition, W1:** [Scene:79474–79483](../../../../Game/Content/Scenes/PlayableTilemap.unity#L79474) adds modern WaterController, separate MapDef, automatic initialization/start; [M:15–17](../../../../Game/Features/LegacyWaterSystem/MapDefTest.asset#L15) defines 64×64 at origin zero. [J:173–315](../../../Scripts/MapLoader/JsonMapLoader.cs#L173) still populates only legacy TileMapData. [Scene:33238](../../../../Game/Content/Scenes/PlayableTilemap.unity#L33238) retains legacy simulator; [Scene:26886](../../../../Game/Content/Scenes/PlayableTilemap.unity#L26886) and [I:568–569](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs#L568) keep intro subscribed to it. [FI:99–123](../../../Scripts/Flood/FloodImpactController.cs#L99) and [B:599–600](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L599) discover modern water; [R:283–284](../../../Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs#L283) discovers legacy water; [D:86–93](../../../Scripts/Flood/FloodDamageCalculator.cs#L86) subscribes legacy steps. Shared terrain identity/readiness is therefore unestablished, not a verified regression against independent acceptance criteria.

**Intended chain:** loader/zone ready → baseline risk succeeds → future action. [BR:495–535](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L495) waits for legacy readiness; [BR:672–689](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L672) does not gate modern water. [C:315–378](../../../WaterSystemRefactor/Scripts/WaterController.cs#L315) establishes baseline state before reset notification. Guide [G:115–123](../../../WaterSystemRefactor/README.md#L115) claims Game State must check Water, Risk, Resources results before ScenarioInitialized; this future coordination has not run.

**Pending/advisory owners:** W1 loader/water reconciliation; Z2 zone coordinates; Z4 risk readiness; U1 navigation/shared-document bindings; P1 scene composition; U3 resource bar/F1 damage event ownership; X1 native integration evidence. [U:42](../../../Dev_UINavigation/Dev_Setup.md#L42) documents creating `Assets/Dev/Dev_UINavigation/Scenes/Dev_UINavigation.unity`; that scene is absent, a manual setup claim rather than delivered-scene evidence. Preserve existing Actions 1/2/5/6 and 3/4 bindings ([U:95](../../../Dev_UINavigation/Dev_Setup.md#L95)).

Verification: targeted source/serialized-scene queries and scoped diff only. Native baseline **Pending P1/X1**; no Unity launch, tests, runtime execution, or binding-preservation claim. [G:157–163](../../../WaterSystemRefactor/README.md#L157) records historical 77-test success; [U:84–88](../../../Dev_UINavigation/Dev_Setup.md#L84) records compilation and explicitly untested Play Mode. Neither proves this composition.

Exact paths read (aliases used above):

- [AGENTS.md](../../../../../AGENTS.md)
- [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md)
- [Assets/README.md](../../../../README.md)
- [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md)
- G [Assets/Dev/WaterSystemRefactor/README.md](../../../WaterSystemRefactor/README.md)
- U [Assets/Dev/Dev_UINavigation/Dev_Setup.md](../../../Dev_UINavigation/Dev_Setup.md)
- J [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs](../../../Scripts/MapLoader/JsonMapLoader.cs)
- [Assets/Dev/Scripts/MapLoader/JsonMapLoader.cs.meta](../../../Scripts/MapLoader/JsonMapLoader.cs.meta)
- C [Assets/Dev/WaterSystemRefactor/Scripts/WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs)
- [Assets/Dev/WaterSystemRefactor/Scripts/WaterController.cs.meta](../../../WaterSystemRefactor/Scripts/WaterController.cs.meta)
- [Assets/Dev/WaterSystemRefactor/Scripts/WaterLifecycleCoordinator.cs](../../../WaterSystemRefactor/Scripts/WaterLifecycleCoordinator.cs)
- [Assets/Dev/WaterSystemRefactor/Scripts/MapDef.cs](../../../WaterSystemRefactor/Scripts/MapDef.cs)
- S [Assets/Dev/WaterSystemRefactor/Scripts/WaterState.cs](../../../WaterSystemRefactor/Scripts/WaterState.cs)
- WS [Assets/Game/Features/LegacyWaterSystem/WaterSimulator.cs](../../../../Game/Features/LegacyWaterSystem/WaterSimulator.cs)
- [Assets/Game/Features/LegacyWaterSystem/WaterSimulator.cs.meta](../../../../Game/Features/LegacyWaterSystem/WaterSimulator.cs.meta)
- Scene [Assets/Game/Content/Scenes/PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)
- [Assets/Dev/WaterSystemRefactor/RefactorScene.unity](../../../WaterSystemRefactor/RefactorScene.unity)
- M [Assets/Game/Features/LegacyWaterSystem/MapDefTest.asset](../../../../Game/Features/LegacyWaterSystem/MapDefTest.asset)
- [Assets/Game/Features/LegacyWaterSystem/MapDefTest.asset.meta](../../../../Game/Features/LegacyWaterSystem/MapDefTest.asset.meta)
- BR [Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs)
- [Assets/Dev/Scripts/Zones/HighRiskManager.cs](../../../Scripts/Zones/HighRiskManager.cs)
- [Assets/Dev/Scripts/Flood/FloodImpactOverlayManager.cs](../../../Scripts/Flood/FloodImpactOverlayManager.cs)
- FI [Assets/Dev/Scripts/Flood/FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs)
- [Assets/Dev/Scripts/Flood/FloodImpactController.cs.meta](../../../Scripts/Flood/FloodImpactController.cs.meta)
- D [Assets/Dev/Scripts/Flood/FloodDamageCalculator.cs](../../../Scripts/Flood/FloodDamageCalculator.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs)
- ZI [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs)
- B [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs)
- [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs)
- R [Assets/Dev/Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs](../../../Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs)
- I [Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs)
- [Assets/Dev/Scripts/PanelController/ActionsPanelController.cs](../../../Scripts/PanelController/ActionsPanelController.cs)
