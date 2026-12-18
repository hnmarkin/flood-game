# PR24 wave 1: draft remediation plan

Status: **draft for human analysis and stress testing; implementation has not started**.
Prepared 2026-11-13 against HEAD `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`.

Sources: the human wave 1 adjudication in this conversation, [wave 1 checkpoint](wave1-checkpoint.md), its Z1–Z4/U1 Standards and Spec reports, and the current source paths linked below. Human decisions supersede review recommendations. Review coverage is not evidence that a defect is fixed or that Unity runtime verification passed.

Companion: [durable deferred-work notes](Dev_DeferredReviewWork.md). This plan covers the findings the human addressed, rather than silently expanding to every wave 1 advisory or later-wave finding.

## Disposition

| Finding | Proposed treatment |
| --- | --- |
| Z1 filenames | Defer to final cleanup before the entire PR merges. |
| Z2 getter mutation | Make retrieval passive; preserve initialization through explicit readiness operations. Resolve startup dependencies as part of the fix. |
| Z2 stale setup guide | Update after confirming retirement against current source; confirmation completed below. |
| Z3 legacy input | Defer until the shared New Input System integration is complete. |
| Z3 filenames | Same final cleanup gate as Z1. |
| Z3 material method name | Rename without changing behavior; proposed name `EnsureLineMaterial`, explained below. |
| Z4 calculation/presentation ownership | Decision pending. Explain existing owners and migration constraints before choosing a design. |
| Z4 population invariant | Protect SumPerTile accumulation from overflow; propose saturation at the existing int boundary. |
| Z4 filename | Same final cleanup gate as Z1. |
| U1 Standards and Spec | One fix for the overlapping callback paths: parent/lifetime guard and post-notification focus guard. |

## 1. Z2: retrieval without implicit rebuilding

Owner: [ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs), `GetAllZoneTiles`, `EnsureZoneIndexReadyForExternalUse`, `RebuildZoneIndex`.

Correction to the initial interpretation: this is not just recovery after a failed safety check. `EnsureZoneIndexReadyForExternalUse` rebuilds whenever the index is uninitialized, including normal first use. The build clears/repopulates dictionaries and compresses terrain bounds. Returning an error instead can stop normal startup work that depended on lazy construction.

Proposed change:

1. `GetAllZoneTiles` checks current initialization/nonempty state only. Return the current borrowed lookup when ready, otherwise `null`, preserving the existing unavailable result. Do not build, clear, compress bounds, or emit gameplay events from retrieval.
2. Keep the existing explicit Ensure/Rebuild operations as the mutating readiness boundary. At operation entry, consumers that need initialization call Ensure and handle failure before reading. Do not make readiness depend on whether BarrierController or hover happened to run first.
3. Audit every direct call listed below. Add a readiness call only where no existing path guarantees it. Put a detailed diagnostic at the explicit failed operation, identifying the consumer, missing prerequisites, and retry/setup action. A Unity `Debug.LogError` plus return is different from throwing an exception: an exception aborts the caller and is not proposed for ordinary not-ready startup.
4. Keep existing borrowed-set compatibility and coordinate behavior. Separately identify `TryGet`/`TileOrigin` side effects; do not silently widen this focused change into a rewrite of every query.

Current direct callers and source observations:

| Caller | Existing path / proposed check |
| --- | --- |
| `ZoneBaselineRiskController.TryCalculateBaselineRisk` | `IsMapReady` explicitly calls Ensure before the lookup. Preserve this. |
| `FloodImpactController` calculation and coordinate diagnostic | Both current paths explicitly Ensure. Preserve null/failure handling and ordering. |
| `ShelterCandidateResolver.TryBuildZoneContexts` | `ShelterResolverContext.IsMapReady` has an Ensure operation. Verify all generation entry paths reach it. |
| `CommunicationController.GenerateCommunicationTowers` | Calls reference validation then the getter. Establish explicit zone readiness in the generation operation; reference presence alone does not construct the index. |
| `FloodImpactValidationWindow.RefreshZoneOptions` | Currently reads directly and treats null as no options. Explicitly prepare readiness at its refresh action or deliberately show unavailable state; avoid an accidental dependency on a previous gameplay query. |

Focused validation: cold query leaves the index uninitialized; explicit Ensure followed by query succeeds; invalidated query does not rebuild; failed Ensure preserves the documented unavailable result; repeat with BarrierController absent, delayed loader readiness, and more than one consumer startup order. Query reads must not compress terrain bounds. Retain fixed-map-per-session behavior.

## 2. Z2: correct the setup guide

Target: [ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md).

The [Stage5J4 retirement record](../../Records/ZoneSystem_Stage5J4_FinalLegacyRetirement.md), completed 2026-10-21, describes final stamp retirement. Current Assets contains no `FloodDefenseBoxStamp` source/metadata, and current `ZoneController` independently owns its index and renderer. Its `EnsureOutlineRenderer` rejects a missing or cross-scene outline root and performs only one bounded Start retry after Awake. These facts support updating the guide; the old co-location requirement is stale.

Replace the Stage 1 setup instructions with current ownership and Inspector wiring: map data, terrain Tilemap, loader, same-scene outline root, optional line prefab/material, hover input/camera, visibility policy, and BarrierController where barrier interaction is needed. Explain that data readiness and renderer availability are distinct. Use the explicit readiness contract finalized in step 1. Keep the former adapter only as historical context. Do not restore retired code or claim historical compilation/assertion counts as fresh validation.

## 3. Z3: name the material operation accurately

Target: [ZoneOutlineRenderer.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs), `CreateMaterialInstance` and its call in `ConfigureLineRenderer`.

The human correctly rejected `GetLineMaterial`: this operation can allocate. `CreateLineMaterial` is better about side effects but still implies fresh creation; the method usually returns an Inspector-assigned material or its cached fallback. Proposed better alternative: **`EnsureLineMaterial`**, meaning reuse an available material or attempt fallback creation. This also avoids a `GetX` name, including the initially considered `GetOrCreateLineMaterial`.

Rename only the method/call site and, if useful, add one ownership comment. Preserve assigned-material reuse, one cached fallback, shader fallback order, possible null result, and destruction of owned fallback material only. A static call-site check suffices for this name-only change; include material reuse/disposal in the later native pass.

## 4. Z4: ownership information for a human decision

**Recommended existing destination: `HighRiskManager`, subject to the behavior and migration decisions below. `UIManager` routes popup visibility/focus and should not acquire risk calculation or world-overlay policy.**

Current flow:

| Script / object | Actual responsibility and rendering technology |
| --- | --- |
| [ZoneBaselineRiskController](../../../Scripts/Zones/ZoneBaselineRiskController.cs) | Computes authored baseline risk, population and mitigation results; also currently owns highlight limit/colors, auto-highlight and show/clear commands. These presentation responsibilities caused the finding. |
| [HighRiskManager](../../../Scripts/Zones/HighRiskManager.cs) | Existing risk presenter. Binds Toolkit `action_Button3` through a UIDocument; displays outlines, labels and optional marker prefabs. Currently asks the baseline controller for outline colors. |
| [ZoneController](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) | Public zone/rendering gateway; prepares geometry and submits channel requests. |
| [ZoneOutlineRenderer](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs) | Pooled world-space `LineRenderer` objects. **Not Canvas.** |
| HighRiskManager label objects | Adds `TextMeshPro`, with a regular Renderer, in world space. Not `TextMeshProUGUI` on a generated Canvas. Assigned marker-prefab internals still depend on the prefab. |
| [UIManager](../../../Dev_UINavigation/Scripts/UIManager.cs) | Toolkit Actions/Preparation/ExtraInfo navigation, modal state and focus. No general Canvas ownership in this path. |

The UI architecture reference explicitly supports Toolkit management panels and spatial world feedback. This finding concerns responsibility placement; it does not require converting world outlines to Toolkit or creating a Canvas manager. No Canvas-management dependency was found in the inspected risk/navigation path; this is not a repository-wide inventory of every Canvas.

Proposed split for discussion:

- Baseline controller retains numerical inputs, scores, classification thresholds, results, recalculation/mitigation and data events. Risk thresholds classify game data; colors and displayed-zone limits are presentation.
- HighRiskManager owns colors, display limits, startup highlight requests and show/clear policy, then calls the ZoneController gateway. ZoneController/renderer retain geometry, channels, pooling and resource lifetime.
- Preserve two existing modes deliberately: baseline startup highlights only high-risk zones up to `maxHighlightedZones` (default 10), while explicit inspection outlines all returned zones and may add labels/markers. Simply replacing auto-highlight with `ShowBaselineRiskOverlay` changes behavior.
- Preserve the documented shared `BaselineRisk` channel's last-writer/any-clear behavior. No new arbitration system is implied by this finding.

Decisions needed before implementation:

1. Approve the existing presenter as destination, or choose a dedicated presenter if separating outline-only startup from the inspection panel is preferable. A new presenter is an option, not a requirement.
2. Decide how to preserve startup timing, Inspector color/limit values, recalculation behavior and disable cleanup when responsibilities move. Moving serialized fields between components does not migrate saved values automatically.
3. Resolve callers: `HighRiskManager` and `FloodImpactOverlayManager` consume colors; Dev `ScenarioIntroController` falls back to `ClearRiskHighlights`; **Game `AdvisorMainController` falls back to `RecalculateBaselineRiskAndHighlight`**. Removing those public methods now would break callers. The human's absolute prohibition on writing `Assets/Game` remains in force. A coordinated human change or an explicitly accepted temporary compatibility stage is required for full retirement; a forwarding shim alone does not complete the ownership cleanup.
4. Respect the shared Dev-folder policy below when scheduling source edits and serialized wiring.

Validation after design approval: identical baseline numerical outputs; both display modes retained; authored colors/limits retained; successful calculation without a renderer; correct overlay show/clear/disable behavior; fallback callers remain compilable and functional; later Unity scene inspection confirms migrated references/settings.

## 5. Z4: protect population arithmetic

Target: [ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs), `BuildZoneComputationState`, SumPerTile branch.

Yes: the immediate purpose is to prevent arithmetic wraparound and invalid downstream math. Each tile's population is already clamped nonnegative, but two `int.MaxValue` inputs wrap to `-2` in unchecked int addition. With a positive population maximum elsewhere, normalization evaluates `Log(-1)` and yields NaN. The default MaxPerZone branch does not perform this sum; no failure on current authored data was established.

Proposed policy: **saturate the aggregate at `int.MaxValue`**, using a widened intermediate or a pre-addition bound check. Clamp before narrowing, never after overflow. Keep existing int result/public APIs. Emit at most one useful overflow diagnostic per affected zone/calculation, outside getters. This prevents negative totals/invalid logs while retaining ordinary outputs. It does cap extreme totals and can tie their risk ranking; exact larger counts would require a separate wider-data contract.

Focused cases: zero, ordinary sum, exact int limit, limit plus one, two maximum inputs plus another positive-population zone, and unchanged MaxPerZone/FirstNonZero outputs. Assert nonnegative bounded totals and finite normalized risk, not merely absence of exceptions.

## 6. U1: the two callback checks

Target: [UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs), `OpenPanel`.

1. **After ensuring Preparation for ExtraInfo, before appending the child:** recheck `IsInitialized` and actual Preparation membership. Honor failure from the nested open. If a callback closed the parent or disabled/unmounted the manager, abort the outer open. Do not reopen the parent repeatedly against the subscriber's navigation.
2. **After `RefreshVisibility`, before resolving/focusing a controller:** recheck current initialization and that the requested popup is still the live, visible top entry. Resolve focus only then. A subscriber may close the popup, navigate elsewhere, disable the manager or unmount the document. A null-conditional on `Focus` alone cannot protect the controller dereference inside `GetDefaultFocusElement`.

Return success consistently with the resulting live open state. These are two guard locations, each checking the relevant invariant, rather than only two boolean expressions. They address both the Standards and Spec report; do not count them as separate fixes. No event queue or navigation rewrite is proposed.

Focused cases: direct ExtraInfo normal flow; Preparation callback immediately closes Preparation; callback disables manager while either popup opens; callback closes requested popup or navigates elsewhere before focus; ordinary child/parent close and repeated opening. Confirm no orphan ExtraInfo, no disposed-controller dereference, and no focus stolen from the resulting top popup. Native Toolkit focus/picking still needs an appropriate Dev scene.

## Execution boundaries and proposed order

This deliverable changes documentation only. No code, scene, prefab, settings, original review finding or inventory status is changed. No tests or compilation have been run for this planning pass.

All future work must remain under `Assets/Dev`; never write `Assets/Game`. General guidelines additionally make shared `Assets/Dev/Scripts` read-only for Codex. Z4's current source, HighRiskManager and ScenarioIntroController are there. Proposed compliant preparation is to relocate affected scripts with their existing `.meta` files into a dedicated `Dev_FEATURE` folder before editing, with human agreement on scope and preserved GUIDs. Avoid copied duplicate classes. Do not silently edit the shared originals. This constraint does not block writing these AgentRef planning documents.

After plan analysis: (1) finalize Z2 readiness behavior, material name and saturation policy; (2) implement Z2 readiness/guide, Z3 rename and U1 guards in small reviewable changes; (3) implement overflow after settling its allowed file location; (4) handle Z4 ownership only after its design/caller/serialized-data decisions; (5) perform focused verification and record actual results; (6) leave the deferred ledger open through input migration and final whole-PR filename cleanup. Do not commit, push or claim merge readiness as part of this draft.
