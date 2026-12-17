# PR24 wave 1 checkpoint
[Review plan](review-plan.md) | [Counterpart report](wave2-checkpoint.md)

Coordinator record, 2026-11-07. Wave 1 static review complete. Review artifacts only; no gameplay changes or tests created. Stopped at this checkpoint; no next-wave packet was started and no code was fixed automatically.

Pinned base: `d2956f773a717cbafa03419472bd094e6c617ea3`.
Pinned head: `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`.
HEAD and merge-base match. Read-only `gh pr view 24` independently confirmed both SHAs, a six-system-only description, and no linked closing issue. Feature acceptance is partly unspecified. Module guides and records are claims, not independent acceptance or fresh runtime evidence.

## Scheduling and evidence

The coordinator directly assigned independent Standards and Spec workers with `fork_turns=none`, bounded paths, seven commit IDs, axis-specific sources, and prerequisite contract summaries. Every Standards worker received all twelve smell heuristics; repo rules override those judgements. No intermediate supervisors or whole-wave diff worker were used. Only this coordinator changes inventory status.

Completed scheduling: P0 pair → W1 pair → Z1 pair → Z2 pair; after its agreed contract, Z3's pair and independent Z4 Standards shared the three worker slots. Z4 Spec started when Z3 Standards finished. U1 Standards started after Z3 completed and the coordinator had mapped U2 callsites; U1 Spec started when Z4 Standards finished, overlapping U1 Standards. Native P0 is Pending; accepted prerequisites are explicitly static contracts, not an assertion of usable Unity runtime. Every packet had separate, overlapping Standards and Spec workers; concurrency never exceeded coordinator plus three workers.

Existing [Z2 review, GPT-6.1-Sol](model-test/Z2-review-GPT-6.1-Sol.md) and [Z2 review, GPT-6-Luna](model-test/Z2-review.md) were read by the coordinator as calibration only. Fresh Z2 workers did not receive their conclusions. The coordinator corrected the W1 handoff to include all four rename-source paths: loader/interface source and metadata are R100, with unchanged blobs/GUIDs. Initial addition-based claims were corrected before coverage acceptance.

Initial inventory SHA256: `166d8d18875f5082ed91ce599bef3f337f16328ec65c659b9982e0ec323919f1`. Total 919 unique rows; wave 1 owns 54 rows. After checking all fourteen axis reports and their coverage, the coordinator changed exactly those 54 statuses from Pending to Reviewed; all other fields, row order, line endings, and 865 Pending rows were preserved. Final inventory SHA256: `e96c3d2abc1dff446d5e318df00be35c918b61ee9e7116285bfa95db8cb3b06c`. P0 is cross-cutting and owns no CSV rows. The coordinator inspected all 32 wave-owned metadata files: every GUID has exactly one Assets metadata owner. This establishes local identity uniqueness, not native import or every serialized reference.

## Coverage

| Packet | Owned rows | Standards | Spec | Static coverage | Native verification |
| --- | ---: | --- | --- | --- | --- |
| P0 | — | [report](P0-standards.md) | [report](P0-spec.md) | Reviewed, bounded baseline | Pending P1/X1 |
| W1 | 7 | [report](W1-standards.md) | [report](W1-spec.md) | Reviewed | Not run; Pending P1/X1 |
| Z1 | 8 | [report](Z1-standards.md) | [report](Z1-spec.md) | Reviewed | Not run |
| Z2 | 10 | [report](Z2-standards.md) | [report](Z2-spec.md) | Reviewed | Not run |
| Z3 | 10 | [report](Z3-standards.md) | [report](Z3-spec.md) | Reviewed | Not run |
| Z4 | 2 | [report](Z4-standards.md) | [report](Z4-spec.md) | Reviewed | Not run |
| U1 | 17 | [report](U1-standards.md) | [report](U1-spec.md) | Reviewed | Not run |

Reviewed means the packet's owned content and relevant claims were inspected, findings checked, external edges assigned, and advisory cases recorded. It does not mean defects were fixed or runtime passed. Required future work stays Pending with its owner.

Remaining inventory-owning packets: **29 Pending / 865 rows** — B1–B2, S1–S3, C1–C3, E1–E3, U2–U5, Z5, F1–F2, A2, L1–L3, A1, D1, P1–P4, DOC. Cross-cutting P0 native baseline and X1 runtime/stress remain Pending. No native pass is attached to any Reviewed row.

| Packet | Standards finding occurrences | Spec findings |
| --- | ---: | ---: |
| P0 | 1 static asset-resolution group; not a documented rule breach | 0 |
| W1 | 0 new confirmed; inherited observations only | 0 |
| Z1 | 1 low filename convention conflict | 0 |
| Z2 | 1 getter-purity breach | 1 stale setup claim |
| Z3 | 2 input/prefix conflicts | 0; conditional advisory |
| Z4 | 3 presentation/numeric/prefix conflicts | 0; conditional advisories |
| U1 | 1 callback/invariant conflict | 1 conditional public-parent contract failure |
| Total | 9 occurrences: 8 documented conflicts + 1 static asset group | 2 |

The prefix convention is repeated in three packet reports and is one shared policy concern; occurrences remain visible rather than implying three different runtime defects. Advisory smell judgments and acceptance-unknown edges are not included in these totals. Axes remain independent: U1's overlapping source path supports different Standards and Spec claims, and neither cancels the other.

## Standards adjudication

- **P0 asset resolution, confirmed static finding; no explicit rule breach asserted:** four enabled script records in PlayableTilemap have GUIDs without repository owners, absent from base: `c32d7337dc7a94591bd7e955b4968ba4` (line 1314, component 434996196), `94259d23cf9f043cd96b10d0e72dbb21` (4160, 748270052), `b516d3fb7dd444b769132f5e17485a7e` (26422, 1420635163), `3a49d09d23d6483fb909c984ac5131dd` (26605, 1434780123). Coordinator independently checked base occurrence=0/head=1, missing Assets metadata, and active named GameObjects. P0 checked matching sibling package metadata, resolving package identities separately. These are not an Editor-confirmed missing-component count. P1/S2/S3/U1/P3 must establish intended components; never guess replacement GUIDs. Three other unresolved GUIDs predate the PR.
- **Z1 low, non-runtime convention breach:** four added helper/test filenames lack `Dev_` required by [Assets/README.md:14–18](../../../../README.md#L14). General naming examples create documentation tension; no runtime defect follows. Count once as a convention concern, not four behavioral failures.
- **Z2 confirmed Controller Rule 8 breach:** [ZoneController.cs:152–155](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L152) calls readiness initialization from `GetAllZoneTiles()`. The coordinator traced `EnsureZoneIndexReadyForExternalUse` → `RebuildZoneIndex` → `ZoneIndex.TryBuild`, which clears/repopulates index dictionaries and compresses Tilemap bounds. The related `TryGet` and `TileOrigin` paths are audit advisories; Rule 8 literally names `GetX` methods. Explicit temporary mutable-set compatibility ([ZoneSystem.md:11](../../../Dev_ZoneSystem/ZoneSystem.md#L11)) prevents treating aliases as a second unqualified breach; no caller mutation was established.
- **Z3 confirmed input-policy conflict:** [ZoneHoverInputController.cs:53](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs#L53) uses `Input.mousePosition` contrary to [architecture.md:227](../../../../Game/Core/Architecture/architecture.md#L227)'s New Input System direction. Both input backends are enabled, so this is architectural debt, not an observed input failure. Its five added filenames repeat the low prefix convention concern from Z1; keep that packet occurrence visible without presenting it as a different runtime defect.
- **Z4 confirmed presentation ownership conflict:** [ZoneBaselineRiskController.cs:84–91,227–260,391–423](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L84) owns highlight/color/rendering policy contrary to Controller Rule 13 and UI reference §7. Existing Z5 HighRiskManager is the presentation integration owner. The shared BaselineRisk last-writer/any-clear behavior is explicitly documented; no new arbitration requirement is inferred.
- **Z4 conditional numeric invariant violation:** SumPerTile's unchecked `int` addition ([:725–726](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L725)) can wrap nonnegative populations negative. Two `int.MaxValue` inputs sum to -2; with another positive-max zone, population normalization ([:580–582](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L580)) receives a negative log argument. This conflicts with Controller Rule 10. The saved default is MaxPerZone; the coordinator confirmed the branch/arithmetic from source, not a current-data failure or executed reproduction. Z4's prefix concern is another occurrence of the same low convention rule.
- **U1 confirmed reentry/invariant conflict:** [UIManager.cs:139–149](../../../Dev_UINavigation/Scripts/UIManager.cs#L139) resumes after synchronous visibility callbacks without revalidating parent/lifetime. Closing Preparation in its visible callback allows the outer ExtraInfo open to append a child alone; disabling the manager nulls popup controllers (`:71–76,318–323`) before focus resolution dereferences them ([:313–315](../../../Dev_UINavigation/Scripts/UIManager.cs#L313)). Coordinator independently traced both cases. Controller Rule 10 applies to the routing invariant; notification-after-state alone does not make the outer operation safe. Current Actions subscriber only changes styling; this is a conditional public-seam defect, not an observed current-scene crash.
- **W1 no new hard breach confirmed:** loader/interface code is unchanged R100. Direct legacy state writes, category-switch duplication, and malformed/over-capacity load risks are inherited observations; modern MapDef restrictions do not automatically apply to legacy TileMapData. Actor-specific write constraints are not retroactively attributed to unknown PR authors.

Heuristic-only judgments remain advisory: W1 inherited Feature Envy/Repeated Switches; Z3 possible Mysterious Name (`CreateMaterialInstance` actually reuses assigned/cached material); Z4 possible Divergent Change. Required controller delegation is not a Middle Man finding. Castable/live baseline result lists and cold TryGet mutations are ownership/purity interpretations, not additional confirmed hard breaches.

## Spec adjudication

W1 and Z1 have zero confirmed new Spec failures. Rectangular legacy simulation and loader-gated failure rejection have no supplied acceptance requirement; record them as unknown/inherited risks. Runtime map replacement is outside the documented fixed-map-per-session policy. No scope-creep finding is invented from the sparse PR body.

**Z2 confirmed stale setup claim:** [ZoneSystem.md:25–30](../../../Dev_ZoneSystem/ZoneSystem.md#L25) requires the removed FloodDefenseBoxStamp and omits the outline root needed by the independent controller ([ZoneController.cs:418–425](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L418)). The coordinator checked retirement/current source. This is a documentation fidelity finding, not a requirement to restore retired code. It is counted once on Spec; the Standards worker's matching documentation advisory is a cross-reference.

**Z3 conditional visibility behavior is advisory, acceptance unknown:** with hover hiding false/persistent hiding true, active barrier mode can retain or restore persistent lines ([ZoneOutlineVisibilityController.cs:43–55](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs#L43); renderer `:107–110,174–178,209–215`). The coordinator directly checked this branch. Current saved flags are both true and comments intentionally preserve legacy quirks; no independent-toggle acceptance requirement or successful base parity comparison establishes a new Spec failure.

**Z4 has no confirmed Spec failure.** Cache discard after external mutation makes every borrowed membership invalid, runtime weight edits, re-enable catch-up, and evacuation refresh wiring remain conditional/unspecified edges. Ordinary risk inputs and original-score ordering match documented calculation claims; the Standards numeric finding remains separately reported.

**U1 confirmed conditional public-contract failure:** the guide ([Dev_Setup.md:67–71](../../../Dev_UINavigation/Dev_Setup.md#L67)) and source ([UIManager.cs:160–161](../../../Dev_UINavigation/Scripts/UIManager.cs#L160)) require Preparation below ExtraInfo. Direct ExtraInfo opening invokes a supported synchronous visibility callback while opening Preparation; a subscriber closing Preparation makes the outer call append ExtraInfo alone (`:139–149,296–301`). The coordinator independently inspected this sequence and the current styling-only Actions subscriber. The reported trigger is an additional navigating subscriber, not the configured scene's observed behavior. Native reproduction remains Pending; no independent callback-harness test was created.

## Coordinator boundary inspection

Direct source reads include JsonMapLoader painting/failure paths; TileMapData allocation/indexing; legacy WaterSimulator changed startup and padded initialization; ZoneIndex/ZoneGeometry/ZoneBoundaryEdge plus all four existing geometry tests; ZoneController query/readiness/conversion/outline/lifetime paths; renderer channel visibility/disposal; risk readiness/calculation/mitigation; UIManager navigation/remount/notification; popup callbacks and Actions navigation injection/subscriptions/fallback.

Secondary expansion only, not next-wave coverage: B2 `BarrierPhysicsAdapter` validates edges and converts normalized grid lines to absolute water cells; modern WaterController/WaterState internally subtract origin and pad. F1 `FloodImpactController` restores absolute cells before modern depth queries. U3 resource bar and L1 intro still reference legacy WaterSimulator; legacy damage subscribes legacy step events. B1/B2, F1, U2/U3, L1 remain their respective owners and Pending in inventory. No next-wave packet is approved by these reads.

No-finding samples directly checked: W1 startup commits running state before `OnSimulationStarted`; R100 loader/interface identity; Z1 exposed-side orientation, internal-side exclusion, ordering/equality, and derived +1 conversion; Z3 surplus-line retirement, requested masks, idempotent disposal of owned lines/fallback material; U1 typed context rejection, popup callback disposal, and retained-host remount. These are static observations, not executed tests. Critical source paths were inspected directly even where workers reported no defect.

## Actual verification and Pending work

Executed: pinned Git comparisons/commit/ref checks; targeted source reads; base/head serialized reference comparisons; Assets metadata GUID audit; read-only PR metadata lookup. P0 inspected Unity `6000.0.63f1`, package versions and build-scene order. No Unity MCP connection is exposed. This checkout has no Library/Logs/Temp evidence; global Editor.log is a sibling September session, so it cannot certify this HEAD. Sibling package cache can resolve identities but cannot establish this checkout's import/compile state.

**No compilation, Unity import, tests, PlayMode, gameplay trace, performance or stress run was executed.** No disposable validation scene was selected or created. The guide's Dev_UINavigation scene is absent. P1/X1 must choose an allowed Dev scene and establish native baseline before claiming runtime results. Existing four geometry tests and historical harness counts are not fresh passes. All test ideas in axis reports are advisory, not merge requirements.

## Pending follow-up ledger

| Follow-up | State | Owner / concrete next check |
| --- | --- | --- |
| P0 native baseline, active scene, four new unresolved identities | Pending | P1/P4; native resolve/compile/import before gameplay claims; S2/S3/U1/P3 determine intended stale components |
| Modern versus legacy map authority | Pending | P2/W1 follow-up, U3/F1/L1; compare content/origins and configured/discovered active instances, not just equal dimensions |
| Barrier coordinate and registration path | Pending | B1/B2; normalized edges → absolute modern cells, legacy provider +1 storage, exterior-boundary assumptions, partial registration/reset |
| Zone getter and setup findings | Pending | Z2 owner; explicit initialization/pure queries decision, current setup documentation, subsequent native verification; no fix made |
| Visibility false/true flag semantics | Pending | Z3 owner; clarify intended compatibility before asserting independent-toggle acceptance; native both-true validation |
| Risk ownership, overflow and refresh | Pending | Z4/Z5, S2/E2/F1/A2; presentation seam, bounded SumPerTile policy, readiness/re-enable, event fan-out and snapshot freshness |
| UI reentry and integration | Pending | U1 then U2/L1/Z5/P3; guard lifecycle/parent after callbacks, validate actual templates/focus/input/other documents/phase popup closure |
| Cross-system trace/stress | Pending | X1 after later owner contracts and native baseline; no action-chain pass claimed |
| Prefix/naming documentation tension | Pending | Relevant packet owners/DOC; reconcile policy or preserve GUIDs if renamed; low priority, no gameplay claim |

Confirmed findings are open; Reviewed inventory rows mean review coverage, not completion of these follow-ups. All later-wave owners retain Pending inventory status.

## Small handoff to wave 2

- **Map/readiness:** legacy JsonMapLoader is unchanged. Awake order 100 paints absolute cell `(c,rows-1-r)` and sets N=min(rows,cols). Presence-based zone readiness is weaker than baseline's additional category/population/N guards. No common modern/legacy success barrier or map-identity guarantee was established. Fixed map per session; no coordinated replacement/reset contract.
- **Zone gateway:** ZoneController owns index and renderer. Membership is normalized `cell − origin`; use its conversion once when calling absolute-cell water APIs or submitting tile outlines. Compatibility sets are borrowed mutable aliases: callers should not mutate them. Queries may currently initialize; explicit Ensure/Rebuild is mutating. Boundary results are cardinal exposed edges, sorted by orientation/grid line; X is the vertical line/right cell, Y horizontal line/upper cell.
- **Barrier integration:** derive legacy padded coordinates as GridLine+(1,1); do not add that padding to modern WaterController requests, which accept absolute cells and pad internally. B1/B2 must establish storage/registration/reset/event semantics themselves; the adapter source was context, not wave-2 approval.
- **Risk for S1/S2:** original authored population is mode-dependent (default MaxPerZone), not remaining live population. Water proximity is category-based Manhattan distance; elevation is map-relative mean; baseline is not a live water/projection snapshot. Explicit Ensure precedes reads. Adjusted population risk uses remaining fraction `(1−shelter)*(1−evacuation)` and preserves original score/order; events fire after both result caches update. Shelter events refresh while subscribed; evacuation-refresh ownership still needs E2/F1/A2 confirmation.
- **Presentation/tools:** route outline requests through ZoneController, preserve channels/masks, use absolute cells for tile requests. U1 retains templates and distinguishes open stack membership from visible top popup; typed ExtraInfo requires Preparation below it. Assigned manager owns Actions Button7 navigation/visibility styling; absent manager retains legacy fallback. Source reentry findings and all native input/focus behavior remain open.

No wave-2 packet was delegated or reviewed as an owner. Final U1 Spec readback and coverage reconciliation are complete. Tracked worktree/index comparisons against the pinned head remain clean; only review-support artifacts changed. Standards: 9 finding occurrences, with navigation reentry the most consequential conditional source path. Spec: 2 findings, with the conditional popup-parent contract failure the most consequential. Native verification remains Pending in both axes.
