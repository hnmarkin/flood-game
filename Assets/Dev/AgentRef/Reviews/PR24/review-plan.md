# PR #24 review and stress-test plan

[Handoff prompts](handoff-prompts.md) | [Inventory](inventory.csv) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Wave 2 checkpoint](wave2-checkpoint.md) | [Wave 3 checkpoint](wave3-checkpoint.md) | [Wave 4 checkpoint](wave4-checkpoint.md) | [Wave 5 checkpoint](wave5-checkpoint.md) | [Wave 6 checkpoint](wave6-checkpoint.md) | [Wave 7 checkpoint](wave7-checkpoint.md) | [Wave 8 checkpoint](wave8-checkpoint.md)

Planning snapshot: 2026-11-06. This is a decomposition and reconnaissance report, not a completed review or a merge recommendation. All batches in [inventory.csv](inventory.csv) start Pending. Only agent-support documentation has been created in this pass.

## Agreed scope and pinned comparison

- Review [PR #24](https://github.com/hnmarkin/flood-game/pull/24) against current `main`, covering the entire diff. Give BarrierSystem, CommunicationSystem, EvacuationSystem, Shelter, UINavigation, ZoneSystem and their scattered dependencies extra scrutiny.
- `origin/main`: `d2956f773a717cbafa03419472bd094e6c617ea3`.
- PR/local HEAD: `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`.
- The merge-base equals the pinned main commit. Canonical diff at planning time: `git diff origin/main...HEAD`. Reproducible equivalent: `git diff d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`.
- Commit range: `git log origin/main..HEAD --oneline`: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`. Review the final diff first; consult intermediate commits only to answer a specific question about intent or retirement.
- [PR #27](https://github.com/hnmarkin/flood-game/pull/27) is the architectural reference, not the Git comparison point or a feature spec. Its merged water implementation already exists in this comparison's base.
- Do not add unit tests or make new tests a merge requirement. Record proposed tests and the seams they need. Existing tests can be inspected and optionally run during later verification. No Unity tests or gameplay stress tests were run in this planning pass.
- Read [Assets/Game](../../../../Game) as needed; never write there. Any later scene experiments belong in an explicitly chosen [Assets/Dev](../../..) scene and must account for the repository's shared-folder restrictions.

## What is actually in the diff

Git reports **919 changed paths, 82,566 insertions and 13,534 deletions**. C# accounts for **99 changed paths, 23,252 inserted and 2,178 deleted lines**, including deleted files and unchanged-content renames. This is considerably less source to read than the total diff suggests, but unchanged callers and serialized integration still matter.

There are 476 metadata paths, 137 PNGs, 84 Markdown paths, 42 `.asset` files, 27 UXMLs, 27 stylesheets, six prefabs and two scenes. [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity) and [MapDefTest.asset](../../../../Game/Features/LegacyWaterSystem/MapDefTest.asset) account for substantial serialized bulk. Do not spend a code-review context reading their complete YAML.

[inventory.csv](inventory.csv) assigns **every changed path exactly one primary batch**, with old paths for renames, Git change status, added/deleted lines, verification method and a Pending status. Primary ownership prevents duplicate reviews; a caller may still be a secondary read in several batches. Metadata ownership follows the associated source where possible. P0 and X1 below are cross-cutting checks, not additional inventory owners.

Two priority-folder test files already exist: [BarrierPlacementStateTests.cs](../../../Dev_BarrierSystem/AutomatedTesting/EditMode/Editor/BarrierPlacementStateTests.cs) has three `[Test]` methods and [ZoneGeometryTests.cs](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs) has four. This does not establish discovery or execution. The water test suites are inherited from the base. Historical test totals in logs are not fresh results.

## Standards and reference reading

Read these once per independent review session, then cache a short rule summary:

1. [AGENTS.md](../../../../../AGENTS.md) and [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), especially Controller Script Rules and Event Subscription Rules.
2. [Assets/README.md](../../../../README.md) and [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md).
3. [Assets/Dev/AgentRef/UIArchitectureReference.md](../../UIArchitectureReference.md) for presentation, input and navigation batches.
4. [docs/agents/issue-tracker.md](../../../../../docs/agents/issue-tracker.md), [docs/agents/domain.md](../../../../../docs/agents/domain.md), root [CONTEXT.md](../../../../../CONTEXT.md) and [docs/adr/README.md](../../../../../docs/adr/README.md). The glossary and ADR index are currently placeholders; do not invent decisions.

The routed `Assets/Game/Features/WaterSystem/README.md` is absent in this checkout. Use the existing [Assets/Dev/WaterSystemRefactor/README.md](../../../WaterSystemRefactor/README.md), its current scripts and [AutomatedTesting/WaterTestRunbook.md](../../../WaterSystemRefactor/AutomatedTesting/WaterTestRunbook.md) as water-reference sources; record the routing discrepancy. This is sufficient for a read-only plan, not authorization to change the routing or Game files.

Read PR #27 for the pattern: controller owns validated external requests, runtime state has a clear owner, calculation code has focused inputs, authored data is distinct from live state, rendering is separate, projections are detached/read-only, and lifecycle notifications have cleanup. Do not impose water-specific types or the water system's own migration restrictions on every other feature. Thin controller delegation is intentional architecture, not automatically a Middle Man smell.

Use the following small module entry sets, rather than loading every chronological log:

| Area | First guide | Latest useful records under [Assets/Dev/AgentRef/Records/](../../Records) |
| --- | --- | --- |
| Barrier | [Dev_BarrierSystem/Scripts/BarrierSystem/BarrierSystem.md](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierSystem.md) | [2026-10-12-barrier-controller-stage-2.md](../../Records/2026-10-12-barrier-controller-stage-2.md), then relevant Zone Stage5I / Stage5J retirement sections |
| Zone | [Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md) | [ZoneSystem_Stage5J4_FinalLegacyRetirement.md](../../Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md), [ZoneSystem_Stage5J3A_StartupGridSafety.md](../../Records/ZoneSystem_Stage5J3A_StartupGridSafety.md); trace earlier stages only for unresolved claims |
| Shelter | [Dev_Shelter/Shelter.md](../../../Dev_Shelter/Shelter.md), [ShelterSystemRefactor.md](../../../Dev_Shelter/ShelterSystemRefactor.md) | [ShelterSystem_StageS4_LegacyScriptRemoval.md](../../Records/ShelterSystem_StageS4_LegacyScriptRemoval.md); S1/S2 for DTO/resource-bar migration if needed |
| Communication | No module README found | [CommunicationSystem_StageC5_FinalArchitectureAndRetirement.md](../../Records/CommunicationSystem_StageC5_FinalArchitectureAndRetirement.md); C2/C4 only for a specific ownership or API question |
| Evacuation | No module README found | [EvacuationSystem_StageE5_FinalArchitectureAndLegacyReview.md](../../Records/EvacuationSystem_StageE5_FinalArchitectureAndLegacyReview.md); E2/E3/E4 for algorithm/state/presentation details |
| UI navigation | [Dev_UINavigation/Dev_Setup.md](../../../Dev_UINavigation/Dev_Setup.md) | [2026-10-14-ui-navigation-stage-1.md](../../Records/2026-10-14-ui-navigation-stage-1.md) |
| Flood validation | Current Flood controller/validator | [2026-10-12-flood-impact-validator.md](../../Records/2026-10-12-flood-impact-validator.md) |

Paths beginning `Dev_` in this table are relative to [Assets/Dev/](../../..). Records describe intent and historical observations. Current code and serialized files decide what is actually present. Barrier and Zone guides still describe a compatibility stamp that has since been deleted; Evacuation E5 also contains obsolete file locations.

## Review order and manageable batches

First do **P0**, then the foundation **W1 -> Z1 -> Z2 -> Z3 -> Z4**. Review Barrier, Shelter, Communication and Evacuation from their logic toward their controller and presentation, following the prerequisites below. UI navigation can proceed once its current Actions integration has been mapped. Then finish supporting batches, asset/configuration batches and **X1**.

The table gives current C# line counts, including existing/renamed content, to estimate context size. These are not token estimates. Exact changed paths come from the CSV. Typical sessions own 1-5 source files and approximately 400-1,400 current lines. Split a large controller by method groups while retaining one ownership record. A1 is slightly larger and can split panel behavior from advisor/toast integration.

| Batch | Primary code or content | Current C# lines | Prerequisite / main review question |
| --- | --- | ---: | --- |
| P0 ([Standards](P0-standards.md), [Spec](P0-spec.md)) | Cross-cutting baseline, GUID/script bindings and scene composition | — | Start here; distinguish PR regressions from main/package/built-in references |
| W1 ([Standards](W1-standards.md), [Spec](W1-spec.md)) | [JsonMapLoader](../../../Scripts/MapLoader/JsonMapLoader.cs), [WaterSimulator](../../../../Game/Features/LegacyWaterSystem/WaterSimulator.cs), [IBarrierProvider](../../../Scripts/Flood/Interface/IBarrierProvider.cs) | 1,049 | Map readiness, coordinate systems and active legacy/new water owner |
| Z1 ([Standards](Z1-standards.md), [Spec](Z1-spec.md)) | [ZoneIndex](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs), [ZoneGeometry](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs), [ZoneBoundaryEdge](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs), existing geometry tests | 428 | W1; deterministic topology and coordinate contracts |
| Z2 ([Standards](Z2-standards.md), [Spec](Z2-spec.md)) | [ZoneController](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) | 495 | Z1; public gateway, getter purity, live collections and invalidation |
| Z3 ([Standards](Z3-standards.md), [Spec](Z3-spec.md)) | Zone renderer, hover, visibility and outline request DTOs | 587 | Z2; channel ownership, rendering and input isolation |
| Z4 ([Standards](Z4-standards.md), [Spec](Z4-spec.md)) | [ZoneBaselineRiskController](../../../Scripts/Zones/ZoneBaselineRiskController.cs) | 1,050 | W1/Z2; baseline/projection inputs, invalidation and numerical rules |
| B1 ([Standards](B1-standards.md), [Spec](B1-spec.md)) | [BarrierController](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs), placement state, existing state tests | 963 | Z2; whole-boundary validation and authoritative commit/events |
| B2 ([Standards](B2-standards.md), [Spec](B2-spec.md)) | Barrier physics adapter, placement input, visuals | 389 | W1/Z3/B1; water registration, reset and partial failure |
| S1 ([Standards](S1-standards.md), [Spec](S1-spec.md)) | Shelter candidate resolver and definition/types | 1,016 | Z2/Z4; candidate eligibility, ranking and deterministic grouping |
| S2 ([Standards](S2-standards.md), [Spec](S2-spec.md)) | Shelter controller, state, metrics, placement and placed DTO | 1,304 | S1; validation, capacity/population arithmetic and mutation ownership |
| S3 ([Standards](S3-standards.md), [Spec](S3-spec.md)) | Shelter presentation and placement input | 619 | S2/Z3; ghosts/outlines/cancellation without gameplay rules |
| C1 | Communication tower generator and state | 633 | Z2/Z4/S2 contracts; placement and status preservation/cleanup |
| C2 | [CommunicationController](../../../Dev_CommunicationSystem/CommunicationController.cs) | 558 | C1; validated transitions, readiness, counts and post-commit events |
| C3 | Communication panel, presentation, input and tower visuals | 1,329 | C2/U1 contracts; UI queries, hit tests and handler cleanup |
| E1 | Evacuation pathfinder and route generator | 689 | W1/Z2/Z4/S2/C2 contracts; traversability, costs and tie-breaking |
| E2 | Evacuation controller, state and mitigation calculator | 1,373 | E1; selection/confirmation, allocations and safe event ordering |
| E3 | Evacuation input, presentation, route visualizer and tooltip | 1,008 | E2/Z3; visual/hit-test agreement and shared-tooltip ownership |
| U1 ([Standards](U1-standards.md), [Spec](U1-spec.md)) | Namespaced UI manager, panel IDs, two popup controllers, shared UI root | 485 | Z3 contract/U2 callsites; stack, focus, event propagation and remount |
| U2 | [ActionsPanelController](../../../Scripts/PanelController/ActionsPanelController.cs), legacy [PreparationCardsController](../../../Scripts/Main_UI/UI_Controller_Scripts/PreparationCardsController.cs), [cards.json](../../../cards.json) | 1,148 | B1/S2/C2/E2/U1; mutually exclusive tools and migration fallback |
| U3 | [InventoryToolsController](../../../Scripts/Main_UI/UI_Controller_Scripts/InventoryToolsController.cs), resource-bar runtime | 1,056 | S2/C2/E2/W1; authoritative counts, population and scene bootstrap |
| Z5 | [HighRiskManager](../../../Scripts/Zones/HighRiskManager.cs), [FloodImpactOverlayManager](../../../Scripts/Flood/FloodImpactOverlayManager.cs) | 899 | Z3/Z4/F1; shared Actions subtree and overlay visibility ownership |
| F1 | Flood impact, legacy damage calculator, damage panel and document toggle | 1,305 | W1/Z4/S2/E2; water-source agreement and mitigation accounting |
| F2 | Editor-only flood validation window | 788 | F1/Z2; independent oracle, PASS/FAIL/UNAVAILABLE and read-only sampling |
| U4 | Map/hover tooltips, ZoneInfo toggle, global HUD and zone toast | 1,278 | Z2/Z4/F1/C2/E2; selection consistency and presenter boundaries |
| U5 | Collapsible panels, alerts, shared button/cursor helpers, camera | 907 | U1/U2; scoped bindings, input ownership and cleanup |
| L1 | Intro/outro sequence and UI visibility groups | 986 | U1/U2/F1; phase/flow owner, popup closure, competing subscriptions |
| L2 | Menu/scenario intro, fade, typewriter and display-ID formatter | 1,094 | L1; cancellation, repeated transitions and deterministic teardown |
| A1 | Advisor controllers/link plus moved NPC popup/toast scripts | 1,522 | A2/U1/L1; controller-only gameplay reads and UI ownership; Game read-only |
| A2 | [GameStateSummaryBuilder](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs) | 887 | All six public contracts/F1; consistent snapshots and event fan-out |
| L3 | Weather sequence plus moved weather-flow/lightning scripts | 843 | L1/W1; flow/time ownership, repeated activation and cleanup |
| D1 | Deleted scripts, moved scoring controller and remaining folder-retirement metadata | 715 retained | All relevant replacements; lost behavior, callback migration and GUID identity |
| P1 | Changed scenes and prefabs with their metadata | — | Start bindings in P0; finish after code owners confirm Inspector contracts |
| P2 | Legacy map/terrain assets, Dev tilemaps and model data | — | W1/B2/Z2; dimensions, origins, terrain variants and data consistency |
| P3 | UI templates/styles, sprites, fonts, animation/media and panel settings | — | Owning UI packets; resolve GUID/resource paths, binding names and imports |
| P4 | Project/user settings, external folder metadata, solution, crash/merge artifacts | — | Review semantics and repository relevance; do not silently exclude churn |
| DOC | AgentRef records and mockup | — | Index chronology and validate relied-on claims; historical logs are not execution evidence |
| X1 | Cross-cutting gameplay and stress checks | — | After owners finish; execute focused seam scenarios below |

These are review sessions, not a demand for a separate refactor or PR per row. A prerequisite often means importing a short, agreed interface summary rather than rereading its implementation. Z5/F1 and A1/A2 references are callsite context, not a claim that the current scene has an acyclic runtime dependency graph.

## Orchestrated waves: 35 packets do not require 35 chats

One coordinator can schedule all packets through sub-agents. Use eight wave checkpoints, with the option of starting a fresh coordinator conversation at a checkpoint using saved reports. Separate chats per packet are unnecessary. Workers keep bounded contexts; the coordinator retains the inventory, public-contract summaries, open dependency questions and adjudicated findings.

| Wave | Scope | Packets |
| --- | --- | --- |
| [1](wave1-checkpoint.md) | Scene baseline, map/zone/risk foundations, navigation contract | P0, W1, Z1-Z4, U1 |
| [2](wave2-checkpoint.md) | Barrier and Shelter | B1-B2, S1-S3 |
| [3](wave3-checkpoint.md) | Communication, then Evacuation | C1-C3, then E1-E3 |
| [4](wave4-checkpoint.md) | Actions, inventory, resource bar, tooltips and shared HUD | U2-U5 |
| [5](wave5-checkpoint.md) | Flood/risk integration, validator and summary | Z5, F1-F2, A2 |
| [6](wave6-checkpoint.md) | Intro/outro, menu, advisor and weather | L1-L3, A1 |
| [7](wave7-checkpoint.md) | Scene/asset completion, deletions, settings and documentation | D1, P1-P4, DOC |
| [8](wave8-checkpoint.md) | Cross-system runtime and stress evidence, final coverage reconciliation | X1 |

These waves assign all 35 inventory-owning packets once. P0 and X1 remain cross-cutting. Asset/metadata concerns discovered earlier should be investigated immediately by their owners rather than postponed to wave 7. Early packets can read later-owned callers for interface context without claiming those callers reviewed. In particular U1 reads Actions callsites in wave 1; U2 receives the complete gameplay contracts in wave 4. Wave 3 respects Communication-before-Evacuation dependencies.

Use a flat worker structure. In this session the concurrency limit is four agents total, including the coordinator. The code-review skill's Standards and Spec reviewers occupy two worker slots for a packet; the remaining slot can handle a truly independent narrow check. Do not add per-system supervisors that then wait for more children. Available concurrency in another session may differ.

After each packet, save a compact report under this review directory containing: paths assessed, contract/state owner, separate Standards and Spec findings, advisory tests, actual verification and unresolved external edges. Only the coordinator updates shared inventory statuses. It validates findings against current source, resolves duplicate reports, follows edges between packets and reads critical boundary code directly. A worker's summary alone does not establish completeness, and an absence of findings should still receive risk-based spot checks. Workers do not change gameplay code or create tests.

Suggested model allocation is a judgement for this workload, not a measured repo benchmark: use GPT-6-Luna high/xhigh for clear leaf packets, and a stronger model such as GPT-6.1 Sol high/xhigh for orchestration and difficult state/lifecycle/cross-system reasoning. Reserve stronger direct inspection for at least Z2, B1/B2, S2, C2, E1/E2, U1 and F1, including samples of packets where Luna reports no findings. Higher reasoning effort alone does not establish equivalent defect-detection quality. Calibrate on Z2 and E2 with independent Luna/Sol passes before choosing the final allocation. Model choices are recommendations; this planning pass has not changed configuration or started those reviews.

Official guidance positions [Luna for narrower sub-agent work and Sol for demanding multi-step work](https://learn.chatgpt.com/docs/agent-configuration/subagents). It also notes that sub-agents consume additional tokens; this arrangement primarily reduces the human coordination burden and keeps context focused. Bound file reads, avoid repeated full-log ingestion, and do not launch several reviewers over the same entire wave. See the [model catalog](https://developers.openai.com/api/docs/models) for current supported reasoning settings. No exact token savings or review-accuracy guarantee is claimed.

## Method for every priority batch

1. Read only its entry guide/latest relevant record and CSV-owned diff. Summarize claimed behavior and classify uncertainty before reading helpers.
2. Trace external calls in both directions. Record each public request/event, who mutates state, and whether any caller reaches directly into an internal tracker, resolver, runtime collection or renderer. Public immutable value records and authored definitions can be legitimate contracts; a `Controller` suffix alone proves nothing.
3. Check invariants: side-effect-free Get methods, input validation before mutation, normal gameplay rejection as a result, invariants enforced at the public boundary, state committed before success events, and helpers not calling upward into the controller. Trace event handlers synchronously for re-entry.
4. Check lifecycle: references ready before use, missing/unready dependencies, reload/reset, OnEnable/OnDisable subscription symmetry, static reset, object destruction and duplicate runtime discovery/creation. Separate initialization coordination from notification events.
5. Check concern ownership: algorithms should not select scenes or bind UI; presenters should not own resource, risk, warning or mitigation rules. Record any main/module-guide disagreement explicitly.
6. Keep Standards and Spec reports separate. A hard rule breach cites the rule and current file/line; a Fowler smell is a judgement call, subordinate to the repository. A Spec finding cites a real requirement or a clearly labeled documented behavior claim. Sparse specs do not justify declaring unrelated changes scope creep.
7. Record focused future tests, which public seam would exercise them and whether the seam is currently feasible. Finish with exact files read, unresolved edges, and tests actually run versus suggested. Hand the next batch a small contract summary, not the entire transcript.

## Advisory test notebook for the six priorities

No test implementation is requested. Unit cases below should generally target deterministic helpers or public controller seams; MonoBehaviour/Tilemap/input/subscription behavior belongs in integration or Unity PlayMode notes. If a useful deterministic seam does not exist, record the obstruction without undertaking a refactor.

| Area | Proposed deterministic/unit cases | Proposed lifecycle/integration/stress cases |
| --- | --- | --- |
| Zone | Empty/single/adjacent/disconnected zones; concave shapes and holes; duplicate tiles/GEOIDs; all four boundary directions; negative/nonzero origins; stable ordering; invalid dimensions; returned collection mutation and cache invalidation | Loader ready before/after enable, timeout/recovery, same-size map replacement and dimension change; overlapping outline channels; rapid hover and enable/disable; getter calls leave state/events unchanged |
| Barrier | Duplicate placement, count/limit edges, padded legacy grids versus normalized water coordinates, interior/exterior edges, invalid boundary fails before writes, committed-zone/event counts | Deliberate partial registration; water reset/reinitialize after placement; cancel during readiness wait; repeated build-mode entry; repeated scene sessions with domain reload disabled; no automatic simulation start |
| Shelter | Empty/flooded/excluded candidates; stable score ties and grouping; unknown zone/type; duplicate tile; capacity exhausted; zero population; overlapping shelters; mitigation = capacity coverage x safety x route accessibility with rounding/clamps | Ghost preview versus committed eligibility, map origin alignment, switch/cancel tool, refresh after water/risk change, direct DTO mutation attempt, repeated enable/reset and event counts |
| Communication | Deterministic tower placement; nonzero/negative origins; shelter exclusion; empty/unknown GEOIDs; Unreached/Pending/Warned transitions; repeated warning/activation; stale statuses after cleared/failed generation | Delayed readiness, disable/re-enable, map reset, panel opened before generation, stale hover selection, repeated panel rebuilds and duplicate callback detection |
| Evacuation | Unreachable and zero-length routes; strict flood thresholds; costs and equal-cost ties; duplicate IDs; shared shelter capacity; selection limits; zero population and mitigation bounds; invalid/failed rebuild | Select/confirm while dependencies refresh; synchronous event re-entry; stale selection cleanup; route rendering and hit testing use the same visible set; shared-tooltip retargeting; large route sets |
| UI navigation | Open versus visible state; duplicate open; typed context rejection; ExtraInfo auto-opens parent; closing parent removes descendants; popup instances retained | Both X/CLOSE paths, focus restoration, stop info-click bubbling to card; modal input blocking; document recreation; disable/re-enable; intro/score while popup open; both legacy Preparation controllers; same-order advisor overlap; narrow resolutions |

## P0: early evidence and runtime baseline

- Pin the two SHAs and record Unity `6000.0.63f1`, package manifest and active scene. Check import/compile in the intended Editor before spending many review sessions on an unusable scene. Do not treat `dotnet test` returning success without Unity-discovered tests as native test coverage.
- Compare changed scenes/prefabs and deleted/renamed scripts against main using GUIDs and fileIDs. Resolve project metadata, installed package metadata and Unity built-ins before calling a reference missing. Inspect active component bindings and Inspector values in Unity where available. Do not repair GUIDs by guessing.
- Evacuation E5 historically reports seven enabled unresolved `PlayableTilemap` script records. This pass's limited scan only compared scene references with tracked C# metadata; it also sees package/built-in references and cannot independently confirm seven actual missing components. Establish current status and which bindings, if any, were introduced by PR #24 versus main. Historical 'pre-existing' means pre-refactor-stage, not necessarily pre-PR.
- The documented `Dev_UINavigation/Scenes/Dev_UINavigation.unity` validation scene is absent. Decide a disposable Dev validation scene before runtime UI checks. Inspect Game scenes read-only and keep their serialized source untouched.
- Identify which water implementation each active consumer uses. PR #27's modern WaterController coexists with legacy WaterSimulator; resource bar and damage paths still name the legacy component. Record configured versus discovered instances, active state, and coordinate units before interpreting gameplay numbers.
- Establish one repeatable, small gameplay trace: map ready -> baseline risk -> barrier -> shelter -> communication -> evacuation -> water step -> flood impact -> summary/UI. Record expected event order and snapshots through public seams. This becomes X1's repeatable reference.

## X1: focused cross-system stress plan

Run only after the relevant review batches establish the contracts. Prefer a small reproducible case first, then scale the exact same case. Use existing tools/seams rather than adding test code as part of this review.

| Trace | Stimulus | Observe |
| --- | --- | --- |
| Initialization | Consumers enabled before loader readiness; disable/re-enable during wait; retry after failure | No phantom ready/success event, duplicate controller, stale map cache or stranded tool mode |
| Complete action chain | Barrier -> shelter -> communication -> route select/confirm -> flood step | One commit/event per successful action; consistent population/capacity/mitigation across flood, summary, advisor and resource bar |
| Reset | Reset water after barrier placement; replace same-size and different-size map data; reload scene | Explicitly documented persistence/invalidation; no stale physics, statuses, routes, tooltips or old event subscribers |
| Tool/popup contention | Rapidly switch barrier/shelter/evacuation/communication; open ExtraInfo; Escape; intro/score transition | One authoritative tool owner, correct modal blocking, no leaked previews, duplicate callbacks or hidden active input |
| Failure/re-entry | Invalid request, failed route/tower rebuild, partial barrier registration, callback reading state immediately | No falsely committed state; observer sees coherent state; partial side effects described with recovery limitations |
| Load | Increase zone/tile counts, candidate shelters, towers and route counts while repeating refresh/hover | CPU time, allocations, frame spikes, refresh/event counts and object counts; stable counts after repeated cycles |

For a controlled load comparison, use the same machine, Editor/player mode, map, seed/settings, warm-up and action trace on main and PR. Record absolute metrics and deltas; no FPS/memory acceptance target has been supplied. Main may lack new features, so compare shared operations directly and report new-feature scaling separately. If Editor execution, data, or a required seam is unavailable, state exactly what remains unverified rather than manufacturing pass/fail results.

The existing [FloodImpactValidationWindow](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs) may help sample expected water/zone values, but F2 must first establish that it is independent enough to serve as an oracle and does not mutate gameplay. Do not infer correctness by comparing two displays backed by the same incorrect calculation.

## Standards

Bounded parallel reconnaissance identified four rule conflicts for later adjudication; these are not an exhaustive defect list:

- [Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs:152-155](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L152): `GetAllZoneTiles()` calls readiness logic that can rebuild the index. Controller rule 8 prohibits initialization/mutation in Get methods. This is the clearest direct rule conflict.
- [Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs:666-681](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L666): direct toast/HUD updates conflict with Controller rule 13 and architecture/UI separation. Its module guide explicitly assigns this UI ownership, so the documentation disagreement must be resolved deliberately.
- [BarrierController.cs:10](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L10): static `OnAllZoneBarriersPlaced` lacks an explicit publisher reset path, contrary to Event Subscription rule 5. Existing subscriber cleanup does not itself provide a publisher reset.
- The Barrier, Communication, Evacuation and Zone input helpers use legacy `UnityEngine.Input` despite the architecture's New Input System direction. Project settings permit both; this is architectural debt, not demonstrated input failure.

No Fowler smell was asserted from this reconnaissance. Required controller delegation must not be penalized as Middle Man merely for being a gateway.

## Spec

No independent acceptance spec was found in the seven commit messages or supplied PR body. PR #24 lists six new systems but has no behavioral criteria. Module guides and LLM records supply behavior claims to verify, not proof of completeness or grounds to infer scope creep. There are **zero confirmed Spec findings** from this planning scan; feature acceptance remains partly unspecified.

Useful claims to validate include shelter candidate eligibility and mitigation arithmetic; communication warning states; evacuation selection/confirmation and route accessibility; and the navigation guide's precise open/visible/focus semantics. Historical Communication/Evacuation managed replay counts rely on temporary external harnesses and are not reproducible repository suites or fresh results.

Reconnaissance summary: **Standards: 4 rule conflicts, clearest is the mutating Zone getter. Spec: 0 confirmed findings; independent behavioral acceptance criteria remain unavailable.**

## Markdown links for review artifacts

All saved reports, checkpoints and review instructions must be navigable in VS Code's Markdown preview. Use standard Markdown links with forward-slash paths relative to the containing Markdown file. Use plain-text link labels and percent-encode spaces in targets. Link cited source files, standards, module guides, records, inventory and existing prerequisite reports; retain the original citation text and line ranges in the label. Source-line targets use `#L123` for the first cited line, for example `[BarrierController.cs:10](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L10)`. Markdown section links use heading anchors instead.

Add a compact navigation row after each report title linking to this plan, its wave checkpoint and its counterpart Standards/Spec report when those files exist. Checkpoints link to this plan and their packet reports. Expand grouped path lists when individual links are needed. Resolve abbreviated filenames and citation aliases against the report's file list, inventory and checkout before linking. Link deleted source to its verified pinned GitHub revision; keep absent or ambiguous paths as plain text and identify the limitation. Keep commands and copyable prompt bodies intact; prompts must instruct reviewers to follow this section when saving artifacts.

Before handing off, verify that every local link resolves from its containing file, source-line anchors are within the target file and Markdown heading anchors exist. Preserve findings, review statuses, pinned revisions and runtime-verification claims during link-only edits.

## Completion and handoff

Use [handoff-prompts.md](handoff-prompts.md) to start one bounded batch. Give the two review axes separate context as required by the invoked code-review skill, and keep their reports separate. Read the CSV to select files; do not paste the full CSV or diff into each prompt.

A batch is reviewed when its owned code/content has been assessed by the appropriate method, relied-on documentation claims have been checked, external edges are assigned, findings have citations, and advisory tests are recorded. Running future unit tests is not a completion condition. Runtime status is a separate field: not run / blocked with reason / observed pass / observed failure, with environment and reproduction details.

Update each inventory row only after the relevant evidence exists. Retain primary ownership if a batch is split into sub-sessions. Finish the whole effort by reconciling all 919 rows, resolving duplicate/omitted coverage, completing P1-P4/D1/DOC, reporting P0/X1 evidence and clearly listing any unverified runtime behavior. Approval or a merge decision belongs to a later review, not this planning document.
