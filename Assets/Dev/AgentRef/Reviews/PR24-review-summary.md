# PR #24 Review Change Summary

This summary reconstructs the remediation work recorded in the PR #24 archive through 2026-12-17. It covers implemented changes and required follow-ups; a Dev or fixture implementation does not by itself mean production integration or full acceptance is complete. The main references are the [round-one master](PR24/Dev_Round1Master.md), [latest status](PR24/Dev_Round1Status.md), and [testing handoff](PR24/Dev_TestingHandoff.md).

## Review scope and evidence

The GitHub review compares base `d2956f773a717cbafa03419472bd094e6c617ea3` with PR head `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. The PR describes six new systems: Zone baseline risk, Shelter candidates and management, Evacuation, Communication towers, and Flood Impact. The wider review covers their dependencies and integration as well. The local integration at committed HEAD `4a8f7fc35448605d91c14c7a78308d7095ff9383` and subsequent working-tree changes are separate from that published PR snapshot. GitHub still reports review required; local fixture evidence is not a GitHub approval or production integration.

The packet reports distinguish spec behavior from project standards and architecture; see the [review plan](PR24/review-plan.md), packet `*-spec.md` and `*-standards.md` files, and the [deferred ledger](PR24/Dev_DeferredReviewWork.md). Review conclusions are tied to their recorded revisions and should be rechecked against the eventual integration candidate. The user approved seven production changes for the candidate; production files have not been changed by this summary, and those changes still require their owner handoff and verification.

GitHub inline comments cover the missing NPC outro subscriber, evacuation preview initialization and Water coordinate offset, minimap bounds, tooltip asset paths, Shelter clearance scoring and stale candidate validation, tower search radius and Shelter reservation, adjusted baseline-risk presentation, competing tools, and legacy input. The comments were made against several commits, not all the final PR head. The packet reports and ledger contain the source checks and dispositions; do not assume every comment was fixed merely because related round-one work exists. In particular, tool arbitration and migration to the shared New Input System remain deferred, and the inactive minimap is not evidence that its mapping was repaired. Verify the remaining individual findings against the final candidate and record their outcomes before closeout.

## Larger Changes

### Zone lookup and readiness

Subsystem: Zone
Type: Structural Change

Motivating Problem: Systems called `GetAllZoneTiles()` to read the current zone data, but that getter could also initialize or rebuild the index as a side effect. This made a read depend on which other system happened to run first and allowed retrieval to mutate shared state unexpectedly.

- Made `GetAllZoneTiles()` a passive read: it returns the current lookup or an unavailable result without initializing, rebuilding, clearing, or emitting events.
- Kept index construction behind explicit readiness/rebuild operations and added explicit readiness handling to consumers that previously relied on the getter's side effect.
- Updated baseline-risk result publication so consumers can use committed assessment data without triggering a nested calculation.

### Population overflow protection

Subsystem: Zone risk
Type: Bug Fix

Motivating Problem: Baseline risk adds population values across many tiles using an `int`. When the total exceeded `Int32.MaxValue`, it wrapped to a negative or smaller number, so the risk calculation could use an incorrect population total.

- Saturated `SumPerTile` population accumulation at `Int32.MaxValue` instead of allowing integer overflow to wrap the result.
- Reported overflow once per affected zone while preserving the existing `MaxPerZone` and `FirstNonZero` behavior.

### Water data and lifecycle

Subsystem: Water
Type: Structural Change

Motivating Problem: Flood Impact and other consumers needed to distinguish a valid dry cell from Water that was not ready or had no matching map cell; treating all three as depth zero could publish incorrect results. Systems also needed to detect a successful modern Water start, including when they subscribed late, and preliminary flooding needed to notify consumers only after its full batch was committed.

- Added a readiness-aware depth query for absolute map cells; a valid dry cell returns depth zero, while uninitialized or missing cells report failure.
- Added a successful-start event and passive started state for late subscribers, scoped to a simulation run; successful reset advances the run identity, while failed starts, reset alone, repeat begin, and pause/resume do not count as a new start.
- Moved storm severity to modern Water: scale the configured starting percent using the greater of flooded-cell fraction or maximum-depth/full-storm-depth, with clamping; preserve strict threshold and increase-only settings and count authored map cells while excluding missing/padded cells.
- Refresh severity from committed initialization, reset, flood steps, and relevant depth changes; the HUD reads the committed value. Preliminary flooding emits one step notification after the batch commits and before the renderer updates the Tilemap.

### Barrier placement and persistence

Subsystem: Barrier
Type: Bug Fix

Motivating Problem: Placing a Barrier across a zone can require several Water edge writes. If a later edge was invalid or unavailable, earlier writes could remain even though the Barrier placement failed; a later Water reset could also rebuild the grid without restoring committed Barrier height and seepage.

- Validated the complete placement and Water-edge batch before committing either the Water changes or Barrier record, so a later invalid edge cannot leave partial state, preview changes, or success events.
- Replayed committed barrier height and seepage into a staged Water grid before publishing reset, preserving barriers across successful resets and retaining the old grid if replay fails.

### Shelter registration

Subsystem: Shelter
Type: Bug Fix

Motivating Problem: The player placement path checked whether a tile was a valid Shelter candidate, but other callers could use the public registration method directly. Those callers could register an ineligible or disallowed duplicate Shelter and publish mitigation based on invalid state.

- Applied player-placement eligibility rules in the public registration path, including the configured duplicate policy, so external callers cannot bypass candidate validation.
- Published placement only after the Shelter record and mitigation state were committed.

### Communication generation and panel ownership

Subsystem: Communication
Type: Structural Change

Motivating Problem: When tower generation was retried or rebuilt, old GEOID lookups, warning state, hover outlines, or an open tower panel could survive and refer to towers that no longer existed. Callers could also mutate live tower records returned by queries, and document remounts could leave callbacks attached to obsolete controls.

- Cleared tower records, cell lookup, warning state, visuals, hover outlines, and selected-panel state together during regeneration; retained bounded startup retries and treated a ready map with no valid placements as a completed empty result.
- Returned detached tower and served-zone snapshots so callers cannot mutate live Communication state through query results.
- Made `CommunicationPanelController` own collapse/restore and rebind its callbacks after enable, document remount, or subtree replacement; removing the duplicate scene owner and the restore button's inline hidden style remains a production handoff.
- Added typed tower status data for presentation, including served zones and Unreached/Pending/Warned counts, with the presenter responsible for display formatting.

### Evacuation route consistency

Subsystem: Evacuation
Type: Structural Change

Motivating Problem: If Zone, Shelter, or population inputs were unavailable during a route rebuild, the controller could replace a valid route set with empty or partial data. A route-selection callback could synchronously clear or change the selection while confirmation was still running, and hit testing could target a filtered or hidden route that the player could not see. Players could therefore lose valid routes, confirm stale selections, or click a route that was not displayed.

- Published a route snapshot only after a successful rebuild; failed rebuilds preserve the previous snapshot, while a successful empty rebuild clears it.
- Made remaining-population queries passive and based them on committed allocations and available baseline data.
- Revalidated selection and confirmation after synchronous callbacks, preventing stale selections from being confirmed after callback-driven state changes.
- Hit-tested the same visible route cells used for drawing and refreshed population, capacity, evacuee estimates, and Flood Impact after committed mitigation changes.

### Flood Impact publication and invalidation

Subsystem: Flood Impact
Type: Structural Change

Motivating Problem: If even one required Water cell was unavailable, Flood Impact could publish rankings from only the cells it managed to sample, leaving the displayed totals incomplete. Consumers could mutate the returned ranking, and the validator could compare cached results against a newer Inspector threshold, so the ranking, summary, overlay, and validation window could disagree.

- Sampled every required Water cell before publishing; unavailable or misaligned samples no longer produce partial rankings or a successful refresh event.
- Published detached, sorted impact snapshots and recorded the threshold used for each result so the independent editor validator compares against the calculation's actual threshold.
- Cleared impact data on disable or failed recalculation and added invalidation notifications; the summary builder and live overlay rebuild from committed data, and re-enabled consumers catch up to current state.

### Popup navigation and Preparation controls

Subsystem: UI navigation
Type: Bug Fix

Motivating Problem: Opening Extra Info can trigger callbacks that close or replace Preparation before the open operation finishes; the manager could then leave a child popup open without its parent or move focus to a popup that was hidden. The Actions button also had a legacy toggle path that could bypass UIManager and leave its active styling out of sync with actual visibility.

- Rechecked popup membership and visibility after callbacks, honored rejected nested opens, and focused only the visible top popup still owned by the mounted `UIManager`.
- Routed Actions button 7 through `UIManager` for Preparation toggling and reported missing or rejected manager requests.
- Synchronized the Preparation active class from current panel visibility on initial binding and visibility updates, avoiding stale callback payloads.

### HUD data and lifecycle

Subsystem: HUD
Type: Structural Change

Motivating Problem: The HUD could bind to a partial or unintended Resource Bar when multiple UI documents existed, and event subscriptions could remain after the HUD was disabled or a controller was replaced. Shelter input could toggle from more than one pointer event, while storm and hover displays could read legacy or preformatted values instead of current modern-system state.

- Bound the Resource Bar only after finding a complete, unambiguous document subtree and tied Water, Communication, Evacuation, and Shelter subscriptions to the HUD's enabled lifetime.
- Changed the Shelter inventory control to toggle once on a completed click and derive its selected style from actual placement mode.
- Kept the raw hovered GEOID in HUD state, formatting only for display, and passed typed Communication tower summaries to the tooltip presenter.

### Alerts and briefing flow

Subsystem: Alerts and flow
Type: Structural Change

Motivating Problem: Alerts could request a baseline-risk calculation merely by reading the current value, including from a callback during another calculation. Separately, the intro and advisor controllers both changed briefing visibility: Inspect could advance before risk display succeeded, and a delayed callback could reopen a briefing the player had already closed.

- Made baseline risk publish a completed assessment for Alerts to read passively; each alert label binds and refreshes independently as it becomes available.
- Consolidated briefing visibility and transitions under the intro/outro flow controller; Inspect advances and starts weather only after the risk action succeeds, and early Close no longer schedules the briefing to reopen.
- Restored the small advisor and tied scenario weather timing to the accepted Inspect transition.

### Weather transitions (production handoff)

Subsystem: Weather
Type: Bug Fix

Motivating Problem: Weather setup could select an unrelated or ambiguous particle system when the intended `Rainfall` reference was missing, and transition targets could be calculated before authored defaults were known. Failed heavy-rain entry or disabling during a transition could still leave delayed lightning, rain, or an owned lightning loop active.

- The review requires binding only the intended `Rainfall` system, rejecting ambiguous or unrelated matches, and using validated authored defaults for transition targets.
- It also requires scheduling lightning only after successful heavy-rain entry and canceling transitions/stopping owned effects on disable; production weather scripts and scene integration remain open.

### Score and flood-start notices

Subsystem: Score and Advisor
Type: Structural Change

Motivating Problem: The reviewed scene used modern Water while Score and Advisor listened to the legacy simulator, so a successful modern start could fail to start the Score timer or show the flood notice. Late subscriptions, resets, pause/resume, and repeated start callbacks also needed run-aware handling to avoid missing or duplicating those actions and leaving a stale countdown.

- Replaced the Score and Advisor legacy Water-start dependency with the modern successful-start signal and run identity, supporting late enable and one notification per run.
- Added guarded X and Continue Score exits that restore the captured time scale and clean up popup/navigation state; added a Water-driven Score countdown with reset, disable, pause/resume, and stale-timer handling.
- Added a Dev Advisor draft that binds late and deduplicates the flood-start notice by run; the saved Score timer remains disabled pending acceptance and production wiring is still an owner handoff.
- Preserved the reviewed 20-second scene delay and 7-second code default; long-term score scheduling remains with the Phase/Time system.

### Barrier toast fixture

Subsystem: Barrier notifications
Type: Structural Change

Motivating Problem: The active `NpcToastController` looked for a `UIDocument` on its own `NpcSystem` object, but the reviewed scene had none, so toast messages could not bind to UI elements or appear. In the Dev fixture, the toast and its labels were also pickable, allowing the notification to intercept clicks intended for gameplay.

- Added Dev-owned toast UXML/USS with the controller's expected element names, speaker option, hidden state, top/bottom anchors, gameplay styling, and input passthrough.
- Added a Dev PlayableTilemap copy with the toast `UIDocument` on `NpcSystem`, shared gameplay Panel Settings, and sorting order 13.
- Fixed toast and label picking modes in UXML; the production controller's disable path was later updated to hide a visible toast rather than leave it stranded.

## Open or Deferred Review Items

- The user accepted integrated evidence as satisfactory for `VERIFY-01`; that disposition does not mean every original check passed. A clean Library import, live legacy-Water comparison, full Barrier-controller mid-batch rejection, and native pointer/rendered-route evidence were not established. Focused suites and the historical matched-load comparison were separately deferred. See the latest [testing handoff](PR24/Dev_TestingHandoff.md) for evidence and limits.
- The safe `PREFIX-01` pass is closed. The final audit verified 127 moved pairs and unique original metadata GUIDs. The earlier incremental Unity refresh covered 125 of them. A standalone compile used Unity 6000.0.63f1 and its compiler and cached project configuration to compile runtime, editor, and Water test assemblies. The clean import and Play Mode checks remain open. The 111 deferred moves and their coordination requirements are listed in the [move map](../Records/Dev_PREFIX01_Map.md).
- Production handoffs remain for Communication scene/UXML restore wiring, Advisor and weather integration, Lightning `Play On Start` scene configuration, Score/Advisor production wiring, and toast document wiring. The Dev toast fixture and Dev drafts are not production integration.
- Tool-mode arbitration remains open: a pending Barrier activation and Shelter placement could leave both modes active. Remaining legacy input-system consumers and migration of other live legacy-Water consumers are also deferred.
- Other deferred decisions include restoration of the disabled minimap UI, tower active/inactive sprite scale intent, and remaining ownership or visibility semantics recorded in [Dev_DeferredReviewWork.md](PR24/Dev_DeferredReviewWork.md).

## Minor Changes

- Updated the Zone setup guide and Barrier setup guidance to match current components and explicit readiness behavior.
- Renamed the Zone line-material helper to describe the material operation accurately.
- Closed gaps in the Water flooded-depth visual bands while preserving the three authored visual stages.
- Restored the reviewed editor-session settings; removed merge/crash artifacts and eight incoming empty-folder metadata files while preserving populated third-party folders.
- Confirmed the minimap remains inactive and checked the scene for retired minimap bindings.
- Added Stage 1 UI manager wiring notes and a Dev toast setup record for future integration.

## Merge candidate and owner checks

The user approved all seven production inputs. The published PR keeps its existing production changes. The local candidate also carries these inputs from the integration branch and its working tree.

| Production input | Local source and acceptance |
| --- | --- |
| PlayableTilemap | Committed scene adds and binds the weather component. Confirm briefing-driven weather, rainfall and lightning bindings, and that lightning starts only when requested. |
| AdvisorMainController and its metadata | Committed deletion. The source scan found no remaining references to the deleted GUID. Check for missing scripts after Unity import. Keep the separate flood-start Advisor wiring handoff open pending acceptance. |
| LightningController and WeatherSequenceController | Committed updates. Verify light and heavy rain, disabling or restarting weather, and cleanup of owned lightning instances. The current scene serializes Play On Start as enabled. The production owner still needs to disable it if lightning is to start only through the weather sequence. |
| CommunicationPanel UXML | Committed update. Exercise the panel and its icon and stylesheet references after import. |
| WaterTileType_RendererDef | The local overlay changes the render bands to 0 to 1, 1 to 3, and 3 to 1000. Verify representative depths and both boundaries. |
| NpcToastController | The local overlay calls HideNow on disable. Verify an active toast hides, retains pointer passthrough as appropriate, and can display again after re-enable. |

The two root diagnostics and eight incoming empty-folder metadata files are already removed in local history. The three tracked editor-session files still differ from the reviewed base in that history. Restore those three files to the base in the publishable candidate. Keep the published versions of unrelated workspace configuration and omit the generated workspace solution. An isolated Git index verified that the candidate carries the eight paths for the seven approved production inputs, removes the ten incoming artifacts, and restores the three tracked editor-session paths to the reviewed base. It preserves the published workspace configuration and excludes the generated solution. See [HYGIENE-01 and HYGIENE-02](PR24/Dev_Round1Master.md#42-hygiene-01--drop-the-three-tracked-editor-session-changes).

The final source scan found no exact old asset paths in active Assets, Packages, or ProjectSettings. The owner should run the clean Unity 6000.0.63f1 import in a disposable checkout of the exact candidate, record compile and reference results, open the renamed Flood Impact validator from its existing menu, and run the focused fixture and production checks above. The modern Score countdown defaults off. Cross-tool arbitration and historical matched-load tests remain deferred, and the production flood-start Advisor hookup still needs acceptance. The known URP diagnostic is tracked in [issue #38](https://github.com/hnmarkin/flood-game/issues/38).

Publish the reviewed candidate to the PR branch and obtain the required GitHub review before merging. The published PR currently reports **REVIEW_REQUIRED**. See [PR #24](https://github.com/hnmarkin/flood-game/pull/24).
