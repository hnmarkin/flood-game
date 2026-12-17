# PR #24 Round One Status

**PREFIX-01 safe Dev pass complete.** The final inventory records 127 moved pairs. All destinations and unique original GUID owners passed a filesystem check. The last two moves were the unused focus icon and the standalone Flood Impact validation window. The remaining 111 filenames require an owner to coordinate protected path references or Unity component identity. See the [move and owner handoff map](../../Records/Dev_PREFIX01_Map.md). AgentRef was excluded from filename cleanup.

**VERIFY-01 accepted.** The user accepted the integrated Dev fixture evidence. The prior incremental Unity refresh resolved the first 125 GUIDs. A clean Library import, production acceptance, and the owner actions identified in the [testing handoff](Dev_TestingHandoff.md) remain distinct from that acceptance. The URP diagnostic is tracked in [issue #38](https://github.com/hnmarkin/flood-game/issues/38).

**Merge candidate.** All seven proposed production changes were approved for inclusion. Five are committed locally and two are working-tree overlays. See the [detailed review](../PR24-review-summary.md) for the approved inputs and repository hygiene. The checkmarks below record task dispositions. Use this opening status and the latest handoff for current verification and publication state.

[x] Complete  |  [ ] Open

Tasks are grouped by recommended parallel workstream. Dependencies follow `Dev_Round1Master.md`; coordinate shared files and owner handoffs. Tasks 1-6 are marked complete as requested.
## How to read dependencies

| Depends on | Meaning |
|---|---|

## Zone and Water foundations

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 1 | ZONE-01 | Make zone tile retrieval passive | None |
| [x] | 2 | ZONE-02 | Update the Zone setup guide | ZONE-01 |
| [x] | 3 | ZONE-03 | Rename the line material helper | None |
| [ ] | 4 | ZONE-04 | Saturate baseline population sums | None |
| [x] | 5 | WATER-01 | Expose a readiness-aware depth query | None |
| [ ] | 6 | WATER-02 | Close the flooded visual band gaps | None |

## Barrier and Shelter

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 7 | BARRIER-01 | Commit Barrier placement atomically | ZONE-01 |
| [x] | 8 | BARRIER-02 | Replay committed barriers before Water reset publication | BARRIER-01 |
| [x] | 9 | BARRIER-03 | Correct retired-adapter setup | BARRIER-02 |
| [x] | 10 | SHELTER-01 | Enforce candidate eligibility through public registration | ZONE-01 |

Verified in Unity `6000.0.63f1` via MCP on `pr24-round1-group2` at `09bbadf` with the existing Group 1 worktree changes. All six targeted Edit Mode tests and the Water Barrier Play Mode regression passed.

A temporary 2x2 fixture at absolute origin `(10, -4)` exercised the Barrier controller's placement path. Rejection on the second interior edge preserved the existing Water edge, Barrier count and record, preview, outline, and event counts. A successful retry committed both edges and emitted each placement event once. The first reset observer saw both heights and seepage values across two resets. A failed replay preserved the prior grid and emitted no reset. The fixture also confirmed Shelter duplicate rejection and successful registration when duplicates are enabled.

The full integrated scene checks remain in `VERIFY-01`. [Group 2 change record](../../Records/Dev_PR24_Round1_Group2.md)

## Communication

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 11 | COMMS-01 | Clear generation state together and retain retries | ZONE-01, SHELTER-01 |
| [x] | 12 | COMMS-02 | Detach tower query snapshots | COMMS-01 |
| [x] | 13 | COMMS-03 | Centralize collapse and restore in CommunicationPanelController | COMMS-01 |

Verified in Unity `6000.0.63f1` via MCP at shared checkout `9daefff`, with the Group 1 passive Zone getter and parallel worktree changes present. The temporary in-memory fixture used two zones at absolute origin `(10, -4)`. It observed 120 silent startup retry frames and one final diagnostic, recovery when Zone became ready, and completed empty results for both an empty zone index and a map with no valid tower placements. Failed regeneration cleared the lookup, warning state, visuals, hover outlines, and panel. A regeneration callback during activation kept the stale panel closed. Tower query snapshots remained detached across mutation, activation, and regeneration.

A separate in-memory UI fixture used the authored Communication UXML and PanelSettings with the Dev controller as the collapse owner. It exercised minimize, restore, selection, hide, disable and re-enable, document remount, and subtree replacement. It verified exactly one current click callback per control and callback removal from old and disabled controls.

COMMS-03's Dev controller is implemented. The production owner handoff is saved: the Communication Panel row is removed from `CollapsiblePanelController` in [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity) and the inline `display: none` is removed from `com_panel_collapsed_btn` in [CommunicationPanel.uxml](../../../../Game/Features/UI/UI_Documents/UI_Panels_Tooltips/CommunicationPanel.uxml#L129). Integrated scene coverage remains in `VERIFY-01`. [Group 3 change record](../../Records/Dev_PR24_Round1_Group3.md)

## Evacuation

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 14 | EVAC-01 | Publish only successful route rebuilds | ZONE-01, SHELTER-01 |
| [x] | 15 | EVAC-02 | Make the remaining-population query passive | EVAC-01 |
| [x] | 16 | EVAC-03 | Protect selections and confirmation during callbacks | EVAC-01 |
| [x] | 17 | EVAC-04 | Hit-test the routes actually drawn | EVAC-01, EVAC-03 |
| [x] | 18 | EVAC-05 | Publish committed mitigation and updated route estimates | EVAC-01, EVAC-02, EVAC-03 |

Verified in Unity `6000.0.63f1` with a temporary 5×5 map at absolute origin `(10, -4)`. Checked failed rebuild retention, successful empty clearing, passive population reads, selection and confirmation re-entry, and drawn-cell hit testing through filtering, hide and reopen. With Water paused, Flood Impact refreshed after committed allocation and estimate changes from selection, deselection, clearing and Shelter updates. Native pointer and integrated scene checks remain in `VERIFY-01`. [Group 4 change record](../../Records/Dev_PR24_Round1_Group4.md)

## Flood Impact

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 19 | IMPACT-01 | Sample all required water depths before publishing impact | ZONE-01, WATER-01, BARRIER-02 |
| [x] | 20 | IMPACT-02 | Publish a detached, ranked impact snapshot | IMPACT-01 |
| [x] | 21 | IMPACT-03 | Invalidate impact and rebuild downstream output | IMPACT-02, EVAC-05 |
| [x] | 22 | IMPACT-04 | Report the threshold applied to cached impact | IMPACT-02 |
| [x] | 23 | IMPACT-05 | Publish preliminary flooding once after the batch commits | IMPACT-03 |

Verified in Unity `6000.0.63f1` using a temporary in-memory fixture at absolute origin `(10, -4)` with the Group 1 prerequisite changes present. Checked dry, wet and missing depth samples, retained read-only rankings, invalidation and recovery, subscriber re-enable, overlay redraw, and cached threshold comparisons before and after an Inspector edit. A paused Evacuation selection published matching estimates and impact totals once. A two-substep preliminary batch published one Water event, one impact refresh and one summary rebuild before the Tilemap update. All four existing preliminary-flooding Play Mode tests passed. Integrated scene checks remain in `VERIFY-01`. [Group 5 change record](../../Records/Dev_PR24_Round1_Group5.md)

## UI

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 24 | UI-01 | Guard nested popup opens and focus | None |
| [x] | 25 | UI-02 | Route the Preparation button through UIManager | UI-01 |
| [x] | 26 | UI-03 | Keep the Preparation active class synchronized | UI-02 |

Verified in Unity `6000.0.63f1` with an in-memory Edit Mode fixture using the authored UI templates and an active legacy controller. All 20 checks passed, covering button 7, missing and unready configuration, repeated opens, modal refusal, reentrant callbacks, focus, document remount, and late binding. The fixture used separately compiled navigation scripts while parallel changes blocked the shared project compile. The integrated scene run remains under `VERIFY-01`.

[Group 6 change record](../../Records/Dev_PR24_Round1_Group6.md)

## HUD

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 27 | HUD-01 | Move storm intensity to modern Water | WATER-01, IMPACT-05 |
| [x] | 28 | HUD-02 | Tie HUD subscriptions to the enabled lifetime | HUD-01 |
| [x] | 29 | HUD-03 | Bind to the correct complete Resource Bar | HUD-02 |
| [x] | 30 | HUD-04 | Toggle Shelter once per completed inventory click | SHELTER-01 |
| [x] | 31 | HUD-05 | Keep the hovered GEOID raw | None |
| [x] | 32 | HUD-06 | Present typed tower status from Communication | COMMS-01, COMMS-02 |

Group 7 tasks are implemented. Script validation reported zero errors across the seven changed scripts; three warnings concern string concatenation in `Update()`. The Unity refresh timed out before compile and runtime checks, so behavioral acceptance remains in `VERIFY-01`.

## Alerts and flow

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 33 | ALERTS-01 | Publish committed baseline assessment for Alerts | ZONE-01, ZONE-04 |
| [x] | 34 | ALERTS-02 | Refresh Alerts as each label binds | ALERTS-01 |
| [ ] | 35 | FLOW-01 | Give the opening briefing one transition owner | UI-01, ALERTS-01 |
| [ ] | 36 | FLOW-02 | Constrain weather binding and clean up its lifetime | FLOW-01 |

Tasks 33–34 are implemented. Unity runtime verification remains in `VERIFY-01`. Task 35's Dev flow changes are implemented, but the production `AdvisorMainController` owner handoff remains open. Task 36 remains open because its required changes target production weather scripts and the PlayableTilemap scene. No Unity runtime verification was run for Group 8.

## Score, Water start and Advisor

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [ ] | 37 | SCORE-01 | Wire and verify both temporary Score exits | UI-01 |
| [ ] | 38 | WATER-03 | Publish a successful modern Water start signal | BARRIER-02 |
| [ ] | 39 | SCORE-02 | Arm the temporary Score timer from modern Water | SCORE-01, WATER-03 |
| [ ] | 40 | ADVISOR-01 | Announce modern flood start once | WATER-03 |

WATER-03 now publishes `OnWaterSimulationStarted` once after the first successful start in a run and exposes `HasStartedSimulationThisRun` for late subscribers. Only a successful `ResetSimulation()` clears the marker; initialization, failed reset, repeated begin, and resume do not. Unity acceptance remains pending under `VERIFY-01`. SCORE-01 and SCORE-02 require edits to shared-Dev read-only intro/outro scripts; ADVISOR-01 requires protected production Advisor/scene edits. These owner handoffs remain open.

## Barrier toast

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 41 | BARRIER-04 | Provide a Barrier toast document in the Dev fixture | BARRIER-01 |

## Hygiene and minimap

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 42 | HYGIENE-01 | Drop the three tracked editor-session changes | None |
| [x] | 43 | HYGIENE-02 | Drop merge artifacts and empty folder metadata | None |
| [x] | 44 | MINIMAP-01 | Keep the inactive minimap inactive | None |

## Integrated verification and cleanup

| Status | # | ID | Task | Depends on |
|---|---:|---|---|---|
| [x] | 45 | VERIFY-01 | Import and exercise the integrated Dev fixture | ZONE-01, ZONE-02, ZONE-03, ZONE-04, WATER-01, WATER-02, BARRIER-01, BARRIER-02, BARRIER-03, SHELTER-01, COMMS-01, COMMS-02, COMMS-03, EVAC-01, EVAC-02, EVAC-03, EVAC-04, EVAC-05, IMPACT-01, IMPACT-02, IMPACT-03, IMPACT-04, IMPACT-05, UI-01, UI-02, UI-03, HUD-01, HUD-02, HUD-03, HUD-04, HUD-05, HUD-06, ALERTS-01, ALERTS-02, FLOW-01, FLOW-02, SCORE-01, WATER-03, SCORE-02, ADVISOR-01, BARRIER-04 |
| [x] | 46 | PREFIX-01 | Complete the safe Dev prefix pass and hand off owner moves | HYGIENE-01, HYGIENE-02, VERIFY-01 |

VERIFY-01 remains blocked on five required handoffs. Task 35 (FLOW-01) has a Dev implementation with production wiring still open. Task 36 (FLOW-02) needs production weather and scene changes. Tasks 37 (SCORE-01) and 39 (SCORE-02) need shared-Dev intro/outro changes for both manual exits and the modern countdown. Task 40 (ADVISOR-01) needs the production Advisor and scene changes for the flood-start notice. The Water start signal is present, and source inspection found no Score or Advisor subscriber.

Static fixture check at `30fba309ad1e99ff6ba11316b9086880e1dfba8d`, with Unity pinned to `6000.0.63f1`. [Dev_PlayableTilemap.unity](../../../Dev_BarrierNotifications/Dev_PlayableTilemap.unity) adds an enabled UIDocument on `NpcSystem` that references `Dev_BarrierToast.uxml` and the shared `PanelSettings.asset` at sorting order 13. Its `Minimap` and legacy `WaterSimulator` GameObjects are serialized inactive. This was a read-only source and scene check. Fresh import, compile and Play Mode evidence are pending. Once the handoffs are incorporated into the fixture, run the small action and reset trace, failure and re-entry checks, both manual Score exits followed by the modern timer, and the toast and Advisor notice checks before collecting load measurements.

