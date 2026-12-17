# Z3 Spec review
[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z3-standards.md)

Reviewed `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b` (HEAD verified). No independent acceptance criteria or linked issue were supplied. **Confirmed Spec defects: 0.** Source comments and the permitted ownership/configuration claims are the available specification; historical test claims were not used as verification.

**Advisory — persistent suppression for a conditional configuration; acceptance unknown.** The serialized policy has separate hover/persistent barrier-hide flags ([ZoneOutlineVisibilityController.cs:12–13](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs#L12)); its policy calculation independently sets persistent suppression ([:74–78](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs#L74)). With hover hiding false and persistent hiding true, enter active barrier mode with a populated persistent channel. `Update` skips the barrier branch ([:43–50](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs#L43)). Existing visible lines stay visible because `ConfigureVisibility` only records flags ([ZoneOutlineRenderer.cs:107–110](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs#L107)). Submit a replacement while the mode remains active: `Show` hides it ([:174–178](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs#L174)), but the next policy update restores it ([ZoneOutlineVisibilityController.cs:53–55](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs#L53)), and `SetPersistentVisibility(true)` bypasses suppression ([ZoneOutlineRenderer.cs:209–215](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs#L209)). This conflicts with an intuitive independent-toggle reading and the public visibility comment that interaction suppression applies ([ZoneController.cs:325–327](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L325)), but the renderer explicitly preserves legacy flag quirks ([:175](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs#L175)); the preserved configuration uses both flags true. Therefore this is not established as a new acceptance failure. Clarify intended nondefault behavior before changing it.

**Actual verification:** one focused source/diff trace; no compilation, harness, test execution, Unity import, or Play Mode. A targeted base-source lookup for the retired legacy path failed because that path is absent at the fixed base; parity remains unverified. No additional confirmed mismatch found in resource disposal, isolated pools/masks, replacement/clear paths, or input/policy cleanup under the documented fixed-map ownership.

**Pending:** native line rendering, Unity callback ordering, deferred destruction, and missing/restored reference behavior need native confirmation. Native baseline remains Pending.

## Coverage appendix

All ten owned files reviewed in the fixed diff (each added):

- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs.meta)

Secondary context only, not reviewed ownership: Z2 [ZoneController.cs:1–62,236–495](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L1) (renderer startup, public semantics, world-segment preparation and lifecycle); B1 [BarrierController.cs:76–114](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L76) (mode getter/disable behavior); D1 attempted base-only retired source lookup (no content available). Also read [AGENTS.md](../../../../../AGENTS.md), guidelines, [ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md), and the retirement record ownership paragraph/preserved configuration table. No gameplay, scene, inventory, or test edits.

U1/tool handoff: after acceptance clarification, a deterministic check can exercise the false/true flag transition and cached replacement; source reasoning alone establishes the branch path. Native checks should separately confirm both-true saved configuration, root/input/policy disable/re-enable, assigned-resource preservation, and teardown ordering. These are advisory checks, not checks executed by this reviewer.
