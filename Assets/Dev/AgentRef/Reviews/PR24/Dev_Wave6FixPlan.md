# Wave 6 first-round fix plan

[Wave 6 checkpoint](wave6-checkpoint.md) | [L1 Standards](L1-standards.md) | [L2 Standards](L2-standards.md) | [Deferred work](Dev_DeferredReviewWork.md)

## Opening briefing ownership

Before merging, make `GameIntroOutroSequenceController` the single owner of shared briefing visibility and transitions. `ScenarioIntroController` currently creates or finds `AdvisorMainController`, resets the briefing and schedules it to reopen; `AdvisorMainController` binds Inspect and Close and hides both host and root. Remove the competing visibility writes and delayed reopening, retaining the needed risk request, small-advisor restoration and weather notification behavior. Inspect must only advance and start weather after the risk action is actually accepted; verify the risk manager's void return does not falsely imply an overlay was displayed. Close should complete the fade once, and an early dismissal must not reopen the briefing. Preserve required initialization and event consumers while consolidating callbacks. Verify early and delayed Inspect/Close, missing risk dependencies, fade, small advisor and weather in Play Mode.

`AdvisorMainController` is currently dynamically added if absent, but provides risk, button, small-advisor and event behavior; its existence is conditional and its responsibilities must be transferred or deliberately retained before removing it. Changes to its source require resolving the repository prohibition on writing to `Assets/Game`; shared `Assets/Dev/Scripts` is also read-only under the Dev folder policy. No source implementation has been made.

## Remove legacy score trigger

Remove the sequence controller's legacy `WaterSimulator.OnSimulationStarted` subscription, lookup, serialized references and associated legacy flood-start path; inspect serialized and code callers before removing public entry points. Temporarily trigger the existing score delay from the refactored WaterController successful-start signal, pending the phase and time systems described in deferred work. WaterController currently exposes reset and step events, not a start event; add an explicit successful-start notification rather than treating reset or initialization as start. Handle startup order and avoid duplicate timer starts or unwanted retriggers on resume. Source edits are blocked by the shared Dev folder policy.

## Weather

- Reject unrelated particle systems and ambiguous discovery; require the intended `Rainfall` particle system and report a clear error if absent. The pinned PlayableTilemap has one, but other scenes or missing references are not guaranteed to. Bind lightning deliberately rather than accepting an arbitrary controller.
- On disable, stop the rain transition and delayed lightning, stop active rain and the lightning loop, and reset the sequence state to Clear. Avoid taking ownership of unrelated effects; verify re-enable and any spawned-strike cleanup.
- Resolve and validate rain, capture authored defaults, then compute transition targets. Schedule lightning only after successful heavy-rain entry. Check late binding, missing rain, rapid transitions and disable during an active storm.

## Flood notification

Replace `AdvisorPanelController`'s legacy water subscription with the refactored `WaterController` successful-start notification shared with the score timer. Its existing reset event is not a start signal; startup, reset, pause/resume, subscription cleanup and late subscribers need explicit semantics so the message is neither missed nor duplicated. Verify the configured scene and flood notice in Play Mode.

## Settings

The Settings button has no callback and no settings screen was found in the reviewed UI. Await the user's intended action before specifying its first-round implementation.

## Barrier notification document — first round

**Problem.** `BarrierController.ShowMessage` logs the message and calls `NpcToastController.Show`, but the active `NpcSystem` in PlayableTilemap has that controller without a `UIDocument` on the same GameObject. The controller returns during `OnEnable`; subsequent messages are silently dropped because the visual elements were never bound. No UXML or prefab containing its required element names was found. [Controller](../../../../Game/Features/UI/Scripts/UI_Advisor_Scripts/NpcToastController.cs) · [Barrier caller](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L666) · [Scene](../../../../Game/Content/Scenes/PlayableTilemap.unity#L79347)

1. Create a Dev-owned UI Toolkit UXML and USS for the notification, following existing HUD styling. Provide `npc_toast` and `npc_toast_text`; include `npc_toast_name` for speaker messages. Define `hidden`, `npc-toast-bottom` and `npc-toast-top` so the existing controller can hide and position the panel. Ensure the document background and noninteractive elements do not intercept gameplay clicks, and text remains readable at the existing panel scale.
2. In a Dev-owned copy of PlayableTilemap, attach a `UIDocument` to the existing `NpcSystem` GameObject, because the current controller uses `GetComponent<UIDocument>()` and has no document assignment field. Set its source asset to the new UXML, use the existing gameplay Panel Settings, and choose a sorting order after checking overlap with the HUD, popups, briefing and score. Keep the existing notification controller and its configured timings; avoid a duplicate singleton. Document the exact integration needed for the production scene after the Dev changes are accepted.
3. Verify Unity import and compilation, then run the Dev scene. Confirm no missing-document or missing-element error, and trigger an actual barrier action that calls `ShowMessage`: the message should appear after the configured delay, type out, remain visible, then disappear. Exercise repeated messages, both anchor positions, an empty speaker, screen scaling, interaction with other panels and input passthrough. Confirm only one notification controller exists and that disabling/re-enabling the document or controller does not leave an unusable view.

**Boundary:** do not edit the production scene or controller in `Assets/Game`. Shared `Assets/Dev` folders are read-only under the project guidelines; create implementation assets and the scene copy in a dedicated `Assets/Dev/Dev_BarrierNotifications` folder. Actual integration into the production scene requires the appropriate human-authorized workflow outside those restrictions. This is a plan, not an implemented fix.

