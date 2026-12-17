# E2 — Spec review

[Plan](review-plan.md) · [Wave 3](wave3-checkpoint.md) · [Standards](E2-standards.md)

Scope: [folder metadata](../../../Dev_EvacuationSystem.meta), [EvacuationController.cs](../../../Dev_EvacuationSystem/EvacuationController.cs#L1) ([meta](../../../Dev_EvacuationSystem/EvacuationController.cs.meta)), [EvacuationState.cs](../../../Dev_EvacuationSystem/EvacuationState.cs#L1) ([meta](../../../Dev_EvacuationSystem/EvacuationState.cs.meta)), [EvacuationMitigationCalculator.cs](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs#L1) ([meta](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs.meta)).

**No confirmed Spec findings.** No independent acceptance spec exists; assessment uses current headers and narrow [E3 ownership/behavior claims:28–74](../../Records/EvacuationSystem_StageE3_StateMitigationExtraction.md#L28), qualified by [E5 preserved invariants:218–262](../../Records/EvacuationSystem_StageE5_FinalArchitectureAndLegacyReview.md#L218). Historical harness results are claims, not fresh verification.

Contract: facade owns validation, lifecycle and publication; State owns collections/IDs; Calculator owns population/mitigation caches. [Selection:344–391](../../../Dev_EvacuationSystem/EvacuationController.cs#L344) trims IDs, checks lock, preserves already-selected success, validates availability, applies limits, commits confirmation and recalculates/redraws before Selected → optional Confirmed → Changed. [Replacement/limits:532–609](../../../Dev_EvacuationSystem/EvacuationController.cs#L532) and [stale cleanup:235–277](../../../Dev_EvacuationSystem/EvacuationState.cs#L235) match documented timing.

[Allocation:56–119](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs#L56) follows available order, shares capacity by trimmed shelter ID using the first selected record, clamps demand/capacity, tracks maximum selected population and clamps ratios. [Remaining-population lookup:129–151](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs#L129) scans matching metadata before lazy baseline fallback, as [E3:123–133](../../Records/EvacuationSystem_StageE3_StateMitigationExtraction.md#L123) claims.

[Refresh:281–317](../../../Dev_EvacuationSystem/EvacuationController.cs#L281) and [clear-before-validation:811–829](../../../Dev_EvacuationSystem/EvacuationController.cs#L811) preserve stale selection/confirmation/mitigation after failure; successful-empty rebuild cleans/recalculates and publishes Built → Changed without Deselected. [E3:148–154](../../Records/EvacuationSystem_StageE3_StateMitigationExtraction.md#L148) explicitly documents this. Synchronous re-entry can emit outer Confirmed after nested clear or exceed max-one during replacement; [E3:141–146](../../Records/EvacuationSystem_StageE3_StateMitigationExtraction.md#L141) expressly preserves both. These require product decisions before becoming acceptance failures.

Advisory checks: failed versus successful-empty refresh; zero population/shared capacities/duplicate IDs; max-one versus larger caps; nested Selected-clear and replacement-reselect callbacks. Existing facade events and population callback provide seams; no tests added.

## Call path guide

### Selection replacement and synchronous re-entry
A caller enters through `TrySelectRoute(routeId)`. The controller normalizes the ID, rejects empty or locked IDs, returns early for an already-selected ID, and verifies the route exists. If max-one selection is full, `PrepareSelectionSlot` calls `DeselectSelectedRoutesExcept`. That helper removes the old ID from State, recalculates mitigation and redraws, then invokes `OnEvacuationRouteDeselected` listeners synchronously. When those listeners return, the original `TrySelectRoute` continues and adds the requested ID. A listener can therefore reselect the removed ID during the callback, before the outer call adds its replacement.

### Remaining-population getter
`GetRemainingPopulationAfterEvacuation` delegates to the mitigation Calculator. It searches available routes for a positive source population first. If none is found, it calls the controller-supplied fallback, which enters `EvacuationRouteGenerator.GetSourceZonePopulation`. When baseline risk has not yet been calculated, that fallback calls `EnsureBaselineRiskCalculated` and initializes/rebuilds risk caches. This cold fallback is the side effect behind the Rule 8 concern.

### Refresh failure and state retention
`RefreshEvacuationRoutes` rebuilds data by first clearing State's available-route list, then validating dependencies. A validation failure returns at that point, before selected IDs, confirmation, and mitigation are reconciled. The preserved stale selection behavior is documented in the cited E3/E5 records; whether failure should instead clear those values remains a product contract question.

Verification: HEAD `b4cebc3`; base `d2956f7` resolved; scoped three-dot diff nonempty, seven additions inspected; C# diff whitespace check passed. Static source/metadata and narrow caller inspection only; no compile, Unity runtime or harness execution.

Unresolved owners: E3 presentation/tooltip behavior; S2 shelter capacity/placement; Z4 authored population/fallback; U3 selection-triggered turn effects; A2 summary freshness; F1 downstream flood mitigation. These boundaries were consulted, not independently accepted by this packet.
