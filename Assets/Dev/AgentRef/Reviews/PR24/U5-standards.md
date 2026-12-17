# U5 Standards review

[Review plan](review-plan.md) | [Wave 4 checkpoint](wave4-checkpoint.md) | [U5 Spec](U5-spec.md)

Pinned base `d2956f773a717cbafa03419472bd094e6c617ea3` and head `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. PR commits `b4cebc3 b905838 4780006 bf289f7 e388ac8 4eefb6a 6562749`.

## Documented rule breaches

- **The Alerts getter can start baseline risk calculation.** When the cache is empty, `AlertsController.GetRiskResults` asks the baseline risk controller to calculate it. The calculation can publish `BaselineRiskCalculated` before the getter returns, causing another Alerts refresh inside the first. Controller rule 8 requires a side-effect-free getter. Let the baseline risk controller initialize the cache and Alerts render it. [Controller rules](../../guidelines.md#L49) · [AlertsController.cs:140–149](../../../Scripts/PanelController/AlertsController.cs#L140) · [ZoneBaselineRiskController.cs:291–299](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L291) · [ZoneBaselineRiskController.cs:627–635](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L627)
- **Two controllers own the Communication panel’s collapse controls.** PlayableTilemap binds `CollapsiblePanelController` and `CommunicationPanelController` to the same buttons, so both change visibility on minimize. Both reveal the restore container, but the restore button retains its own inline `display: none` and stays hidden. Give the Communication panel one owner that updates the panel and the restore button together. [Architecture UI rule 3](../../../../Game/Core/Architecture/architecture.md#L218) · [CollapsiblePanelController.cs:134–186](../../../Scripts/PanelController/CollapsiblePanelController.cs#L134) · [CommunicationPanelController.cs:180–201](../../../Dev_CommunicationSystem/CommunicationPanelController.cs#L180) · [CommunicationPanelController.cs:278–326](../../../Dev_CommunicationSystem/CommunicationPanelController.cs#L278) · [CommunicationPanel.uxml:128–129](../../../../Game/Features/UI/UI_Documents/UI_Panels_Tooltips/CommunicationPanel.uxml#L128) · [PlayableTilemap.unity:80239–80243](../../../../Game/Content/Scenes/PlayableTilemap.unity#L80239) · [PlayableTilemap.unity:80679–80680](../../../../Game/Content/Scenes/PlayableTilemap.unity#L80679)

## Other source findings

- **Late Alerts binding can leave labels stale or missing.** The retry in `AlertsController` stores label references without refreshing their text, so a late label can keep its initial value. Finding any one label also ends discovery, even if the other labels are still missing. Refresh after binding and track readiness for each expected label. [AlertsController.cs:37–49](../../../Scripts/PanelController/AlertsController.cs#L37) · [AlertsController.cs:81–137](../../../Scripts/PanelController/AlertsController.cs#L81) · [PlayableTilemap.unity:417–424](../../../../Game/Content/Scenes/PlayableTilemap.unity#L417)

**Ownership and Play Mode checks.** U1 retains the Actions panel under `MainLayer` and gates input while Extra Info is open. Check collapse and restore after modal use, remount, or document replacement. Exercise popup pointer capture and cancellation, click delivery, and camera drag over UI. The cursor manager requests scene persistence from a child of the UI object. Check cursor behavior after scene unload and on focus regain. [U1 UIManager.cs:193–256](../../../Dev_UINavigation/Scripts/UIManager.cs#L193) · [U1 UIManager.cs:269–282](../../../Dev_UINavigation/Scripts/UIManager.cs#L269) · [ButtonPopupManipulator.cs:58–93](../../../Scripts/Main_UI/UI_Overlay/Shared_UI/ButtonPopupManipulator.cs#L58) · [SimpleCameraPanZoom.cs:61–90](../../../Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs#L61) · [CursorManager.cs:14–26](../../../Scripts/Main_UI/UI_Overlay/Shared_UI/CursorManager.cs#L14) · [PlayableTilemap.unity:5337–5353](../../../../Game/Content/Scenes/PlayableTilemap.unity#L5337)

**Static verification.** The camera controller kept its GUID and scene binding after the move. Its focus method clamps to camera bounds. Unity import, compilation, and Play Mode checks are pending. [Inventory](inventory.csv) · [SimpleCameraPanZoom.cs:160–172](../../../Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs#L160) · [PlayableTilemap.unity:5190](../../../../Game/Content/Scenes/PlayableTilemap.unity#L5190)

## Owned paths reviewed

- [Assets/Dev/Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs](../../../Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs) from [Assets/Dev/FIX_Scripts/SimpleCameraPanZoom.cs](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/FIX_Scripts/SimpleCameraPanZoom.cs)
- [Assets/Dev/Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs.meta](../../../Scripts/Main_UI/UI_Controller_Scripts/SimpleCameraPanZoom.cs.meta) from [Assets/Dev/FIX_Scripts/SimpleCameraPanZoom.cs.meta](https://github.com/hnmarkin/flood-game/blob/d2956f773a717cbafa03419472bd094e6c617ea3/Assets/Dev/FIX_Scripts/SimpleCameraPanZoom.cs.meta)
- [Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/ButtonPopupManipulator.cs](../../../Scripts/Main_UI/UI_Overlay/Shared_UI/ButtonPopupManipulator.cs)
- [Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/ButtonPopupManipulator.cs.meta](../../../Scripts/Main_UI/UI_Overlay/Shared_UI/ButtonPopupManipulator.cs.meta)
- [Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/CursorManager.cs](../../../Scripts/Main_UI/UI_Overlay/Shared_UI/CursorManager.cs)
- [Assets/Dev/Scripts/Main_UI/UI_Overlay/Shared_UI/CursorManager.cs.meta](../../../Scripts/Main_UI/UI_Overlay/Shared_UI/CursorManager.cs.meta)
- [Assets/Dev/Scripts/PanelController/AlertsController.cs](../../../Scripts/PanelController/AlertsController.cs)
- [Assets/Dev/Scripts/PanelController/AlertsController.cs.meta](../../../Scripts/PanelController/AlertsController.cs.meta)
- [Assets/Dev/Scripts/PanelController/CollapsiblePanelController.cs](../../../Scripts/PanelController/CollapsiblePanelController.cs)
- [Assets/Dev/Scripts/PanelController/CollapsiblePanelController.cs.meta](../../../Scripts/PanelController/CollapsiblePanelController.cs.meta)
