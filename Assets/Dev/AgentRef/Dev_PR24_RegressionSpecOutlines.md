# Regression test spec outlines for PR #24 after PR #39

These are 13 local outlines for the `to-spec` workflow. Each gives the problem, the intended behavior, the highest practical test entry point, and the acceptance cases to expand into user stories. The proposed entry points are for review before turning these outlines into GitHub specs.

The review covers all 25 Markdown files currently in `Reviews`, with the 76 packet reports removed by `f5587bc` available in its parent for historical finding details. Merged source at `d51c88f` takes precedence over pre-merge status notes. The accepted `VERIFY-01` run supplies Dev fixture evidence for the fixes it exercised. Its direct calls, synthetic UI events, and internal lookup probes leave specific input and rendering cases for automation. [Review summary](Reviews/PR24-review-summary.md) · [Round-one master](Reviews/PR24/Dev_Round1Master.md) · [Integrated evidence](Reviews/PR24/Dev_TestingHandoff.md#verify-01-disposition---user-acceptance)

## The Water System test standard

- Use small deterministic fixtures with visible Arrange, Act and Assert sections. Use a sparse, non-square map with a non-zero origin when coordinate conversion is under test. Use hand-computed results, exact event counts and explicit tolerances for numeric results. [Water scenario tests](../WaterSystemRefactor/AutomatedTesting/EditMode/WaterScenarioTests.cs) · [Water map tests](../WaterSystemRefactor/AutomatedTesting/EditMode/WaterMapStateTests.cs)
- Start at the player-facing controller, public query, command or event. Assert visible state, the result observed inside the notification, and failure behavior. Reuse test-only builders for setup and clean up temporary GameObjects, assets, subscriptions, input devices and time settings. Keep assertions independent of private fields or internal caches. [Water lifecycle tests](../WaterSystemRefactor/AutomatedTesting/PlayMode/WaterLifecyclePlayModeTests.cs) · [Water Barrier atomicity test](../WaterSystemRefactor/AutomatedTesting/PlayMode/Dev_WaterBarrierAtomicityPlayModeTests.cs)
- Use EditMode for calculations and synchronous controller contracts. Use PlayMode for event lifetimes, frame-separated gestures, live UI Toolkit picking and focus, scene components, and Tilemap or renderer output. Use Editor validation for serialized asset and reference checks. Run focused fixtures and then the relevant suite in Unity `6000.0.63f1`, retaining NUnit XML. The renderer tests assert actual Tilemap tiles and tint, which caught a regression in which a refresh erased the assigned color. [Water runbook](../WaterSystemRefactor/AutomatedTesting/WaterTestRunbook.md) · [Water test report](../WaterSystemRefactor/AutomatedTesting/WaterTestReport.md)

Suggested first batch for the merged behavior is **2, 3, 6, 7 and 8**. Outline **1** captures the reported world-click bug and belongs to the deferred Tool State FSM work. Outlines **9–13** cover focused UI, weather, and import gaps. Each outline marks the boundaries that still need an owner or product decision.

## 1. Block world clicks under modal overlays

**Problem and outcome.** Extra Info can receive a pointer event while an active Barrier, Shelter, Communication or Evacuation tool also reads the mouse and acts on the world target beneath it. Pending Barrier entry can also become active after Shelter takes placement mode. A blocking overlay consumes gameplay input, and only the committed tool can act when world input resumes. **Status.** Known deferred problem under the Tool State FSM. The simultaneous Barrier/Shelter state was reproduced with direct calls. The review found the modal click path in source and left a real input regression test open.

**Test entry point and fixture.** PlayMode through the shared Tool State FSM/input entry point once available, with a mounted Extra Info document, camera and a valid target for each tool. Drive a pointer through the actual input backend used by each tool. A dispatched UI `ClickEvent` or `panel.Pick` alone can establish Toolkit behavior only. During the migration, any tool that still polls legacy input needs an end-to-end input path for that backend or a separately recorded native smoke check.

1. Parameterize Barrier placement, Shelter placement, tower activation and route selection. First prove the target responds without the modal. Open Extra Info and repeat over the same mapped target. Assert the UI receives the intended action and world counts, selections and commit events stay unchanged.
2. Close the overlay by clicking above the valid target. Assert that the closing gesture itself performs no world action. A fresh click after close reaches the current tool exactly once.
3. Hold Barrier entry pending on map readiness, enter Shelter placement, then make the map ready. Assert Barrier cannot claim input afterward. Cover Barrier-to-Communication and the reverse, Escape, denied entry, and disable while waiting. Assert selected styles and previews agree with committed ownership and the switch gesture performs no world action.
4. When inspection hover ownership lands, switch between visible route and tower tooltips, remount the shared document, then exit inspection. Assert the outgoing tooltip clears and only the active tool responds to hover.

Keep the policy for coexistence of passive previews with the Tool State FSM owner. The passive Barrier toast has its own inverse contract in outline 2. [Wave 8 modal finding](Reviews/PR24/wave8-checkpoint.md#standards) · [Tool arbitration and overlay deferral](Reviews/PR24/Dev_DeferredReviewWork.md#d-w4-01--u2-tool-mode-arbitration) · [Reproduced pending Barrier conflict](Reviews/PR24/Dev_TestingHandoff.md#verify-01-continuation---populated-rebuild-and-tool-switch)

## 2. Show Barrier toasts without stealing map input

**Problem and outcome.** The original scene lacked the toast document on `NpcSystem`. In the Dev fixture, the toast then intercepted picks until the root and labels were made non-pickable in UXML. Disabling the controller could leave a toast stranded. A placement or rejection message appears once, clears correctly and lets a world click through. **Status.** Dev toast wiring and the picking fix are present. The merged `NpcToastController` calls `HideNow` on disable. Production toast document wiring remains a separate scene concern.

**Test entry point and fixture.** PlayMode through a real Barrier action and a mounted toast document based on the Dev fixture. Share the pointer fixture with outline 1 when feasible. Use direct `Show` only for narrowly scoped toast timing and lifetime cases.

1. Complete a valid placement, then attempt a duplicate. Assert the appropriate visible message for each, one successful placement event, and no extra placement on the duplicate. Use short, configured delay and hold values and bounded waits.
2. With the toast visible at a valid target, pick over its body and each label, then click through the normal input route. Assert the toast and labels do not take the pick and the underlying world action happens exactly once. Include a toast-hidden control case.
3. Exercise top and bottom anchor, empty speaker, and a replacement message during typing or hold. Assert the latest message displays and an old timer cannot hide it. Disable while the toast is visible, then re-enable or remount and show a fresh message. Cover both anchors at a narrow and standard viewport using layout assertions.

Use the authored template in the test. A successful `Show` call or a log message alone cannot establish visible binding. [Barrier toast plan](Reviews/PR24/Dev_Wave6FixPlan.md#barrier-notification-document--first-round) · [Toast fixture evidence](Reviews/PR24/Dev_TestingHandoff.md#continuation--advisor-late-binding)

## 3. Commit a whole Barrier or preserve the previous state

**Problem and outcome.** One placement can produce multiple Water edges. A later rejected edge could previously leave an earlier edge written, and a Water reset could lose committed height or seepage. Barrier records, previews and Water edges remain coherent across rejection, retry, step and reset.

**Test entry point and fixture.** PlayMode through the Barrier placement flow and `WaterController` queries and reset notification. Use a tiny map at a non-zero origin with both edge orientations, one map exterior edge, a pre-existing edge and a second interior edge the Water map cannot accept. Barrier currently commits behind its input path. Prefer the existing gameplay entry or one narrow seam at the Barrier input/controller boundary if driving legacy input in tests is impractical.

1. With a visible preview and an existing Water edge, reject the placement on a later edge. Assert all prior edge heights and seepage, placement count, preview, committed outline and success event counts are preserved. Cover unavailable Water independently from mixed edge validity.
2. Restore eligibility and repeat the same placement. Assert one successful commit, one relevant notification, correct absolute X/Y edge coordinates, and no change to the padded exterior. A duplicate zone yields no extra record or success notification.
3. After a successful placement, step and reset Water. Assert the first reset observer sees both committed edges with their original height and seepage. If replay fails, assert the previously published grid and run identity survive, with no reset event. Also cover disable while entry waits for map readiness and recovery while still enabled.

The existing Water PlayMode regression already covers lower-level mixed-batch overwrite rejection and replay visibility. The existing Barrier EditMode tests cover placement-state bookkeeping. The added regression is the full placement boundary, where review probes had mixed evidence. [Round-one Barrier results](Reviews/PR24/Dev_Round1Status.md#barrier-and-shelter) · [Integrated boundary notes](Reviews/PR24/Dev_TestingHandoff.md#verify-01-continuation---integrated-boundaries-and-readiness) · [Existing Water coverage](../WaterSystemRefactor/AutomatedTesting/PlayMode/Dev_WaterBarrierAtomicityPlayModeTests.cs)

## 4. Read Zone and baseline risk without triggering initialization

**Problem and outcome.** Reading the Zone index could initialize it. Alerts could also initiate a risk calculation, and an unchecked sum could corrupt population and risk. Reading Zone or a completed assessment stays passive, while explicit initialization and recalculation publish coherent results.

**Test entry point and fixture.** EditMode via `ZoneController.GetAllZoneTiles`, explicit readiness/rebuild methods, and `ZoneBaselineRiskController.RecalculateBaselineRisk` and `TryGetCompletedBaselineRiskResults`. Use two small zones and an offset Tilemap. Extend the calculation through the controller even if arithmetic is also tested in isolation.

1. Query before loader readiness and with source data present but the index cold. Assert unavailable results, unchanged readiness and Tilemap bounds. Run explicit build, read the expected cells and GEOID, then invalidate and confirm another read leaves the index cold.
2. Use zero, ordinary values, exact `Int32.MaxValue`, max plus one and two max inputs. Assert only overflowing `SumPerTile` cases saturate and log one diagnostic per affected zone and calculation. Assert the second zone is unaffected, normalized risk is finite, and `MaxPerZone` and ordered `FirstNonZero` return their own expected values.
3. From the completed-risk callback, read the result and verify final population and ranking are already available with no nested calculation. A cold reader observes unavailable data. Outline 9 exercises the same contract through the Alerts UI.

Existing Zone geometry tests cover cardinal boundaries, edge ordering, and legacy coordinate derivation. Ownership of risk colors and disputed visibility flags remains with the relevant owners. [Zone and risk fixes](Reviews/PR24-review-summary.md#zone-lookup-and-readiness) · [Population probes](Reviews/PR24/Dev_TestingHandoff.md#continuation--advisor-late-binding) · [Zone review models](Reviews/PR24/model-test/Z2-review-GPT-6.1-Sol.md)

## 5. Prevent invalid Shelter registration through any entry point

**Problem and outcome.** Callers could bypass candidate rules by registering directly. A player click and public registration both respect current eligibility and the configured duplicate policy, and placement observers see committed capacity and mitigation.

**Test entry point and fixture.** EditMode via `ShelterController.TryRegisterShelter` and `HandlePlacementClick` against the same minimal candidate fixture. Use PlayMode only for the actual click, ghost or outline lifetime. Build on `Dev_ShelterRegistrationTests`, which already covers missing or invalid candidates, caller inputs, duplicate policy and callback order.

1. Add a generated candidate that becomes stale between preview and commit, then try both entry paths. Assert both refuse, preserve placements and mitigation, and publish no success. Refresh to a genuinely valid candidate and prove both entry paths work in separate fixture runs.
2. Cover the placement cap and a duplicate with duplicates disabled or explicitly enabled where that behavior is configured. Inside the placement callback, read the committed record, protected population and mitigation. If the renderer is in scope, show that cancellation or disable clears the ghost without placing anything.

Candidate clearance tuning and origin/recovery behavior raised in older inline and packet reviews require a defined contract or reproduction before adding assertions against them. [Shelter review](Reviews/PR24/wave3-checkpoint.md#spec-adjudication) · [Committed Shelter behavior](Reviews/PR24/Dev_Round1Status.md#barrier-and-shelter) · [Existing Shelter regression tests](../Dev_Shelter/AutomatedTesting/EditMode/Editor/Dev_ShelterRegistrationTests.cs)

## 6. Rebuild Evacuation routes and keep selection coherent

**Problem and outcome.** A failed rebuild could erase working routes, callbacks could confirm stale selections, and a hidden route could still receive clicks. Failed rebuild preserves the committed route set and allocation. A successful empty rebuild clears both. A player can select only a route that is shown.

**Test entry point and fixture.** Use `RefreshEvacuationRoutes`, `TrySelectRoute` and the population queries for deterministic controller cases. Use PlayMode for route rendering and pointer selection. Use two zones and routes with one overlapping cell and one cell unique to each route, with a real Tilemap conversion at a non-zero origin.

1. Populate and select a route, then remove a required input. Call public refresh and compare all prior route records, selection, allocations and mitigation. Assert no successful build event. A broad changed notification can still occur, so assert its resulting state. Recover with a valid empty input and assert one successful build, cleared selection/confirmation and zero allocation.
2. Read remaining population when cold and from route callbacks. Assert a passive result, with no rebuild or selection change. On selection, deselection, clearing and Shelter capacity changes, assert estimated evacuees, allocated headcount and mitigation reflect the same committed state.
3. Clear, replace or hide the selected route synchronously from the selection callback. Assert no stale confirmation. Then clear from the confirmation callback and assert final state is clear and each legitimate event occurs once. Observe final state even if `TrySelectRoute` initially accepted the action.
4. Render two routes, select by a visible cell, apply a filter and click the unique cell of the hidden route. Assert it cannot be selected. Exercise shared cells, hide and reopen, and mounted-renderer visibility alongside the selection result. Existing internal drawn-cell lookup probes establish a useful baseline for this PlayMode test.

The paused Water downstream check belongs to outline 8. Future live Water passability policy and Shelter/Evacuation shared-seat semantics need their respective owners. [Evacuation round-one evidence](Reviews/PR24/Dev_Round1Status.md#evacuation) · [Public refresh and callback probes](Reviews/PR24/Dev_TestingHandoff.md#verify-01-continuation---populated-rebuild-and-tool-switch)

## 7. Regenerate Communication towers and restore the current panel

**Problem and outcome.** Tower regeneration could leave stale lookups, warnings, outlines and a selected panel. Returned data could mutate a live tower. Two panel owners and a hidden restore control could leave players unable to restore it. A rebuild synchronizes state and presentation, and each mounted panel has one working minimize and restore action.

**Test entry point and fixture.** Use `CommunicationController.RegenerateCommunicationTowers`, public queries and activation events, plus PlayMode with the authored panel and a real UI click. For activation use the normal tool path. A detached tower record is input for assertions, never a live activation target.

1. Begin with some towers, a warned zone and a selected panel. Make dependencies unavailable and regenerate. Assert that current towers, old cell targets, warnings, outlines and selected panel clear together. Start cold and restore readiness during the bounded retry. Separately cover retry exhaustion with one final diagnostic and a ready map with no eligible sites that completes empty.
2. Change a caller-visible snapshot and its served-zone list. Assert fresh queries and live warnings are unaffected. Retain a snapshot through actual activation and regeneration and verify it preserves earlier values. Regenerate synchronously in an activation callback and verify the obsolete panel stays closed.
3. Activate a tower, minimize, restore, disable/re-enable, remount the document and replace its subtree. Assert the current button is visible and produces one transition, and the detached or disabled controls produce none. Use typed Unreached, Pending and Warned counts for the tooltip assertion in outline 9.

The Communication UXML restore change is in the merged commit. Check sole scene ownership through outline 13. The 2× active sprite scale change and any change to tower radius or Shelter reservation need an agreed visual or placement rule. [Communication round-one evidence](Reviews/PR24/Dev_Round1Status.md#communication) · [Earlier placement observations](Reviews/PR24/wave4-checkpoint.md#spec) · [Visual scale disposition](Reviews/PR24/Dev_DeferredReviewWork.md#d-w7-05--confirm-tower-activation-artwork-scale)

## 8. Publish a complete Flood Impact snapshot and keep consumers current

**Problem and outcome.** Missing Water samples could be mistaken for dry cells, partial data could publish as valid, mutable rankings could diverge from GEOID lookup, and the summary and overlay could retain old mitigation or cleared impact. The validator could compare an Inspector value with metrics calculated under another cutoff. Each consumer sees the same committed snapshot or a clear unavailable state.

**Test entry point and fixture.** Use `FloodImpactController.RefreshFloodImpact`, public rankings, lookup and events. Keep the primary tests at the controller boundary. Use a PlayMode transaction with Water, routes, the live overlay and `GameStateSummaryBuilder`. Use Editor validation for the independent Flood Impact window.

1. Use two zones at a non-zero origin and hand-pick dry, below-cutoff, exact-cutoff and wet depths. Assert expected wet count, mean and rank. Fail the second zone by misaligning Water or removing one required cell. Assert no partial ranking and no successful refresh. Compare against a valid dry sample. Existing Water PlayMode tests already cover `TryGetWaterDepth` directly.
2. After a valid publish, retain the snapshot and attempt caller mutation. Assert ranked and GEOID queries agree in the refresh callback and the earlier snapshot survives later refresh and clearing. Fail or disable Impact, repeat the failure, then restore readiness. Assert one invalidation per transition, cleared live overlay and JSON, and recovery on re-enable, including after a consumer missed the invalidation while disabled.
3. While Water is paused, commit or remove an Evacuation route and place a Shelter. Assert committed allocation and mitigation agree across the current route estimate, impact and summary without waiting for a Water step. Check event order with the summary already subscribed.
4. Run preliminary flooding with multiple substeps. Observe exactly one committed Water notification, one Impact refresh and one summary rebuild. Assert they use the final depth before the Tilemap update. A failed batch publishes none. Preserve the existing Water tests for batch rejection, retry and one-time lifecycle behavior.
5. In Editor validation, change the Inspector cutoff after a cached calculation, then compare before and after recalculation. Assert the comparison reports the applied cutoff and is unavailable for missing samples or cached results. Include a near-equal straddling pair (`0.01000`, `0.01009`, depth `0.01005`) as an open validator regression candidate. Current source still uses a tolerant equality guard, so confirm which behavior the validator should expose before requiring it to pass.

Immediate refresh on resume, zero cutoff semantics, validator behavior with a cold Zone index, damage cap basis, and the accounting of the same Shelter seats across mitigation factors are pending decisions. For an arithmetic reference, the deep review's dry and wet four-cell fixture provides independently checked expected values. [Impact plan](Reviews/PR24/Dev_Wave5FixPlan.md) · [F1/F2 deep verification](Reviews/PR24/F1-F2-deep-verification.md#calculation-checks) · [Deferred timing decision](Reviews/PR24/Dev_DeferredReviewWork.md)

## 9. Keep HUD values and subscriptions correct through late binding

**Problem and outcome.** A partial Resource Bar could bind as the real one, labels that mounted late could stay stale, remounts could leave old subscriptions, a click could toggle Shelter twice, and hover display state could lose the raw GEOID. The active complete document shows current committed values and responds once to a completed gesture.

**Test entry point and fixture.** Small PlayMode fixture with current and replacement UIDocuments and public gameplay publishers. For deterministic storm math, use the Water controller and its public intensity property and event. Keep UI assertions on visible labels, style and actual tool state.

1. Offer one partial, one complete and then two complete Resource Bar candidates. Assert priority for an explicitly assigned complete document when configured, successful unambiguous discovery otherwise, and refusal to autobind an ambiguous set. Mount Alerts labels one at a time after the risk event and check immediate values independent of sibling availability, with no new risk calculation.
2. Enable, disable, replace a publisher or document, and re-enable. Emit one Water, Shelter, Communication or Evacuation update at a time. Assert only the current enabled view responds, old publishers cannot update it, and re-enable reads current state without duplicate callbacks.
3. Deliver pointer-down and completed click on separate frames. One click toggles Shelter once. A canceled gesture leaves it unchanged. Refused activation and external mode exit leave selection styling equal to actual mode.
4. Hover a raw GEOID, change an unrelated HUD value, then clear hover and refresh repeatedly. Assert display formatting remains stable and the empty label stays empty or shows its configured placeholder. Drive typed tower statuses and assert served-zone and Unreached, Pending and Warned totals.
5. Use a sparse authored map for storm intensity. Test flooded fraction versus peak depth, strict threshold equality, starting and full-scale values, increase-only mode and reset. Authored non-simulating cells contribute to the denominator as dry, while holes and padding do not. Assert committed values after covered updates and the HUD reads the modern source even with legacy Water absent.

Turn deduplication, authoritative scenario population, and authoritative phase/turn values in the JSON belong to Time, Resources and Phase work. [HUD and Alerts fixes](Reviews/PR24/Dev_Wave4FixPlan.md#u3-first-round-changes) · [HUD and Alerts evidence](Reviews/PR24/Dev_Round1Status.md#hud) · [Deferred Time and Resources](Reviews/PR24/Dev_DeferredReviewWork.md#d-w4-02--u3-turn-accounting-in-time)

## 10. Keep Preparation and Extra Info navigation consistent through callbacks

**Problem and outcome.** A synchronous listener could close Preparation or disable the manager mid-open, leaving orphan Extra Info or focus on a hidden control. Actions button 7 could bypass the manager and style itself from stale events. The mounted top popup owns focus, and the button reflects current visibility.

**Test entry point and fixture.** Use the mounted `UIManager` public open, close, toggle and visibility APIs with authored Preparation/Extra Info trees. Use a PlayMode input case for real focus and button gestures. Keep world input assertions in outline 1.

1. Open Extra Info with and without an already-open parent. Assert the parent remains open under the visible child and close via both authored close controls restores it. Closing the parent clears the child. Repeating an open leaves one retained instance. An invalid typed information context is refused.
2. Within the visibility callback, close the parent or child, disable or remount the manager, or navigate to another popup. Assert final return and open/visible state agree with the retained stack and focus belongs to the visible mounted popup. An Info click must not run the enclosing card action as well.
3. Exercise Actions button 7 with the manager ready, missing and unready, with a legacy controller in the fixture. Assert one manager action when ready and a refusal with no legacy action otherwise. While Extra Info is open, a denied toggle leaves the stack intact. Verify initial, late-bound and remounted active styling reflects current visibility after reentrant callbacks.

Earlier checks used direct calls or isolated navigation scripts. Add an authored UI fixture for real click, focus and subtree behavior. Long-term phase ownership and the proposed disabled-Actions resubscription guard have separate dispositions. [Wave 1 fix plan](Reviews/PR24/Dev_Wave1FixPlan.md) · [Wave 4 Actions fixes](Reviews/PR24/Dev_Wave4FixPlan.md#u2-first-round-changes) · [Navigation verification](Reviews/PR24/Dev_Round1Status.md#ui)

## 11. Open the briefing once and stop weather effects cleanly

**Problem and outcome.** Briefing handlers could advance without showing risk or reopen after early dismissal. Weather could select unrelated rain, use uncaptured defaults, schedule lightning after failed entry, or leave owned effects running after disable.

**Test entry point and fixture.** PlayMode through both authored briefing buttons, the briefing owner and the merged Weather sequence's public transition calls. Use a named `Rainfall` with non-zero authored settings, an unrelated emitter and lightning that the sequence can explicitly own. Use short test durations and inspect state, emission and ownership via observable effects.

1. Dismiss before the scheduled show, then wait past it. Assert no reopen, the small Advisor returns and weather stays clear. Repeat after normal display. With missing risk readiness, click Inspect and assert no intro completion or weather start. Restore readiness and verify exactly one accepted transition and weather notification. Check that the visible exit fade completes before showing the HUD.
2. Exercise explicit, missing, ambiguous and late-discovered Rainfall references. Assert light and heavy use authored settings, clear restores them, and unrelated effects remain untouched. Failed heavy entry leaves no pending lightning activation.
3. Transition rapidly between light, heavy and clear. Disable during the blend, during the lightning delay and after the owned loop or a strike has started. Assert no delayed activation survives, rain stops, owned lightning stops, and re-enable accepts a fresh request. Separately establish the lifetime of any independent lightning instance.

Merged Weather and Lightning scripts are present. Production `PlayableTilemap` still serializes Lightning `Play On Start` as enabled, while the Dev fixture disables it. Use the intended configuration in the fixture and track the production mismatch through outline 13. [Briefing and weather handoff](Reviews/PR24/Dev_TestingHandoff.md#changes-and-evidence) · [Wave 6 findings](Reviews/PR24/wave6-checkpoint.md#spec)

## 12. Tie Score and the Advisor notice to one successful modern Water run

**Problem and outcome.** Score and Advisor previously listened to the legacy simulator. Failed, missing or repeated starts could mislead subscribers, and Score exits could leave time or navigation stranded. An opted-in Score View arms once per successful modern Water run and can always exit. The Dev Advisor shows exactly one visible flood-start notice per run, including when its document binds late.

**Test entry point and fixture.** PlayMode through real modern Water initialization, start and reset, then authored Score and Dev Advisor UI. The existing Water lifecycle suite covers run identity, rejection, repeat start, reset and pause/resume at the publisher. Exercise the subscriber outcomes with the Score timer explicitly enabled in the fixture and the legacy simulator absent or inactive.

1. Start via automatic and explicit entry. Cover failed initialization or start, reset alone, repeat begin and pause/resume. Failed starts produce no timer or notice. Late enable or late Advisor document mount catches up to the running Water run exactly once. Same-run disable/re-enable adds no notice. Reset and start while disabled lead to one notice for the new run on re-enable.
2. Assert countdown elapsed time using short configured durations and bounded waits, including paused game time, disabling/re-enabling with time remaining, a reset during the old countdown and Water publisher replacement when supported. An expired old deadline never opens Score. Validate the authored 20-second value separately; implementation tests can cover the shorter code default or explicit settings without waiting 20 seconds per case.
3. Open Score with a popup in the navigation stack. Exercise X and Continue, repeated input, subtree replacement and disable during fade-in and fade-out. Assert Score closes, HUD and navigation return appropriately, focus belongs to the visible mounted UI, and the exact previous time scale is restored including zero. After re-entry, each authored control still works once.

The saved Score timer is intentionally off and the Dev Advisor is a draft. This outline tests opt-in behavior and preserves that rollout state. Long-term phase-driven scoring and the small Advisor's separate close-during-typing defect stay with their owners. [Score and Advisor master cases](Reviews/PR24/Dev_Round1Master.md#score-water-start-and-advisor-tasks-3740) · [Focused follow-up ledger](Reviews/PR24/Dev_DeferredReviewWork.md#d-pr24-verify-followup--deferred-focused-test-candidates)

## 13. Validate authored assets and scene wiring at import

**Problem and outcome.** Missing script identities and template references can survive a text review. Actual Water renderer band gaps could reject Production initialization. UI behavior can pass in a hand-built fixture while the serialized scene is misconfigured. Read-only Editor checks should report the specific broken object, binding or asset and keep a small Dev scene smoke test honest.

**Test entry point and fixture.** Editor tests at serialized scene, UIDocument and `RendererDef` loading, plus a minimal PlayMode smoke in the Dev fixture. Read production assets without saving them. Check supported active scene objects and document bindings. Record distinct diagnostics for owner-approved dormant or prototype references.

1. Clean-import the merged candidate in a disposable checkout. Verify compile, open the renamed Flood Impact validator through its existing menu, and inventory missing script components and required visual trees. Identify owners of stale references without guessing new GUIDs. Keep the disabled Minimap inactive and record its missing template as dormant. Restoring Minimap and testing coordinate mapping is future work.
2. Verify imported UI templates expose the required named controls, styles and assets for Navigation, Communication, Score and the Dev toast. Check one Communication collapse owner and a usable restore button, plus the expected Dev toast UIDocument on `NpcSystem`. Verify production Lightning `Play On Start` against its owner disposition and keep production Score/Advisor/toast rollout issues visible separately. A stale URL with a resolving GUID is an import test only when it affects the mounted asset.
3. Load the authored Water renderer definition, validate it for Production, then assert the resolved variants at `0`, `1`, just above `1`, `3`, just above `3` and the top band limit. Verify any supported depth beyond the range follows the defined fallback. In a small Tilemap integration fixture assert the final tile and tint around boundaries. Generic `RendererDef` gap resolution and renderer mutation checks already exist in the Water suite.
4. Add one compact Dev scene verification linking committed Shelter, Barrier, tower and Evacuation actions to Water step/reset, HUD and the summary. Use fixture-sized assertions and exact event counts instead of replaying every focused case. Verify the committed Barrier survives the reset and Impact and HUD reflect the same boundary state. Keep native input claims limited to cases that went through the relevant backend.

Fresh import and the URP diagnostic are editor/integration concerns. Scope this as separate from the gameplay suites, with the known diagnostic tracked in issue #38. [Scene and asset checkpoint](Reviews/PR24/wave7-checkpoint.md#serialized-asset-observations) · [Closeout evidence](Reviews/PR24-merge-summary.md) · [Water renderer tests](../WaterSystemRefactor/AutomatedTesting/PlayMode/WaterRenderingPlayModeTests.cs) · [URP issue #38](https://github.com/hnmarkin/flood-game/issues/38)

## Deferred contracts and findings outside these outlines

| Finding cluster | What belongs in a later spec |
| --- | --- |
| Remaining legacy Water consumers and inactive legacy grid | Once a modern source contract exists for damage, route passability, Shelter safety and legacy trigger retirement, test each consumer with small modern maps and known depths. Run a live legacy comparison only with both sources actually initialized and a defined parity goal. |
| Turn, phase, population and pause ownership | When Time, Resources and the Game Phase FSM publish authoritative state, test rapid distinct commits, duplicate/refused actions, caps, zero versus unavailable population, and HUD/summary catch-up across remount and phase changes. |
| Remaining setup and visual decisions | Set acceptance before automating Settings and persistence, Minimap restoration, tower scale, small Advisor typing cleanup, Zone visibility/color ownership, adjusted-risk reporting, cursor/camera ownership, and deterministic display IDs. Keep the explicit behavioral repros, such as closing the small Advisor mid-typing, with those owners. |
| Historical load comparison and repository cleanup | Keep matched workload benchmarks and the 111 owner-coordinated filename moves separate from gameplay tests. Filename, formatting, documentation and unsupported architectural smell findings do not supply player-facing assertions on their own. |

Source trail for handoff includes the eight wave checkpoints, the five wave fix plans, the review and handoff prompts, both Z2 model reviews, the master/status/testing records and the two summaries. The review plan supplies the original matrix, the deferred ledger records owner decisions, and the test handoff preserves observations and limits. Packet-level `*-spec.md` and `*-standards.md` references removed from the working tree can be read at `f5587bc~1` in Git history. [Review plan and stress matrix](Reviews/PR24/review-plan.md#advisory-test-notebook-for-the-six-priorities) · [Review dispositions](Reviews/PR24/Dev_Round1Master.md#other-review-dispositions) · [Deferred ledger](Reviews/PR24/Dev_DeferredReviewWork.md) · [PR #39](https://github.com/hnmarkin/flood-game/pull/39)
