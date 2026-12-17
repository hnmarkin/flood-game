# C1 Spec review

[Review plan](review-plan.md) | [Wave 3 checkpoint](wave3-checkpoint.md) | [C1 Standards](C1-standards.md)

Assessed: [CommunicationState.cs](../../../Dev_CommunicationSystem/CommunicationState.cs#L1), [its metadata](../../../Dev_CommunicationSystem/CommunicationState.cs.meta#L1), [CommunicationTowerGenerator.cs](../../../Dev_CommunicationSystem/CommunicationTowerGenerator.cs#L1), [its metadata](../../../Dev_CommunicationSystem/CommunicationTowerGenerator.cs.meta#L1). HEAD verified as `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; scoped comparison against `d2956f773a717cbafa03419472bd094e6c617ea3` is nonempty: four additions, 637 lines.

**Findings: no confirmed Spec mismatch.** No module README exists in the Communication folder. [C2 generation/state claims:20–89](../../Records/CommunicationSystem_StageC2_GenerationStateExtraction.md#L20) and [C5 helper ownership:60–62](../../Records/CommunicationSystem_StageC5_FinalArchitectureAndRetirement.md#L60) supply documented preservation claims, not independent acceptance criteria.

Contract: State solely owns tower/cell/status collections and flags; the [controller:260–305](../../../Dev_CommunicationSystem/CommunicationController.cs#L260) coordinates generation. Generator borrows providers, sorts GEOIDs ordinally, groups nearest centers, uses tile-weighted placement centers, selects the first valid perimeter radius with stable traversal ties, rejects water/occupied cells, and yields before the next group's evaluation. Static tracing matches [C2 placement claims:60–77](../../Records/CommunicationSystem_StageC2_GenerationStateExtraction.md#L60).

[ZoneController:190](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L190) owns normalized-to-absolute conversion; generator uses it for records, occupancy and shelter checks. [ShelterController:342](../../../Dev_Shelter/Scripts/ShelterController.cs#L342) supplies valid-candidate eligibility, plus placed lookup; cached candidates are not assumed universally valid. Avoidance disabled/missing provider permits placement.

[State:33–137](../../../Dev_CommunicationSystem/CommunicationState.cs#L33) trims GEOIDs, skips blanks, defaults missing queries to Unreached, changes Unreached to Pending without downgrading Warned, accepts unknown nonblank warnings, and suppresses repeated warning outcomes. Successful regeneration resets statuses; failed/empty-provider regeneration clears towers while retaining statuses. These match [C2:48–54](../../Records/CommunicationSystem_StageC2_GenerationStateExtraction.md#L48) and [85–89](../../Records/CommunicationSystem_StageC2_GenerationStateExtraction.md#L85); retention is not classified as a defect.

Advisory checks: through internal generator/state fixtures, replay equal-distance ties, uneven groups, origins `(9,-4)`/`(-20,-10)`, valid/invalid candidates, active/inactive placed shelters, empty GEOIDs, repeated warnings and failed regeneration. Public regeneration/query seams can verify resulting manifests; activation requires controller/input integration.

Actual verification: scoped diff, full owned-source/metadata inspection and direct gateway tracing only; no compilation, tests or Unity runtime executed. Historical harness counts were not rerun. Unresolved acceptance: desired unknown-zone rejection/reset policy. Owners: C2 controller readiness/events/stale presentation; S2 candidate eligibility and shelter changes; Z2 index freshness/origin. No automatic shelter/map regeneration contract was inferred.

### How to follow the generation path

The controller gathers the zone tile map and calls the generator. The generator sorts GEOIDs, groups nearby zones, calculates each group's tile-weighted center, then searches outward for the first usable cell. It rejects cells outside the map, on water, already occupied, or excluded by shelter eligibility. For a surviving normalized tile, it calls `ZoneController.NormalizedTileToCell` to get the absolute cell and asks the communication tilemap for its world position. It yields one tower record to the controller, which registers/spawns that record before the iterator proceeds to evaluate the next group. This ordering explains why later searches see earlier generated tower cells as occupied.

### How to follow status changes

`CommunicationState.ClearTowers()` clears the tower list and cell lookup; it deliberately does not clear statuses or mode. `InitializeZoneStatuses()` is separate and runs only after the controller has valid zones for successful generation, rebuilding statuses as Unreached. Pending transitions skip blank IDs and change only Unreached entries, so a previously Warned zone is not downgraded. Warning writes trim IDs, allow unknown nonblank IDs, and return whether the state actually changed; the controller uses that result to suppress repeat-warning events. These are static source traces, not executed behavior.
