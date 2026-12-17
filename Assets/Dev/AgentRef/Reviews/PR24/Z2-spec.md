# Z2 Spec review

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z2-standards.md)

Base `d2956f773a717cbafa03419472bd094e6c617ea3`; HEAD `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. One static pass of the ten assigned added rows. Acceptance criteria remain unknown: the supplied PR context lists systems without a linked issue. Review uses explicit guide/API claims and the supplied final-ownership/fixed-map claims; no inferred feature scope.

## Findings

**[P2] Update the setup guide for the retired adapter.** [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md:25–30](../../../Dev_ZoneSystem/ZoneSystem.md#L25) claims “`FloodDefenseBoxStamp` remains the compatibility adapter” and directs users to add ZoneController beside it. This contradicts the final retirement claim ([Assets/Dev/AgentRef/Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md:3,96](../../Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md)): the stamp is removed and ZoneController independently owns queries and outlines. Following the guide cannot configure the described current system; assigning only the three listed map sources also omits the required outline root, which rejects renderer initialization when absent ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs:418–425](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L418)). Replace the historical setup with the current independent owners and required outline-root assignment, or clearly label the entire guide historical and link current setup.

No additional demonstrated mismatch in the reviewed runtime claims. Gateway/readiness/conversion/boundary APIs match guide lines 8–11. Mutable tile aliases are expressly allowed, so their mutation risks are advisory rather than an invented read-only requirement. Unknown single GEOIDs preserve outlines; ready null/empty batches clear; failed readiness/resource guards preserve channel contents ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs:245–285,338–365](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L245)). Requested visibility survives replacement and transient hiding through the renderer mask ([Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs:325–335](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L325); [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs:150,188–215](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs#L150)). Direct hover, barrier, shelter, communication and baseline caller excerpts use compatible GEOIDs, channels and absolute tile cells.

## Uncertainties

Native lifecycle/rendering is **Pending P0**. No Unity import, compilation, Play Mode, tests or harness ran in this review. Historical record results are claims, not fresh verification. Runtime map/content replacement is unsupported under the supplied fixed-session policy ([Assets/Dev/AgentRef/Records/ZoneSystem_Stage5J3A_StartupGridSafety.md:13](../../Records/ZoneSystem_Stage5J3A_StartupGridSafety.md)); no replacement support is required here.

## Coverage appendix

Owned rows, reviewed completely:

- [Assets/Dev/Dev_ZoneSystem.meta](../../../Dev_ZoneSystem.meta)
- [Assets/Dev/Dev_ZoneSystem/AutomatedTesting.meta](../../../Dev_ZoneSystem/AutomatedTesting.meta)
- [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode.meta](../../../Dev_ZoneSystem/AutomatedTesting/EditMode.meta)
- [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor.meta](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts.meta](../../../Dev_ZoneSystem/Scripts.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem.meta)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs)
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs.meta)
- [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md)
- [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md.meta](../../../Dev_ZoneSystem/ZoneSystem.md.meta)

All eight metadata rows carry asset/folder identities only; no additional behavior specification found. No Standards assessment performed.

Secondary contract/caller excerpts, not whole-owner reviews:

| Owner | Path | Lines inspected |
| --- | --- | --- |
| Z1 | [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs) | 1–47,104–159 visible; middle build excerpt truncated; confirms return aliases/inverse lookup |
| Z3 | [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs) | 70–245; availability, show/clear and requested visibility |
| Z3 | [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs) | 43–83; query/set success and retry |
| B2 | [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementInput.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementInput.cs) | 20–43; world query |
| S3 | [Assets/Dev/Dev_Shelter/Scripts/ShelterPresentation.cs](../../../Dev_Shelter/Scripts/ShelterPresentation.cs) | 143–190; absolute cells and channel submissions |
| C3 | [Assets/Dev/Dev_CommunicationSystem/CommunicationPresentation.cs](../../../Dev_CommunicationSystem/CommunicationPresentation.cs) | 152–182; normalized GEOIDs and batch submission |
| Z4 | [Assets/Dev/Scripts/Zones/ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs) | 234–250; batch submission/failure handling |

Spec references: [Assets/Dev/AgentRef/Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md](../../Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md) opening/final ownership claims and [Assets/Dev/AgentRef/Records/ZoneSystem_Stage5J3A_StartupGridSafety.md:13](../../Records/ZoneSystem_Stage5J3A_StartupGridSafety.md). The retirement record was accidentally read beyond the requested excerpts; its historical gate results are not adopted as review evidence. AGENTS.md, guidelines.md and code-review SKILL.md were read for review boundaries. A targeted symbol search identified direct caller locations; no whole PR/history/other-axis report was read.

## Contract and advisory cases

`ZoneController` lazily builds the index; query failure yields false/null. Coordinates use normalized tile = cell − origin. Boundary results delegate to Z1 geometry. Outline setters require the renderer and ready nonempty zone index; clear/visibility require only the renderer. Valid batches replace one channel, skipping unknown entries; empty batches clear it. Independent requested masks survive replacement and temporary suppression.

Advisory cases for future native verification: cold/late readiness; missing/destroyed outline root; unknown single versus all-unknown/null batch; hidden-channel replacement; channel isolation; offset origins and absolute shelter cells. Mutable returned sets can diverge from the inverse lookup after external mutation; explicitly permitted compatibility aliases mean callers should avoid mutation. No new correctness requirement is inferred from that exposure.

Actual verification: static control-flow and direct caller comparison only. Pending edges: Z2↔Z1 geometry/index behavior beyond supplied static contract; Z2↔Z3 renderer/hover native lifecycle; Z2↔Z4 visibility integration; B2/S3/C3 caller native integration; W1/R100 loader behavior supplied unchanged; P0 native import/rendering. This report does not close those edges.
