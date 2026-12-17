# PR #24 - Batch Z2 review - GPT-6.1-Sol

[Review plan](../review-plan.md) | [Wave 1 checkpoint](../wave1-checkpoint.md) | [Counterpart report](Z2-review.md)

Reviewed **Z2 only** at `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`, against `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Checkout and merge-base match the plan; the scoped comparison is non-empty. Independent Standards and Spec agents reviewed the bounded packet.

## Standards

**One confirmed rule conflict: getter purity.** [ZoneController.cs:154](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L154) calls readiness logic from `GetAllZoneTiles()`. On a cold index, this reaches `RebuildZoneIndex()` and `ZoneIndex.TryBuild()`, clearing/repopulating dictionaries and compressing Tilemap bounds. [Controller rule 8](../../../guidelines.md#L58) explicitly prohibits getters from mutating state or initializing missing data.

**Proposed fix:** initialize through an explicit operation; queries should return unavailable results until initialization succeeds. Audit the related `TryGet` paths and [TileOrigin getter](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L69), which also compresses bounds.

**Ownership uncertainty:** the APIs expose live mutable sets and the underlying dictionary. External mutation could desynchronize tile membership and reverse GEOID lookup. However, [ZoneSystem.md:11](../../../../Dev_ZoneSystem/ZoneSystem.md#L11) expressly permits temporary mutable references. No inspected caller mutation was established; reconcile this allowance with controller ownership and PR #27’s detached-query pattern.

**Smell judgments:** none substantiated. Useful controller delegation is intentional; geometry calculations and renderer lifecycle already have separate helpers.

**Documentation tension:** the general `Dev_` filename convention overlaps with controller-specific naming guidance. This remains unresolved, rather than a demonstrated functional defect.

## Spec

**Zero confirmed behavioral acceptance failures.** [PR #24](https://github.com/hnmarkin/flood-game/pull/24) lists systems without behavioral acceptance criteria. Completeness and scope creep therefore remain partly unknown.

**One documentation discrepancy:** [ZoneSystem.md:25](../../../../Dev_ZoneSystem/ZoneSystem.md#L25) says “`FloodDefenseBoxStamp` remains the compatibility adapter”; line 29 instructs adding ZoneController beside it. The pinned head has retired that source, consistent with the [Stage5J4 claim](../../../Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md#L3). Update the entry guide to describe current setup. This is stale documentation, **not a requirement to restore the adapter**.

Mutable sets are explicitly documented compatibility behavior. Same-size map replacement is outside the [documented fixed-map policy](../../../Records/ZoneSystem_Stage5J3A_StartupGridSafety.md#L13), so missing hot-reload support is not a justified Spec finding.

Gateway, coordinate-conversion and boundary-query claims match the visible interface. Native initialization, rendering and historical regression counts remain unverified.

## Files read and remaining edges

Read all **10 Z2 rows**: [ZoneController.cs](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs), [ZoneSystem.md](../../../../Dev_ZoneSystem/ZoneSystem.md), their metadata, and six folder metadata files. Z2 has no renamed/deleted rows.

Also read:

- [AGENTS.md](../../../../../../AGENTS.md), guidelines, Assets README, architecture, UI reference, issue/domain routing, [CONTEXT.md](../../../../../../CONTEXT.md), ADR index.
- Zone Stage5J4/Stage5J3A relevant records; Water refactor README architectural reference.
- `ZoneIndex`; relevant `ZoneOutlineRenderer` portions; hover and visibility controllers.
- Targeted callers in BarrierController, CommunicationController, ShelterCandidateResolver, EvacuationRouteGenerator and ZoneBaselineRiskController.
- Base stamp declaration through targeted `git show`, preserving deleted-source context.

Remaining edges: geometry correctness → Z1; rendering/input lifecycle → Z3; risk/flood caches → Z4/F1; placement → B1/B2; native loading and serialized setup → W1/P0/P1. Those packets are not approved here. The routed Game Water README is absent; the documented Dev reference was used.

## Public contract for the next batch

ZoneController owns the index and renderer lifetime. Queries can initialize lazily. `Configure` invalidates on reference changes; explicit invalidation/rebuild exists. Returned tile collections are live aliases; boundary lists are calculated results. Outline replacement requires readiness; clearing/visibility does not. No zone-change notification exists.

## Advisory tests and verification

Suggested cases, **not merge requirements**:

- Unit: cold/warm query purity; returned-collection mutation versus reverse lookup; configure/invalidate/rebuild consistency.
- Integration: delayed readiness; unknown GEOID preserves outlines; empty batches clear only their channel; destruction releases renderer resources.

The controller requires Unity loader/Tilemap fixtures; direct renderer construction limits substitution. Geometry already offers a deterministic testing seam.

Executed: scoped diff/caller inspection, pinned-ref checks, deleted-source inspection, scoped whitespace check, and metadata checks. All eight GUIDs have unique Assets metadata owners; the script binding was located in `PlayableTilemap`.

Not executed: compilation, Unity tests, PlayMode, import or visual checks. No files changed during the review; plan and inventory remain intact. Stopped after one focused verification pass. This Markdown file was subsequently recreated at the user’s request with the requested model label.

**Totals — Standards: 1 confirmed conflict, getter purity. Spec: 0 behavioral failures; 1 stale documentation claim. No whole-PR approval.**
