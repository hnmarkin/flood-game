# PR24 Z2 — Standards

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z2-spec.md)

**Result: one documented-standard finding; one documentation advisory.**

**[P2] Make `GetAllZoneTiles` a pure retrieval.** [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs:152–155](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L152) calls `EnsureZoneIndexReadyForExternalUse`, which reaches `RebuildZoneIndex` (`103–123`) when cold or invalidated. A getter can therefore initialize/clear the index, compress terrain bounds through the build, and log. [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), Controller Script Rule 8, explicitly forbids `GetX` methods from initializing missing data. Require explicit readiness initialization and return the current lookup/readiness result here. Audit the other query wrappers when separating initialization; `TileOrigin` also calls `CompressBounds` (`59–71`). This is a standards finding, independent of runtime failure.

**Advisory:** [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md:25–31](../../../Dev_ZoneSystem/ZoneSystem.md#L25) describes the retired `FloodDefenseBoxStamp` as the compatibility adapter and directs users to install it. Update these instructions to current owners; the permitted Stage5J4 opening/ownership evidence establishes its deletion. This is stale guidance, not a newly inferred architectural rule.

The controller is the endorsed external gateway; calculations delegated to index/geometry and rendering delegated to the renderer are appropriate. No actionable baseline smell found across all twelve supplied heuristics; Middle Man is suppressed by Controller Rules 1, 3 and 11. GEOID strings and visibility flags do not justify speculative new abstractions. Temporary mutable `HashSet` aliases are explicitly permitted by [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md:10](../../../Dev_ZoneSystem/ZoneSystem.md#L10) and controller compatibility comments; exposing them is therefore not a separate invariant breach. Callers must treat them as borrowed compatibility state.

Configuration clears the index only for changed source references; explicit invalidation/rebuild exists. Cached outlines are not coordinated runtime map replacement: that operation is outside the approved fixed-map policy. Rendering initialization is bounded to Awake/Start, requires a same-scene root, and disposal occurs in OnDestroy. No event subscriptions need cleanup here.

**Outline contract:** validated channels; successful setters replace one channel; invalid single GEOID preserves it; batches skip unknown GEOIDs and ready empty batches clear it. Unready map/renderer preserves cached outlines. Tile requests use absolute cells. Clear and explicit visibility need no map readiness; requested visibility and transient suppression remain separate. Internal prepared segments intentionally bypass map readiness.

**Verification:** inspected pinned diff/source and eight metadata GUID formats; no compilation, automated suite or Unity execution performed. Advisory regression targets: cold/invalidated getter purity, root retry/disposal, channel isolation and preserved caches. Managed seams cannot establish native loader order, rendering/input or scene reload; P0 native edges remain **Pending**. Z1/W1 prerequisites were supplied, not reverified. No Spec evaluation.

## Exact coverage appendix

Comparison: `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; actual HEAD verified as `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`.

Assigned commits: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`. No full history review.

All ten owned added rows inspected:

| Path | Coverage |
| --- | --- |
| [Assets/Dev/Dev_ZoneSystem.meta](../../../Dev_ZoneSystem.meta) | Entire folder metadata |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting.meta](../../../Dev_ZoneSystem/AutomatedTesting.meta) | Entire folder metadata |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode.meta](../../../Dev_ZoneSystem/AutomatedTesting/EditMode.meta) | Entire folder metadata |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor.meta](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor.meta) | Entire folder metadata |
| [Assets/Dev/Dev_ZoneSystem/Scripts.meta](../../../Dev_ZoneSystem/Scripts.meta) | Entire folder metadata |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem.meta) | Entire folder metadata |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) | Entire added file, lines 1–495 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs.meta) | Entire script metadata |
| [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md) | Entire guide, lines 1–31 |
| [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md.meta](../../../Dev_ZoneSystem/ZoneSystem.md.meta) | Entire guide metadata |

Standards: root [AGENTS.md](../../../../../AGENTS.md), [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), [Assets/README.md](../../../../README.md), [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md), [Assets/Dev/AgentRef/UIArchitectureReference.md](../../UIArchitectureReference.md); full supplied smell baseline.

Narrow caller expansion: [Assets/Dev/Scripts/Flood/FloodImpactController.cs:225–248,572–590](../../../Scripts/Flood/FloodImpactController.cs#L225) and [Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs:515–538](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L515), solely getter/readiness call context. Search results are not coverage of other caller implementations. No gameplay, tests, scenes or inventories changed.
