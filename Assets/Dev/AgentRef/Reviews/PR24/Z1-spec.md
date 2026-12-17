# PR24 Z1 — Spec

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z1-standards.md)

## Review body

**0 grounded Spec findings; acceptance completeness unknown.** The available contract is [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md:13–23](../../../Dev_ZoneSystem/ZoneSystem.md#L13); the supplied PR context has no independent acceptance criteria or linked issue. No scope-creep claim is supported.

The claim “builds the GEOID-to-normalized-tile lookup” (documentation:13–15) is implemented by subtracting the compressed Tilemap origin, accepting cells inside the legacy `N × N` domain, and building both lookup directions ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs:91–123,134–157](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L91)). This assessment accepts the supplied unchanged-loader, row-flip, square-domain, and fixed-map-per-session prerequisites.

The claim “four-direction boundary tiles and edges” (documentation:17–18) matches the four membership checks ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs:6–16,45–90](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs#L6)). Inner holes and disconnected groups retain every exposed side without requiring a connected outline. Tiles sort by x/y; edges sort by orientation/x/y ([ZoneGeometry.cs:32,93–95,108–115](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs#L32); [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs:62–72](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs#L62)). Geometry does not draw, place barriers, or invoke water.

The claim “one normalized grid-line boundary” with derived legacy coordinates (documentation:20–23) matches X vertical/Y horizontal construction and `GridLine + (1,1)` ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs:11–14,38–40](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs#L11)). Edge identity uses orientation and grid line (`:43–59`), consistent with geometry deduplication.

Small contract: valid aligned legacy loader data plus terrain origin and `TileMapData.N` produce normalized zone membership; each absent cardinal neighbor produces an edge with interior/exterior tiles and map-exterior classification. Null/missing prerequisites return false after clearing. `IsLoaderReady` checks presence only ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs:21–35](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L21)); malformed dimensions/row indices, exceptional build state, and mutable-reference effects remain uncertainties without a stronger requirement. Reload synchronization is outside the supplied session contract.

Advisory native cases: permuted insertion order; a 3×3 ring (16 edges); two separated cells (8 edges); all four map borders; nonzero origins; empty/no-GEOID builds; both orientations’ legacy padding. Existing tests cover a solid square, adjacent pair ordering, an interior cell’s exterior flags, and one X-coordinate conversion; they are expectations, not execution evidence.

Actual verification: pinned HEAD/base and commit list verified; canonical eight-path three-dot diff and complete owned content read. No Unity, compilation, tests, scenes, or runtime integration executed. Native verification **Pending**. Controller lifecycle/outline expansion belongs to Z2; barrier/water handoffs belong to B1/B2 and remain **Pending** here.

## Coverage appendix

All eight owned rows are additions and were read completely, including metadata:

| Exact owned path | Coverage |
| --- | --- |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs) | Entire file, lines 1–159 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs.meta) | Entire file, lines 1–2 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs) | Entire file, lines 1–116 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs.meta) | Entire file, lines 1–2 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs) | Entire file, lines 1–79 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs.meta) | Entire file, lines 1–2 |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs) | Entire file, lines 1–74; four tests read only |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs.meta](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs.meta) | Entire file, lines 1–2 |

Secondary reads:

- [AGENTS.md](../../../../../AGENTS.md) — complete repository instructions.
- [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md) — complete general guidance.
- [Assets/README.md](../../../../README.md) — complete routing reference.
- [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md) — complete routing reference; read only.
- [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md) — complete document; claims 13–23 govern this packet.
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) — excerpts 90–128 and 200–245 only; direct readiness/build/geometry calls, not a controller review. Symbol search within [Assets/Dev/Dev_ZoneSystem/Scripts](../../../Dev_ZoneSystem/Scripts) identified those calls.
- [C:/Users/hmark/.agents/skills/code-review/SKILL.md](../../../../../../.agents/skills/code-review/SKILL.md) — complete Spec-review workflow; no Standards evaluation.

Baseline: `d2956f773a717cbafa03419472bd094e6c617ea3`; HEAD: `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Commits: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`. Diff: `git diff <baseline>...<HEAD> -- <eight owned paths above>`.
