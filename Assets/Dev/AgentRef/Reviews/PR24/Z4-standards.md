# PR24 Z4 — Standards
[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z4-spec.md)

Owned diff: `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Standards only; no Spec assessment.

## Findings

- **P2, documented breach — calculation/presentation ownership.** [ZoneBaselineRiskController.cs:84–91,227–260,391–423](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L84) owns highlight limits, outline colors, selection of rendered zones, and show/clear commands. [guidelines.md](../../guidelines.md), Controller Script Rules **13**: “Controllers should not contain UI logic … unless that is the explicit purpose of the system they control.” [UIArchitectureReference.md](../../UIArchitectureReference.md) §7 separates forecast evaluation and tile visualization. Baseline risk calculation is this controller's purpose. Move presentation policy to the existing risk presentation owner; retain risk results and events here. Gateway calls themselves are appropriate, not a Middle Man smell.
- **P2, conditional documented breach — population invariant.** [ZoneBaselineRiskController.cs:725–726](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L725), **SumPerTile only**, adds populations into an `int` without overflow protection. Two `int.MaxValue` populations produce `-2`; with another positive-population zone, [:580–582](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L580) computes `Log(-1)` and publishes NaN. Saved default is MaxPerZone; current-data failure is unproven. [guidelines.md](../../guidelines.md), Controller Script Rules **10** requires controllers to enforce invariants. Accumulate safely and define saturation/rejection; per-tile clamping ([:877,880](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L877)) does not protect sums.
- **P3, documented breach — disposable filename.** The added [ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs) lacks `Dev_`. [Assets/README.md](../../../../README.md), Dev: “All files in this folder must be explicitly marked as disposable: … Prefix filenames with `Dev_`.” Coordinate any rename with Unity metadata; do not regenerate its GUID.

**Advisory judgments.** Possible Divergent Change: one component changes for risk math, mitigation orchestration, and presentation. `GetAllRiskResults` ([:291–294](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L291)) returns the live backing List through IReadOnlyList: callers can retain changing results or cast and desynchronize list/dictionary. No external mutation was demonstrated; no detached-snapshot rule was found. Cold `TryGetZoneCenterWorld` ([:382–388](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L382)) can assign terrain ([:660–661](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L660)) and initialize the zone index; applying Rule 8's literal “GetX” prohibition to TryGet is an interpretation, not a hard finding.

Startup cancelled on disable is never restarted ([:168–201](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L168)); re-enable also misses shelter changes during disable. Consider explicit catch-up. Cold refresh emits adjusted/baseline/adjusted events ([:314–330,627–633](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L314)); subscriber reentry is unguarded. Direct mitigation getters show no demonstrated reentry. Normal updates commit both caches before notification. Baseline sorting remains original-score sorting intentionally; authored category/elevation/population inputs are distinct from current water simulation.

## Coverage appendix

Exact command:

```text
git diff d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b -- Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs.meta
```

Commits supplied: `b4cebc3,b905838,4780006,bf289f7,e388ac8,4eefb6a,6562749`. HEAD confirmed `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Both rows are additions: 1,050 source lines and 11 metadata lines, zero deletions. Full source read in numbered contiguous ranges; no omitted source regions.

| Owned row / lines | Assessment coverage |
| --- | --- |
| `Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs:1–122` | Enums, value record, computation state, dependencies/configuration, caches, readiness and events |
| `:123–212` | Awake resolution, scene filtering/ambiguity, enable subscription, startup/disable, validation |
| `:214–423` | Public recalculation/highlight/query/refresh/color boundary; copies versus live results; center cold/cached paths |
| `:425–493` | Combined multiplicative mitigation; original versus adjusted values; dictionary/list commit before notification |
| `:495–701` | Readiness coroutine, failure preservation, calculation/publication/sorting/event order, reference guards/index ownership |
| `:703–883` | Population modes/overflow, elevation samples, BFS Manhattan distance, no-water/defaults, loader conversion, population fallback |
| `:885–1050` | World center, category/elevation reads, tile bounds, normalized weights/zero-total fallback, thresholds, keyword detection, diagnostics, GEOID normalization |
| `Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs.meta:1–11` | GUID `c66ee8e505ab40bb8b2899bcd87b2b3e`, ordinary MonoImporter metadata, execution order zero; no independent metadata defect |

Read standards: `AGENTS.md`; `Assets/Dev/AgentRef/guidelines.md`; `Assets/README.md`; `Assets/Game/Core/Architecture/architecture.md`; `Assets/Dev/AgentRef/UIArchitectureReference.md`. Smell baseline considered throughout; required controller delegation suppresses Middle Man. No inheritance-contract, repeated type cascade, or speculative abstraction finding. Other smells did not justify additional findings.

Claims considered: Stage4E migration record; Stage5H23 baseline migration section. Historical compilation/regression claims are not fresh evidence for this review. Accepted W1/Z2 prerequisites: fixed-map session; absolute loader cells, normalized zone membership and one origin addition; explicit index lifetime/invalidation; borrowed mutable compatibility sets allowed. No finding demands copying those sets. Z3 rendering review is independent of risk calculation. Modern water inputs use a separate map/API, so baseline's authored-water proximity does not establish live flood correctness.

## External owner mapping / bounded handoff

| External owner | Excerpt read / dependency and handoff |
| --- | --- |
| S2 — `Assets/Dev/Dev_Shelter/Scripts/ShelterController.cs` | `442–449`: mitigation/population reads; `571–585`: Ensure baseline before population use; `660–664`: shelter notification. Keep shelter cache ownership external. |
| E2 — `Assets/Dev/Dev_EvacuationSystem/EvacuationController.cs` | `626–639`: mitigation/population reads delegate. Route-change events located; no full evacuation review or claim that Z4 subscribes to them. Verify refresh ownership in E2. |
| Z5 — `Assets/Dev/Scripts/Zones/HighRiskManager.cs` | `145–202`: Ensure baseline, consume results, show presentation and clear shared BaselineRisk channel. Natural presentation-policy seam; preserve current shared last-writer/any-clear behavior. |
| F1 — `Assets/Dev/Scripts/Flood/FloodImpactController.cs` | `233–258`: Ensure baseline while building live impact. No whole F1 review; keep authored baseline and live flood provenance explicit. |
| Z2 — `Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs` | `103–109,135–158,190–197`: lazy index readiness and public coordinate/query gateway. Only relevant excerpts checked; accepted ownership prerequisites retained. |
| Legacy tile input | `TileInstance.cs` and `ScriptableObjects/TileMapData.cs`: population/elevation are integer inputs; TileMapData read backs the calculation. No edits or new owner assessment. |

S1 (Shelter candidate resolver/types): zone membership is normalized; centers convert through ZoneController once. Baseline population is mode-dependent authored input, not remaining live population. Readiness failures can leave older baseline results cached. S2 (Shelter public controller/state/metrics): Ensure baseline is a mutating operation; read original population/risk through public queries afterwards. Shelter change notifications refresh both mitigation contributions, preserving original risk; re-enable catch-up and cold event multiplicity need care. B1 (Barrier controller/state): baseline has no direct barrier/stamp dependency; barrier changes/current water do not automatically recalculate authored baseline. No cross-packet implementation requested.

Feasible seam: move highlight/color policy to existing Z5 presentation owner; calculate from explicit authored inputs and publish results before notification. Snapshot/refresh ownership can be clarified without replacing the required ZoneController gateway. These are advisory design options, not merge-required tests.

Advisory cases: SumPerTile near integer limit; all-zero/negative/non-finite weights and distance configuration; disable while waiting for readiness, then re-enable; shelter changes while disabled; cold refresh event multiplicity and subscriber refresh/recalculate reentry; cached result retention after failed recalculation; no-water and equal-elevation maps; all aggregation modes; nonzero/negative origins under accepted loader placement; renderer unavailable while calculation succeeds. Existing clamps handle ordinary negative population/weights and zero weight totals; no runtime finite-value validation establishes behavior for non-finite serialized configuration.

Actual verification: static full-owned-source/metadata review, pinned diff/numstat and HEAD check, focused dependency excerpts. No source, tests, scenes, inventory, or harness edits; no compilation/test/Unity execution. Unity import, callbacks/re-enable behavior, rendering, Play Mode, and P0 native validation remain **Pending**. No historical result is reported as executed here.
