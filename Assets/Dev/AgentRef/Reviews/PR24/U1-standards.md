# U1 Standards review
[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](U1-spec.md)

Base `d2956f773a717cbafa03419472bd094e6c617ea3`; head `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Reviewed the scoped three-dot diff and final navigation sources; no Spec assessment.

**One finding: P2 — revalidate navigation after synchronous visibility callbacks.** [UIManager.cs:139–149](../../../Dev_UINavigation/Scripts/UIManager.cs#L139) calls `OpenPanel(PreparationCards)`, then unconditionally continues opening ExtraInfo. A `PanelVisibilityChanged` subscriber that closes Preparation when it becomes visible leaves ExtraInfo as the sole stack entry, despite the documented parent invariant. Separately, a subscriber disabling the manager during `RefreshVisibility()` runs `OnDisable()` and nulls both controllers; the subsequent `GetDefaultFocusElement(panelId)` dereferences one at [UIManager.cs:315](../../../Dev_UINavigation/Scripts/UIManager.cs#L315). These are source-level synchronous call traces, not executed Unity reproductions. This breaches [guidelines.md](../../guidelines.md), Controller Script Rule 10 (controllers enforce system invariants), and undermines the event-after-state contract under reentry. Recheck active/initialized state and required parent/top entry after notifications, and resolve focus only for the resulting live top panel. Location: `OpenPanel`, lines 139–149; supporting lifecycle lines 71–76, 313–323.

**Contract reviewed:** UIManager is the typed public navigation gateway; popup controllers bind only their injected subtrees, consume nested info interactions, and dispose every registered callback. They contain presentation/navigation rather than gameplay policy. Open membership is separate from top-panel visibility; hosts are retained across close/remount, hidden panels are disabled, ExtraInfo disables MainLayer, and closing descendants restores saved focus. Controller naming and ordinary-object popup lifetimes are explicitly allowed by the local setup guide. No additional baseline smell is warranted; the required gateway is not a Middle Man finding.

**Executed:** focused static source/diff review, metadata/GUID comparison and exact old-GUID reference searches. Scoped `git diff --check` reports metadata whitespace; omitted as tooling-enforced. The guide's Roslyn checks were not rerun.

**Pending / advisory native checks:** no delivered navigation scene; Unity rendering, pointer/keyboard Submit propagation, popup picking versus world input, focus restoration/trapping, callback counts through enable/remount, external Actions 3/4 bindings, fonts/images, narrow layouts and other-document stacking remain Pending. The setup guide's phase-routing and overlap limits are intentional; the accepted Z3 input/policy/rendering boundary is not reopened here. No Unity or gameplay tests executed.

## Exact primary coverage appendix

All paths below are relative to `Assets/Dev/Dev_UINavigation/`.

| # | Path | Review coverage |
| --- | --- | --- |
| 1 | [Dev_Setup.md](../../../Dev_UINavigation/Dev_Setup.md) | Complete setup, lifecycle, compatibility limits and verification claims. |
| 2 | [Dev_Setup.md.meta](../../../Dev_UINavigation/Dev_Setup.md.meta) | Text importer and GUID. |
| 3 | [Scenes.meta](../../../Dev_UINavigation/Scenes.meta) | Folder metadata; no scene delivered. |
| 4 | [Scripts.meta](../../../Dev_UINavigation/Scripts.meta) | Folder metadata. |
| 5 | [Scripts/UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs) | Typed boundary, registry/stack, events, reentry, lifetime/remount, focus/modal state. |
| 6 | [Scripts/UIManager.cs.meta](../../../Dev_UINavigation/Scripts/UIManager.cs.meta) | Mono importer and GUID. |
| 7 | [Scripts/UIPanelId.cs](../../../Dev_UINavigation/Scripts/UIPanelId.cs) | Typed panel and drainage information identifiers. |
| 8 | [Scripts/UIPanelId.cs.meta](../../../Dev_UINavigation/Scripts/UIPanelId.cs.meta) | Mono importer and GUID. |
| 9 | [Scripts/PreparationCardsPanelController.cs](../../../Dev_UINavigation/Scripts/PreparationCardsPanelController.cs) | Scoped drainage/close bindings, event consumption, symmetric disposal. |
| 10 | [Scripts/PreparationCardsPanelController.cs.meta](../../../Dev_UINavigation/Scripts/PreparationCardsPanelController.cs.meta) | Mono importer and GUID. |
| 11 | [Scripts/ExtraInfoPanelController.cs](../../../Dev_UINavigation/Scripts/ExtraInfoPanelController.cs) | Scoped header/footer bindings, typed information validation, disposal. |
| 12 | [Scripts/ExtraInfoPanelController.cs.meta](../../../Dev_UINavigation/Scripts/ExtraInfoPanelController.cs.meta) | Mono importer and GUID. |
| 13 | [UI.meta](../../../Dev_UINavigation/UI.meta) | Folder metadata. |
| 14 | [UI/Dev_SharedUIRoot.uxml](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uxml) | Empty named layers, picking modes and relative stylesheet. |
| 15 | [UI/Dev_SharedUIRoot.uxml.meta](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uxml.meta) | UXML importer; new GUID differs from similarity-matched old metadata. |
| 16 | [UI/Dev_SharedUIRoot.uss](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uss) | Full-root hosts, preparation inset, popup positioning. |
| 17 | [UI/Dev_SharedUIRoot.uss.meta](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uss.meta) | USS importer; new GUID differs from similarity-matched old metadata. |

## Secondary evidence appendix

- Read [AGENTS.md](../../../../../AGENTS.md), [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), [Assets/README.md](../../../../README.md), [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md), [Assets/Dev/AgentRef/UIArchitectureReference.md](../../UIArchitectureReference.md) and the short [Assets/Dev/AgentRef/Records/2026-10-14-ui-navigation-stage-1.md](../../Records/2026-10-14-ui-navigation-stage-1.md) record. No full PR history, inventory, plan or other-axis report read.
- Inspected the base versions of [Assets/Dev/Dev_Scripts/UI_UXML_USS/UI Editor/Quiz.uss.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Dev_Scripts/UI_UXML_USS/UI%20Editor/Quiz.uss.meta) and [Assets/Dev/Scripts/UI_UXML_USS/UI Editor/Card.uxml.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/UI_UXML_USS/UI%20Editor/Card.uxml.meta). Old GUIDs `70d79d66f87604289b63a6d64e6994e4` and `d3295f0d72b1e402d8a66356373fba34` differ from new root GUIDs `48d9528f00a6428995dcf221eb34a02b` and `ca4a0078d1af45368bedf1a4f77811b3`. Exact searches found base references in Quiz UXML and PlayableTilemap; neither old GUID remains under current `Assets`. Similarity labels therefore do not establish asset identity; no navigation-specific GUID regression established.
- Used coordinator-provided U2 callsite summary for Actions root injection/release, visibility subscription handoff, Button7 styling/navigation and legacy fallback. Did not independently review caller implementations. Native compatibility with U2/L1/Z5/P3 remains Pending with their owners.
