# U1 — Spec review
[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](U1-standards.md)

Reviewed `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Primary claim source: [Assets/Dev/Dev_UINavigation/Dev_Setup.md](../../../Dev_UINavigation/Dev_Setup.md) (all 99 lines), corroborated by the short Stage 1 record. No independent issue acceptance criteria were supplied. One conditional public-contract defect found.

**P2 — Revalidate the parent after synchronous navigation callbacks.** [Dev_Setup.md:67–71](../../../Dev_UINavigation/Dev_Setup.md#L67) promises that direct ExtraInfo opening retains Preparation beneath it and parent close removes descendants. In [UIManager.cs:139–140](../../../Dev_UINavigation/Scripts/UIManager.cs#L139), `OpenPanel(ExtraInfo, DrainageMaintenanceBlitz)` recursively opens Preparation, which synchronously publishes its visibility event (`148`, `296–301`). A valid subscriber that calls `ClosePanel(PreparationCards)` when it becomes visible removes that parent. The outer call then unconditionally adds ExtraInfo (`143–149`), leaving `GetPanelOpen(PreparationCards) == false`, ExtraInfo visible, and subsequent parent close ineffective. This contradicts the explicitly stated invariant at `160–161`. Recheck readiness and parent membership after callbacks, or serialize navigation mutations. The current Actions subscriber only updates styling, so this requires an additional navigating subscriber; it is a static public-seam finding, not a reproduced scene failure.

Contract checked: typed context rejects absent/unknown information; normal flow distinguishes stack membership from visibility; only the top popup is displayed; both ExtraInfo close buttons share one close route; ordinary parent close removes descendants; retained hosts and symmetric popup disposal/rebinding support reuse. Actions handoff/visibility styling belongs to **U2**, phase visibility to **L1**, external buttons to **Z5**, authored templates to **P3**. Phase routing, unwired cards, and broader document consolidation are explicitly deferred.

Advisory checks: two visibility subscribers where the first navigates and the second compares event arguments against current visibility; disable during notification; repeated manager/document enable and remount; malformed templates; nested info pointer/click/Submit isolation; both close paths restoring focus.

Actual verification: scoped diff and source inspection, metadata inspection, targeted caller/template queries, and old-GUID searches at both revisions. No harness, compilation, Play Mode, or native input was run. The guide's compilation result is historical evidence only. **Pending — P0/native baseline owner:** Dev-scene setup, rendering, picking, keyboard/focus, modal blocking, remount behavior, overlay ordering, and asset resolution. Accepted Z3 static input/policy-mask contract does not establish native modal behavior.

## Appendix — exact owned paths

All following paths are under `Assets/Dev/Dev_UINavigation/`:

- [Dev_Setup.md](../../../Dev_UINavigation/Dev_Setup.md)
- [Dev_Setup.md.meta](../../../Dev_UINavigation/Dev_Setup.md.meta)
- [Scenes.meta](../../../Dev_UINavigation/Scenes.meta)
- [Scripts.meta](../../../Dev_UINavigation/Scripts.meta)
- [Scripts/UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs)
- [Scripts/UIManager.cs.meta](../../../Dev_UINavigation/Scripts/UIManager.cs.meta)
- [Scripts/UIPanelId.cs](../../../Dev_UINavigation/Scripts/UIPanelId.cs)
- [Scripts/UIPanelId.cs.meta](../../../Dev_UINavigation/Scripts/UIPanelId.cs.meta)
- [Scripts/PreparationCardsPanelController.cs](../../../Dev_UINavigation/Scripts/PreparationCardsPanelController.cs)
- [Scripts/PreparationCardsPanelController.cs.meta](../../../Dev_UINavigation/Scripts/PreparationCardsPanelController.cs.meta)
- [Scripts/ExtraInfoPanelController.cs](../../../Dev_UINavigation/Scripts/ExtraInfoPanelController.cs)
- [Scripts/ExtraInfoPanelController.cs.meta](../../../Dev_UINavigation/Scripts/ExtraInfoPanelController.cs.meta)
- [UI.meta](../../../Dev_UINavigation/UI.meta)
- [UI/Dev_SharedUIRoot.uxml](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uxml)
- [UI/Dev_SharedUIRoot.uxml.meta](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uxml.meta)
- [UI/Dev_SharedUIRoot.uss](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uss)
- [UI/Dev_SharedUIRoot.uss.meta](../../../Dev_UINavigation/UI/Dev_SharedUIRoot.uss.meta)

Old similarity-paired metadata inspected at base:

- [Assets/Dev/Dev_Scripts/UI_UXML_USS/UI Editor/Quiz.uss.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Dev_Scripts/UI_UXML_USS/UI%20Editor/Quiz.uss.meta)
- [Assets/Dev/Scripts/UI_UXML_USS/UI Editor/Card.uxml.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Scripts/UI_UXML_USS/UI%20Editor/Card.uxml.meta)

Their old GUIDs (`70d79d66f87604289b63a6d64e6994e4`, `d3295f0d72b1e402d8a66356373fba34`) differ from the new stylesheet/root GUIDs (`48d9528f00a6428995dcf221eb34a02b`, `ca4a0078d1af45368bedf1a4f77811b3`). Base references were Quiz UXML line 2 and PlayableTilemap line 1330, respectively; exact HEAD searches found neither old GUID. Similarity pairing does not preserve asset identity or prove a navigation-specific broken reference.

## Appendix — secondary reads and direct queries

- [AGENTS.md](../../../../../AGENTS.md)
- [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md)
- [Assets/Dev/AgentRef/Records/2026-10-14-ui-navigation-stage-1.md](../../Records/2026-10-14-ui-navigation-stage-1.md)
- [Assets/Dev/Scripts/PanelController/ActionsPanelController.cs](../../../Scripts/PanelController/ActionsPanelController.cs) — lifecycle, injection/release, visibility subscription and styling only; U2 contract also supplied by coordinator.
- [Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/UIVisibilityGroupController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/UIVisibilityGroupController.cs) — targeted Actions document/root references; L1.
- [Assets/Dev/Scripts/Zones/HighRiskManager.cs](../../../Scripts/Zones/HighRiskManager.cs) — targeted Actions document/button binding references; Z5.
- [Assets/Dev/Scripts/Flood/FloodImpactOverlayManager.cs](../../../Scripts/Flood/FloodImpactOverlayManager.cs) — targeted Actions document/button binding references; Z5.
- [Assets/Game/Features/UI/UI_Documents/UI_HUD/ActionsPanel.uxml](../../../../Game/Features/UI/UI_Documents/UI_HUD/ActionsPanel.uxml) — targeted root/button names; P3.
- [Assets/Game/Features/UI/UI_Documents/PreparationCards/Preparation_Cards.uxml](../../../../Game/Features/UI/UI_Documents/PreparationCards/Preparation_Cards.uxml) — targeted root/header/drainage/info names; P3.
- [Assets/Game/Features/UI/UI_Documents/PreparationCards/Extra_Info_Panel.uxml](../../../../Game/Features/UI/UI_Documents/PreparationCards/Extra_Info_Panel.uxml) — targeted root/header/footer/close names; P3.
- [Assets/Dev/Dev_Scripts/UI_UXML_USS/UI Editor/Quiz.uxml](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/Dev_Scripts/UI_UXML_USS/UI%20Editor/Quiz.uxml#L2) — base old-GUID reference line only.
- [Assets/Game/Content/Scenes/PlayableTilemap.unity](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Game/Content/Scenes/PlayableTilemap.unity#L1330) — base old-GUID reference line only; no scene mutation or scene execution.

Source, tests, scenes and inventory remained read-only. Only this report was written.
