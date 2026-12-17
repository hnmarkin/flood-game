# PR #24 Review — Batch Z2 (GPT-6-Luna)

[Review plan](../review-plan.md) | [Wave 1 checkpoint](../wave1-checkpoint.md) | [Counterpart report](Z2-review-GPT-6.1-Sol.md)

**Scope:** Z2 only. This is not a whole-PR approval.

## Standards

**Hard rule conflicts**

- `GetAllZoneTiles()` calls `EnsureZoneIndexReadyForExternalUse()`, which can rebuild and mutate the index during a read ([ZoneController.cs:103–122, 152–157](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L103)). `TryGetZoneTiles()` also uses that lazy path ([ZoneController.cs:135–145](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L135)). This conflicts with Controller Script Rule 8 in [Assets/Dev/AgentRef/guidelines.md](../../../guidelines.md): Get methods must not initialize missing data.
- Zone queries expose the index’s mutable sets: `TryGetZoneTiles()` returns a `HashSet`, while `GetAllZoneTiles()` returns a read-only dictionary whose values remain mutable ([ZoneController.cs:135–157](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L135); [ZoneIndex.cs:19, 134–142](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L19)). This conflicts with Controller Script Rule 3 in [guidelines.md](../../../guidelines.md), which keeps runtime collections under system ownership. The code labels these APIs temporary compatibility paths; current callers I sampled read or enumerate them, and I found no caller mutation.

**Possible rule conflicts**

- `TileOrigin` calls `terrainTilemap.CompressBounds()` when the index is uninitialized ([ZoneController.cs:59–71](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L59)). This mutates a Tilemap during a property read; `FloodImpactValidationWindow` reads it at line 283. Rule 8 names Get methods, so applying it to properties is an interpretation.
- `SetZoneOutline()` silently returns false for blank or unknown GEOIDs, and `SetZoneOutlines()` skips them ([ZoneController.cs:246–254, 266–283](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L246)). Controller Script Rule 9 asks Set methods to log invalid input; uncertainty remains because skipped stale requests may be expected.
- [Assets/README.md:14–15](../../../../../README.md#L14) requires `Dev_` filename prefixes. The added file is [ZoneController.cs](../../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs); the repository’s controller naming rule also calls for `XController.cs`, so the intended resolution is unclear.

**Smells:** No separate baseline smell finding. Delegation to the index and renderer is useful controller behavior, not a Middle Man smell. I found no cleanup issue in the inspected outline lifecycle.

## Spec

No independent feature spec was available: the seven commit subjects contain no issue references, PR #24 has no linked closing issue, and its description only lists systems. The supplied [Assets/Dev/AgentRef/Reviews/PR24/review-plan.md:1](../review-plan.md#L1) is a review plan; the ZoneSystem guide and stage records are documented claims, not independent acceptance criteria. Acceptance criteria for `ZoneController` behavior remain unknown. **No spec-based findings; no undocumented behavior is treated as scope creep.**

## Scope and dependencies

The checkout matched planned head `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; both pinned refs resolved and their three-dot diff was non-empty. The seven-commit range matched the plan. Only Z2 inventory rows were selected. The final diff was read before the module guide, relevant records, and callers.

Read: [AGENTS.md](../../../../../../AGENTS.md), the agent guidelines, [Assets/README.md](../../../../../README.md), architecture and domain references, the PR24 plan and Z2 inventory rows, ZoneSystem guide and selected stage records, `ZoneController`, `ZoneIndex`, `ZoneGeometry`, `ZoneOutlineRenderer`, relevant controller callers, and the Water System README for the PR #27 separation pattern. I also used `git show` on historical `FloodDefenseBoxStamp` and outline-input sources to check retired behavior.

The public dependency edges remain through `ZoneController`: barrier placement/visuals, flood impact, baseline risk, communication, evacuation, shelter, editor validation, hover input, and outline visibility. The controller itself depends on `ZoneIndex`, `ZoneGeometry`, `ZoneOutlineRenderer`, `TileMapData`, `Tilemap`, and `JsonMapLoader`. Serialized scene wiring was not checked here; that remains with the plan’s P0 integration review.

### Contract for following batches

Zone queries use normalized tile coordinates; conversion methods map them to absolute Tilemap cells, and boundary queries return normalized boundaries. The current HashSet-returning query API aliases index data. Outline setters operate by channel: a single unknown-zone request leaves the channel unchanged; batch requests skip blank/unknown GEOIDs; an empty batch clears once the renderer and map are ready.

### Advisory checks and verification

Advisory unit cases: confirm queries do not initialize or expose mutable index state; verify reads of `TileOrigin` leave Tilemap bounds unchanged; cover invalid/empty outline batches and channel preservation. An integration case could exercise renderer disposal and hover/visibility cleanup across disable and destroy. The concrete `Tilemap`/`JsonMapLoader` dependencies and Unity lifecycle make controller tests harder outside Unity; `ZoneGeometry` is already a more isolated calculation seam. These are suggestions only, not merge requirements.

Executed: ref/head checks, non-empty pinned comparison, scoped diff and caller searches, targeted historical-source reads, and read-only PR metadata lookup. No tests, compile, Unity scene checks, or gameplay runs were performed. No implementation files or tests were changed; the existing plan and inventory were preserved.

**Finding count:** Standards 5 (2 hard conflicts, 3 possible rule conflicts; worst is mutable zone-state exposure); Spec 0 (acceptance criteria unknown).
