# PR24 wave 3 checkpoint

[Review plan](review-plan.md) | [Inventory](inventory.csv) | [Wave 1 prerequisites](wave1-checkpoint.md) | [Wave 2 prerequisites](wave2-checkpoint.md)

Coordinator checkpoint: 2026-11-11. Static review only. No gameplay files or tests changed; no next-wave work started.

Base: `d2956f773a717cbafa03419472bd094e6c617ea3`. Head: `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. HEAD and merge-base verified, scoped comparisons nonempty. Seven commits: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`. Existing unrelated worktree changes were left untouched.

## Scheduling and coverage

The coordinator directly assigned twelve independent axis workers with `fork_turns=none`; no supervisors or whole-wave diff worker. Each received bounded owned paths, pinned diff/commits, axis-specific standards or documented claims, and short prerequisite contracts. Standards prompts included all twelve smell heuristics, subordinate to repository rules. Scheduling: C1 pair → C2 pair → C3 pair plus independent E1 Standards; E1 Spec entered as a C3 slot freed → E2 pair → E3 pair. Maximum concurrency: coordinator plus three workers. Downstream work used completed prerequisite contracts; C3 and E1 were independent after C2. Models inherited session configuration; no new model calibration was performed or claimed.

Prerequisites consulted include [W1 Spec](W1-spec.md), [Z2 Spec](Z2-spec.md), [Z4 Spec](Z4-spec.md), [S2 Spec](S2-spec.md), [U1 Spec](U1-spec.md), and both earlier checkpoints. Static contracts were accepted without implying native verification. No standalone Communication module README was found; current source headers and narrowly relevant extraction records supplied claims. No independent acceptance spec was available; earlier PR provenance was retained rather than rediscovering the entire PR/history.

| Packet | Owned rows | Standards | Spec | Static coverage | Runtime |
| --- | ---: | --- | --- | --- | --- |
| C1 | 4 | [report](C1-standards.md) | [report](C1-spec.md) | Reviewed | Not run |
| C2 | 3 | [report](C2-standards.md) | [report](C2-spec.md) | Reviewed | Not run |
| C3 | 8 | [report](C3-standards.md) | [report](C3-spec.md) | Reviewed | Not run |
| E1 | 4 | [report](E1-standards.md) | [report](E1-spec.md) | Reviewed | Not run |
| E2 | 7 | [report](E2-standards.md) | [report](E2-spec.md) | Reviewed | Not run |
| E3 | 8 | [report](E3-standards.md) | [report](E3-spec.md) | Reviewed | Not run |

All 34 owned rows, including 18 metadata paths, have linked coverage in both axes. Coordinator read all twelve reports, inspected critical boundary source and no-finding samples, and checked GUID ownership: all 18 GUIDs have exactly one Assets metadata owner. This is not a scene-binding/import pass. Only the coordinator changed inventory statuses after this coverage check: these 34 rows are now Reviewed; 134/919 rows are Reviewed, 785 remain Pending. Reviewed denotes assessment, not resolved findings or runtime success.

Inventory audit: initial SHA256 `16b50ed9a42eaada8fba0acf79a5f453e18133ccf36c0f1701ddb83a035935c4`; final `40ac48a40b650b57a501e8119f3d20abb9dfe467fd261881433f659608ffe631`. Exactly 34 Pending→Reviewed fields changed; row order, line endings, all other fields and all other statuses were preserved. Final validation checked 370 local links across this checkpoint, the plan and twelve packet reports, including source-line bounds and Markdown heading anchors: no errors. All packet reports remain under 400 rendered words. Wave-owned source matches pinned HEAD; final tracked worktree status matches the unrelated changes observed at entry.

## Standards adjudication

Seven distinct rule/policy concern groups remain open; repeated occurrences are grouped without hiding packet ownership:

1. **C2 public mutable state, confirmed Controller rules 3/10 conflict.** [Queries:185–192](../../../Dev_CommunicationSystem/CommunicationController.cs#L185) and [DTO fields:41–46](../../../Dev_CommunicationSystem/CommunicationController.cs#L41) expose live objects/backing list. Setting active/cell fields or clearing the cast list bypasses transitions, events and lookup maintenance. No current consumer mutation was demonstrated. Preservation records do not override the gateway rules.
2. **E2 getter purity, confirmed Rule 8 conflict on the cold/fallback path.** [Public getter:636](../../../Dev_EvacuationSystem/EvacuationController.cs#L636) → [population fallback:151](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs#L151) → [baseline initialization:312–313](../../../Dev_EvacuationSystem/EvacuationRouteGenerator.cs#L312). A read can initialize caches and publish baseline notifications. Normal warm lifecycle may avoid the path; the public seam still permits it.
3. **E2 max-one selection, confirmed Rule 10 conflict under synchronous reentry.** With A selected, outer select B reaches [replacement:539–541](../../../Dev_EvacuationSystem/EvacuationController.cs#L539), removes A, and publishes [Deselected:606](../../../Dev_EvacuationSystem/EvacuationController.cs#L606). A listener reselects A before outer [AddSelectedRoute(B):379](../../../Dev_EvacuationSystem/EvacuationController.cs#L379), leaving two IDs. Current mapped summary handlers only refresh data; this is a conditional public-event path, not a reproduced scene failure.
4. **C2/E2 asset lookup, confirmed Rule 13 conflict.** Both [Communication:544–556](../../../Dev_CommunicationSystem/CommunicationController.cs#L544) and [Evacuation:892–904](../../../Dev_EvacuationSystem/EvacuationController.cs#L892) select the first loaded TileMapData through Resources. Their documented purpose includes gameplay/preview coordination, not asset selection. Wrong-map selection remains unverified. These findings were added by coordinator source inspection and identified as such in packet reports.
5. **C3/E3 legacy input, confirmed architecture disagreement.** [Communication input:22–45](../../../Dev_CommunicationSystem/CommunicationInputController.cs#L22) and [Evacuation input:32–45](../../../Dev_EvacuationSystem/EvacuationInputController.cs#L32) use legacy Input despite the [New Input System direction](../../../../Game/Core/Architecture/architecture.md#L227). No input failure was demonstrated.
6. **E3 upward callbacks, literal Rule 11/record disagreement.** [Input helper:37–46](../../../Dev_EvacuationSystem/EvacuationInputController.cs#L37) invokes facade actions supplied at [Controller:412](../../../Dev_EvacuationSystem/EvacuationController.cs#L412). The [E4 extraction contract](../../Records/EvacuationSystem_StageE4_InputPresentationExtraction.md#4-method-level-input-extraction-mapping) explicitly preserves synchronous callbacks. This conflicts with the lower-level-no-callback rule, but establishes neither stored controller ownership nor an extraction regression. Resolve the policy deliberately.
7. **Shared low naming-policy disagreement.** The [Dev filename-prefix rule](../../../../README.md#L14) conflicts with helper/source filenames. C1/C3/E1 reports document this; [Communication cleanup](../../Records/CommunicationSystem_HelperFilenameCleanup.md) and extraction records explicitly request the unprefixed names. This is one shared documentation concern, not multiple gameplay failures or authorization to rename assets.

Rules above are in [Controller Script Rules](../../guidelines.md#controller-script-rules). **Not counted as another confirmed hard breach:** the E2 reviewer classified stale Confirmed publication under Rule 12. Source confirms [Selected then optional Confirmed:387–389](../../../Dev_EvacuationSystem/EvacuationController.cs#L387) can continue after a Selected listener clears state. Rule 12 does not explicitly settle historical-transition versus current-state notification semantics. The packet preserves the reviewer classification and coordinator uncertainty; event-contract follow-up stays Pending.

Smell judgments remain separate: C1 duplicated map dimensions and E3 duplicated visibility policy are advisories. In E3, [presentation:71–78](../../../Dev_EvacuationSystem/EvacuationPresentation.cs#L71) retains all selected routes for hit testing while [visualizer:403–441](../../../Dev_EvacuationSystem/EvacuationRouteVisualizer.cs#L403) chooses one cached selected ID to draw. Invisible routes can remain hittable when multiple selections are allowed. The source behavior is confirmed; no independent acceptance rule establishes a Spec failure.

## Spec adjudication

**Zero confirmed mismatches across six packets.** This is conformance to narrow documented claims, not feature acceptance. Failed generation retaining communication statuses, unknown nonblank warning IDs, failed evacuation rebuild retaining selection/confirmation/mitigation, duplicate IDs, synchronous reentry quirks, draw/hit divergence and hidden cached redraw are explicitly preserved in the [Communication C5 record](../../Records/CommunicationSystem_StageC5_FinalArchitectureAndRetirement.md#L250) and [Evacuation E5 record](../../Records/EvacuationSystem_StageE5_FinalArchitectureAndLegacyReview.md#19-known-pre-existing-quirks-intentionally-preserved). They can conflict with Standards while matching recorded behavior. Historical “pre-existing” means pre-extraction and does not prove absence from the PR diff. Independent acceptance remains unspecified.

## Coordinator checks and actual verification

Directly traced activation → all Pending commits → event → panel; warning-button snapshot → controller warning → post-write event; Shelter OnSheltersChanged → evacuation refresh; clear-before-validation → success-only cache reconciliation; replacement/deselection and confirmation reentry; shared-capacity allocation; visible hit-test versus drawn route selection; and tooltip document retargeting. Relevant source links are above and in packet reports.

No-finding spot checks included C1 occupied-cell exclusion after ZoneController conversion and active/valid-candidate Shelter exclusions, C3 stored callback removal on disable/rebind, and E1 strict flood-threshold equality, entered-tile costs, same-cell path and absolute origin conversion. Capacity allocation shares one remaining budget per shelter ID in route order; clamped ratios are present. These targeted reads do not claim later callers fully reviewed.

One further boundary remains unresolved: [adjusted-risk calculation](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L446) reads evacuation mitigation, but a repository C# search found only the [RefreshEvacuationAdjustedRisk definition:322](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L322), no caller. Shelter changes refresh risk; evacuation-selection-driven cache freshness is not established. Z5/F1/A2 must assign the refresh owner before inferring consistent displayed risk. This is static evidence, not observed stale runtime output or an invented acceptance criterion.

Actual execution was limited to Git/source/metadata/caller inspection and artifact-link checks. Worker C# whitespace checks passed; full owned checks reported generated metadata blank-value whitespace. **No compilation, Unity import, Play Mode, native input/rendering, tests, temporary harness or stress trace ran.** Historical managed assertion counts were not rerun. Native baseline/setup remains Pending from P0/P1; no Editor-unavailability claim or runtime pass is fabricated. Advisory test ideas and seams are in packet reports and are not merge requirements.

## Pending follow-ups and next-wave contract

| Follow-up | Status | Owner / next evidence |
| --- | --- | --- |
| Cold getters, live aliases, selection/event reentry and failed-rebuild invalidation | Pending | C2/E2 policy owners; X1 focused public-seam/native traces; preserve documented behavior until intent resolved |
| Delayed readiness, disable/re-enable and stale generation targets | Pending | C2/C3/E2 lifecycle owners, P1 configured dependencies, X1 native trace |
| Risk/evacuation refresh ownership and snapshot consistency | Pending | Z5/F1/A2, with Z4/E2 contract owners; do not equate authored population with live water |
| Draw/hit agreement, hidden cached redraw, old tooltip labels/root remount and shared document competition | Pending | E3/U4, P3 bindings and X1 runtime; U2 owns mode contention |
| Asset/scene bindings, coordinate alignment and modern versus legacy water agreement | Pending | P1/P2/P3, P0 native baseline; no GUID repairs or Game writes |
| Naming, callback direction and asset-lookup policy disagreements | Pending | Relevant packet owners/DOC; no automatic refactor |
| Native compile/import, gameplay chain and load evidence | Pending | P0/P1 then X1; advisory test additions remain optional |

Small handoff to wave 4: CommunicationController is the warning/tower gateway; activation commits active/Pending before event, repeated activation reopens panel without event, repeated warnings suppress events, mode setters can notify unchanged/unready state. Tower DTOs remain live; status dictionaries copy. C3 panel is independent of U1 navigation and delegates warning writes to the gateway. Shelter exclusions use its controller's valid-candidate/placed queries.

EvacuationController owns selection/confirmation and publication; State owns route/visible/cell/ID collections, Calculator owns mitigation. E1 routes use legacy TileMapData depths, absolute cells via ZoneController, strict flood threshold, hop distance and provider order. Mitigation greedily shares shelter capacity by ID and uses authored zone population. Failed rebuild clears route data while retaining selection/confirmation/mitigation; getters and callbacks have the limitations above. U2/U3 must use controller events/queries without assuming every event means a new action, every getter is cold-safe, or hidden routes have no cached visuals. U4 must arbitrate shared tooltip documents; U5 consumes the same gateway contracts. These are handoffs only, not next-wave reviews.

Remaining inventory-owning packets: **18 Pending / 785 rows** — U2–U5, Z5, F1–F2, A2, L1–L3, A1, D1, P1–P4, DOC. P0 native and X1 remain Pending. Wave 3 stops here; no fixes or next-wave delegation. Standards: seven rule/policy concern groups plus separate advisories; most consequential conditional path is max-one reentry. Spec: zero confirmed claim mismatches; independent acceptance and runtime behavior remain unverified.
