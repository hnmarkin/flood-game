# PR24 E2 — Standards

[Plan](review-plan.md) | [Wave 3](wave3-checkpoint.md) | [Spec](E2-spec.md)

**Three confirmed documented-standard conflicts; one conditional event concern and one compatibility advisory.**

**[P2] Getter initializes missing data (Rule 8).** [Controller:636](../../../Dev_EvacuationSystem/EvacuationController.cs#L636) calls [Calculator:151](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs#L151)'s fallback when route population is absent/zero; [Generator:312](../../../Dev_EvacuationSystem/EvacuationRouteGenerator.cs#L312) invokes baseline initialization, which [clears/rebuilds risk caches](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L538). Initialize explicitly before querying; the public getter must remain pure.

**[P2] Replacement callbacks bypass the selection limit (Rule 10).** [Controller:539](../../../Dev_EvacuationSystem/EvacuationController.cs#L539) publishes intermediate Deselected through [line 606](../../../Dev_EvacuationSystem/EvacuationController.cs#L606). A synchronous listener reselecting A completes before the outer [line 379](../../../Dev_EvacuationSystem/EvacuationController.cs#L379) adds B, leaving two IDs under max-one. Commit replacement atomically or revalidate after callbacks.

**Conditional concern — confirmation event can describe cleared state.** At [Controller:387–389](../../../Dev_EvacuationSystem/EvacuationController.cs#L387), a Selected listener can clear selection/confirmation, yet the outer local boolean still publishes Confirmed(A). The reviewer classified this P2 under Rule 12. Coordinator adjudication: source behavior confirmed, but Rule 12 does not explicitly settle historical-transition versus current-state event semantics; retain that interpretation as unresolved. Revalidate confirmation or define queued semantics.

**Advisory:** [clear-before-validation](../../../Dev_EvacuationSystem/EvacuationController.cs#L813) plus [success-only reconciliation](../../../Dev_EvacuationSystem/EvacuationController.cs#L288) leaves empty routes alongside stale selected/confirmed IDs and mitigation after failure; selecting an already-selected stale ID returns true. Reset versus preservation is an unresolved invalidation contract, not an inferred mandatory reset. [E3 §§10–11,16](../../Records/EvacuationSystem_StageE3_StateMitigationExtraction.md#10-event-ordering-and-re-entry-verification) and [E5 §9](../../Records/EvacuationSystem_StageE5_FinalArchitectureAndLegacyReview.md#9-state-selection-and-mitigation-invariants) explicitly preserve these behaviors; findings are standards conflicts, not claimed extraction regressions.

**Coordinator-confirmed rule conflict:** [asset discovery:892–904](../../../Dev_EvacuationSystem/EvacuationController.cs#L892) chooses the first loaded TileMapData, contrary to [Controller rule 13](../../guidelines.md#controller-script-rules). Preview/tooltip coordination is documented; asset selection is not this controller's explicit purpose. This is shared with C2, not a demonstrated wrong-map runtime result.

**Contract:** greedy allocation follows available-route order, sharing capacity by shelter ID; first selected record sets capacity. Live DTO aliases persist. Communication warning status is independent. No actionable finding across twelve smell heuristics; required controller gateways override Middle Man. Advisory regression seams: cold getters, replacement/confirmation callbacks, failed-to-successful rebuild, shared capacity. External integration owners: E1 generator, Z4 population, Z5/F1 flood/risk, A2 summary.

**Verification:** HEAD `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; nonempty pinned `d2956f7...b4cebc3` diff, seven owned rows inspected. Commits: b4cebc3, b905838, 4780006, bf289f7, e388ac8, 4eefb6a, 6562749. Static only; no compilation, tests or Unity execution. Diff whitespace check reports generated metadata whitespace only.

## Call path guide

### Getter purity concern (Rule 8)
Caller -> `GetRemainingPopulationAfterEvacuation` -> Calculator's known-population lookup -> fallback only when no available route has a positive population -> `GetSourceZonePopulation` -> `EnsureBaselineRiskCalculated` on a cold baseline. That last call initializes risk state, so the public getter is not side-effect free on this branch.

### Max-one replacement concern (Rule 10)
Outer `TrySelectRoute(B)` sees A occupying the only slot -> `PrepareSelectionSlot(B)` -> `DeselectSelectedRoutesExcept(B)` removes A and invokes `OnEvacuationRouteDeselected(A)` -> a listener synchronously calls `TrySelectRoute(A)` and adds A back -> the outer call resumes and adds B. State now contains both IDs despite the max-one policy.

### Confirmation event concern (event meaning unresolved)
`TrySelectRoute(A)` stores confirmation and saves `routeConfirmed = true` -> invokes `OnEvacuationRouteSelected(A)` -> a listener clears route selection/confirmation -> outer method resumes and the saved boolean still triggers `OnEvacuationRouteConfirmed(A)`. Source behavior is clear; the unresolved question is whether this event reports a transition that occurred during the operation or claims A is confirmed at publication time.

Exact coverage: [folder metadata](../../../Dev_EvacuationSystem.meta#L1); [Controller](../../../Dev_EvacuationSystem/EvacuationController.cs#L1)/[metadata](../../../Dev_EvacuationSystem/EvacuationController.cs.meta#L1); [State](../../../Dev_EvacuationSystem/EvacuationState.cs#L1)/[metadata](../../../Dev_EvacuationSystem/EvacuationState.cs.meta#L1); [Calculator](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs#L1)/[metadata](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs.meta#L1).

Standards: [AGENTS](../../../../../AGENTS.md), [guidelines Rules 8/10/12](../../guidelines.md#L58), [Assets organization](../../../../README.md), [architecture](../../../../Game/Core/Architecture/architecture.md), [UI reference](../../UIArchitectureReference.md).
