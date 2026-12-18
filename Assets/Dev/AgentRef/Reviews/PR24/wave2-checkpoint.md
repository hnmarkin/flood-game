# PR24 wave 2 checkpoint

[Review plan](review-plan.md)

Coordinator checkpoint: 2026-11-07. Static review only; no gameplay files or tests were changed.

Pinned base: `d2956f773a717cbafa03419472bd094e6c617ea3`  
Pinned head: `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`  
The worktree HEAD matched the pinned head and the three-dot diff was nonempty.

## Packet coverage

| Packet | Inventory rows | Standards | Spec | Static review | Runtime |
| --- | ---: | --- | --- | --- | --- |
| B1 | 14 | [B1 standards](B1-standards.md) | [B1 spec](B1-spec.md) | Reviewed | Pending / not run |
| B2 | 6 | [B2 standards](B2-standards.md) | [B2 spec](B2-spec.md) | Reviewed | Pending / not run |
| S1 | 6 | [S1 standards](S1-standards.md) | [S1 spec](S1-spec.md) | Reviewed | Pending / not run |
| S2 | 16 | [S2 standards](S2-standards.md) | [S2 spec](S2-spec.md) | Reviewed | Pending / not run |
| S3 | 4 | [S3 standards](S3-standards.md) | [S3 spec](S3-spec.md) | Reviewed | Pending / not run |

All 46 Wave 2 owned rows now have inventory status `Reviewed`; reports cover the full packet paths and metadata. The remaining 819 of 919 inventory rows remain `Pending`, including all work outside the completed Wave 1 and Wave 2 packets. A missing prerequisite report was completed for Z4 Spec as [Z4-spec.md](Z4-spec.md); no additional Z4 implementation review was started here.

## Standards findings and adjudication

- **B1:** The [Assets/Dev](../../..) filename-prefix rule is confirmed for four added assets. The independent Standards reviewer also reported a missing publisher reset for static `OnAllZoneBarriersPlaced`; coordinator inspection found the current in-tree subscriber pairs OnEnable/OnDisable cleanup, and the base had the same static event. The rule text leaves owner-level reset versus subscriber cleanup ambiguous, so this is not counted as a confirmed breach. Possible duplicated axis setters are a judgement-only smell.
- **B2:** Confirmed `Dev_` prefix violations and use of legacy `UnityEngine.Input` APIs despite the architecture guide requiring the New Input System. Repeated visual boundary loops are a judgement-only smell.
- **S1:** Confirmed `Dev_` prefix violations. Resolver coordinate conversion bypasses the documented ZoneController conversion owner by deriving normalized coordinates from placement-map bounds; this is a documented ownership divergence, while target/terrain origin alignment and any gameplay effect remain unverified. Unused world-center fields/work and repeated category predicates are advisories.
- **S2:** Confirmed `Dev_` prefix violations and a public registration path that can bypass candidate eligibility. `RegisterShelter` also returns `bool` for ordinary registration refusal instead of a Try-style name (Rule 6 interpretation). `TryGetDefaultShelterType` can initialize defaults on a cold call; because it is `TryGet` and normal lifecycle initializes it, retain this as a lifecycle-dependent uncertainty rather than a confirmed Rule 8 breach.
- **S3:** Confirmed `Dev_` prefix violations. One-shot reference resolution may not recover if dependencies are absent at initialization; this remains an integration advisory.

## Spec findings

- **B1:** [BarrierSystem.md](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierSystem.md) says `FloodDefenseBoxStamp` remains, is required on the existing object, and forwards the legacy provider. At pinned head the source/meta are retired and current callers use [BarrierController](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs). This is a confirmed documentation mismatch only; it does not imply restoring the adapter. The documented placement/commit/reset behavior otherwise matched the inspected code.
- **B2:** No mismatch with the reviewed placement/input/visual behavior claims. Acceptance criteria remain unknown.
- **S1:** Conditional mismatch: the guide says each group receives one candidate tile, but the resolver may return an invalid result when all eligible tiles fail. Whether the guide promises a usable tile or one result record is unresolved.
- **S2:** Confirmed documented API mismatch: the player path rejects non-candidates, but public `ShelterController.RegisterShelter` can register an otherwise valid non-candidate tile. No C# or serialized text-asset caller was found; intended setup/import use remains unknown.
- **S3:** No mismatch found against the reviewed presentation/input claims. Acceptance criteria remain unknown.

The PR description has no linked issue or independent acceptance criteria. Module guides and records were checked as behavior claims, not used to invent requirements or scope creep. Advisory test ideas in packet reports are not merge requirements.

## Coordinator boundary checks

- Traced BarrierController prevalidation â†’ adapter request construction â†’ absolute-cell WaterController writes â†’ state commit and events. Full preflight precedes writes; a later rejected edge can leave partial water state without a committed BarrierController record. WaterController reset creates a fresh barrier grid, matching the documented reset limitation. This is static source evidence, not runtime verification.
- Compared Shelter candidate cell conversion with the ZoneController API and verified the two possible origins are placement-map bounds and terrain bounds. The source-level ownership divergence is established; actual scene alignment belongs to P1/P2.
- Traced Shelter registration/state/metrics/event order: state and mitigation caches commit before `OnShelterPlaced` then `OnSheltersChanged`. A focused search found no current `RegisterShelter` call in C#, scenes, prefabs, or assets. Event subscribers are owned by A1, A2, E2, F1, U3, and Z4; their broader packets remain outside this wave.
- Checked S3 input/visual boundary: New Input System events are translated into ShelterController requests; presentation filters invalid results and passes absolute cells to the Z3-owned outline API.

## Pending edges and next-wave handoff

- **Native verification remains Pending:** Unity import/compile, serialized scene binding, Play Mode, and actual gameplay behavior were not run. P0/P1 must establish an approved Dev validation setup; X1 owns later runtime traces. No historical test result is treated as fresh evidence.
- P1/P2 must verify Shelter TargetTilemap versus terrain origin alignment and actual scene references. Do not infer a runtime coordinate failure from static source alone.
- Keep Barrier partial registration/reset behavior, Shelter candidate availability, public registration intent, static-event cleanup interpretation, and S3 late-reference recovery as unresolved follow-ups until their owners establish intended contracts and evidence.
- Small contract handoff to Wave 3: [ShelterController](../../../Dev_Shelter/Scripts/ShelterController.cs) is the public Shelter gateway. S1 groups enabled zones and may produce an invalid result if no eligible tile exists. S2 commits placement and mitigation state before events; `OnShelterPlaced` precedes `OnSheltersChanged`. Candidate-based player placement validates first, while the separate public `RegisterShelter` API currently bypasses that check. Baseline population is authored legacy data through Z4; Shelter does not own live-water authority. S3 input delegates validity and placement to the controller; presentation owns ghosts/outlines and sends absolute-cell requests through the ZoneController/Z3 channel contract. Wave 3 Communication precedes Evacuation, which should use the controller's Shelter population/mitigation and change-event seams rather than state internals.

Wave 2 stops here. No Wave 3 packet was started and no code fix was applied.
