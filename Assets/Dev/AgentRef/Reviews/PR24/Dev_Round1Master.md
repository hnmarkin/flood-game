# PR #24 round-one master reference

Use this reference to implement the approved round-one fixes in order. The companion JSON holds the same IDs, dependencies, targets and acceptance checks. The pinned comparison is `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. The archived reviews and their inventory remain intact. Gameplay implementation and Unity verification are pending. [Implementation data](Dev_Round1Master.json) Â· [Review plan](review-plan.md) Â· [Pinned inventory](inventory.csv)

## Write boundaries

- Use the existing dedicated Dev feature areas for applicable work. Create the toast and its fixture under `Assets/Dev/Dev_BarrierNotifications/`.
- All of `Assets/Game/` is protected. Production scene and asset wiring, Communicationâ€™s authored layout, the water renderer asset, and Advisor and weather code go to the authorized owners.
- Shared Dev paths are read-only for Codex. Route changes in `Assets/Dev/Scripts/`, `Assets/Dev/Prefabs/`, `Assets/Dev/PrototypeScenes/`, `Assets/Dev/Tilemaps/`, the shared `Assets/Dev/Dev_Scripts/Editor/` validator and shared art folders such as `Assets/Dev/Ash_dev/` to their owners. Keep script identities and sidecars intact if an owner approves relocation.
- Give the repository owner the exact Wave 7 hygiene list below. Workspace paths outside `Assets/Dev/`, including `UserSettings/`, `ProjectSettings/`, `Packages/`, root artifacts and metadata under `Assets/`, are protected from Codex edits.

## Implementation order

Establish Zone and Water query contracts before their consumers. Commit Barrier placement and reset replay before checking Water observers. Resolve Shelter and Communication state, then Evacuation rebuilds and committed mitigation before joining route estimates to Flood Impact and A2 JSON. The UI and flow sections build on those public contracts. Prove both manual Score exits before enabling the modern Water-driven timer. Run the integrated fixture and reserve filename-prefix cleanup for the end.

## Recommended orchestrator groups

### Zone and Water foundations (tasks 1–6)

### 1. ZONE-01 â€” Make zone tile retrieval passive

**Approved, implementation pending.**

`GetAllZoneTiles` returns the existing borrowed lookup when initialized and nonempty, otherwise `null`. Preserve coordinate and session-map conventions.

Gate consuming operations with explicit `EnsureZoneIndexReadyForExternalUse` or the existing rebuild path. Add readiness to Communication generation before lookup. Preserve the baseline-risk, Flood Impact and Shelter readiness paths and audit their callers. Make the editor refresh explicitly show unavailable until ready, preserving its passive sampling role. Report failed gameplay readiness at the operation boundary with the consumer, prerequisite and retry action.

**Dev feature work.** [ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) Â· [CommunicationController.cs](../../../Dev_CommunicationSystem/CommunicationController.cs) Â· [ShelterCandidateResolver.cs](../../../Dev_Shelter/Scripts/ShelterCandidateResolver.cs)

**Shared Dev owner handoff.** [ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs) Â· [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs) Â· [FloodImpactValidationWindow.cs](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs)

**Accept when verified.** Cold and invalidated reads leave the index and Tilemap bounds untouched. Explicit Ensure followed by a read succeeds. Failed Ensure leaves a `null` result. Startup works with delayed loader readiness, Barrier absent and different consumer startup orders.

[Wave1FixPlan](Dev_Wave1FixPlan.md#1-z2-retrieval-without-implicit-rebuilding)

### 2. ZONE-02 â€” Update the Zone setup guide

**Approved, implementation pending.** Depends on `ZONE-01`.

Replace Stage 1 adapter setup with the current ZoneController index and renderer ownership. Document map data, terrain Tilemap, loader, same-scene outline root, optional line prefab/material, hover input/camera, visibility and optional BarrierController integration. Distinguish index readiness from renderer availability and mention `FloodDefenseBoxStamp` only as retired history.

**Dev feature work.** [ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md)

**Accept when verified.** The setup steps match current components, do not require the retired stamp and explain the explicit readiness entry point.

### 3. ZONE-03 â€” Rename the line material helper

**Approved, implementation pending.**

Rename `CreateMaterialInstance` to `EnsureLineMaterial` at its declaration and `ConfigureLineRenderer` call. Preserve assigned-material reuse, the single owned fallback, shader lookup order, null behavior and disposal of the owned fallback.

**Dev feature work.** [ZoneOutlineRenderer.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs)

**Accept when verified.** The call site uses the new name. Runtime reuses the assigned or cached fallback material, and teardown destroys only the owned fallback.

### 4. ZONE-04 â€” Saturate baseline population sums

**Approved, implementation pending.**

Saturate SumPerTile in `BuildZoneComputationState` at `int.MaxValue` (2147483647) before narrowing. Keep the int API and emit at most one overflow diagnostic per affected zone per calculation, outside getters.

**Shared Dev owner handoff.** [ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs)

**Accept when verified.** Zero, ordinary sums, exact limit, limit plus one and two maximum inputs yield bounded totals and finite normalized risk, including with another positive-population zone. MaxPerZone and FirstNonZero outputs are preserved.

### 5. WATER-01 â€” Expose a readiness-aware depth query

**Approved, implementation pending.**

Expose passive `TryGetWaterDepth` for initialized state and an existing valid absolute map cell. A successful depth of `0` represents dry ground. Uninitialized, missing and out-of-range samples return failure.

**Dev feature work.** [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs)

**Accept when verified.** Cold, missing and out-of-range samples are unavailable. Known dry and wet samples return success and their actual depths.

### 6. WATER-02 â€” Close the flooded visual band gaps

**Approved, implementation pending.**

Set the three flooded replacement bands to `[0,1]`, `[1,3]`, `[3,1000]`, preserving the existing stage assets and order. If regenerating, ensure the converter and validation preserve the approved contiguous definition.

**Production owner handoff.** [WaterTileType_RendererDef.asset](../../../../Game/Features/LegacyWaterSystem/WaterTileType_RendererDef.asset)

**Accept when verified.** Production validation accepts the band layout. Depths `0.5` and `2.5` resolve to flooded visuals. Check shared boundaries and the final stage.

### Barrier and Shelter (tasks 7–10)

### 7. BARRIER-01 â€” Commit Barrier placement atomically

**Approved, implementation pending.** Depends on `ZONE-01`.

Validate the complete absolute-cell X/Y batch through the WaterController gateway and stage or roll back edge writes, including any overwritten edge values. Commit Barrier bookkeeping and Water together. Apply placement count, visual and notification effects only after both commits succeed. Use the committed edge heights and seepage.

**Dev feature work.** [BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs) Â· [BarrierPhysicsAdapter.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs) Â· [BarrierPlacementState.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementState.cs) Â· [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs) Â· [WaterPhysicsBarrier.cs](../../../WaterSystemRefactor/Scripts/WaterPhysicsBarrier.cs)

**Accept when verified.** Force a rejection after an earlier edge would have succeeded. Water edges, Barrier records, counts, visuals and placement event counts remain at their pre-request values. A successful retry commits all edges and emits the normal placement notifications once.

[B2 spec](B2-spec.md) Â· [wave2 checkpoint](wave2-checkpoint.md)

### 8. BARRIER-02 â€” Replay committed barriers before Water reset publication

**Approved, implementation pending.** Depends on `BARRIER-01`.

Reapply committed absolute edges to the replacement Water barrier grid before `OnWaterSimulationReset` consumers can read it. Replay committed height and seepage without going through placement accounting, visuals or notifications. Make replay independent of subscription order. A failed replay must not expose a successful reset with a partial barrier grid.

**Dev feature work.** [BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs) Â· [BarrierPhysicsAdapter.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPhysicsAdapter.cs) Â· [BarrierPlacementState.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierPlacementState.cs) Â· [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs)

**Accept when verified.** An early reset observer sees the committed Barrier edges in the new Water state. Repeated reset preserves placement counts, existing presentation and placement notification counts.

### 9. BARRIER-03 â€” Correct retired-adapter setup

**Approved, implementation pending.** Depends on `BARRIER-02`.

Replace `FloodDefenseBoxStamp` and legacy provider setup instructions with current BarrierController, ZoneController and modern WaterController wiring. Document absolute-edge registration, atomic placement and reset replay.

**Dev feature work.** [BarrierSystem.md](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierSystem.md)

**Accept when verified.** The guide describes the current component setup and verified placement/reset contract without instructing readers to add the retired component.

### 10. SHELTER-01 â€” Enforce candidate eligibility through public registration

**Approved, implementation pending.** Depends on `ZONE-01`.

Change the public bool `RegisterShelter` operation to `TryRegisterShelter` after rechecking source and serialized callers. Share the existing valid-candidate eligibility and placement constraints with the player path. Refuse invalid or unavailable candidates before mutation. Document that a group can return zero eligible tiles, including an invalid result record.

Preserve the successful state and mitigation commit before `OnShelterPlaced`, then `OnSheltersChanged`.

**Dev feature work.** [ShelterController.cs](../../../Dev_Shelter/Scripts/ShelterController.cs) Â· [ShelterCandidateResolver.cs](../../../Dev_Shelter/Scripts/ShelterCandidateResolver.cs) Â· [Shelter.md](../../../Dev_Shelter/Shelter.md) Â· [ShelterSystemRefactor.md](../../../Dev_Shelter/ShelterSystemRefactor.md)

**Accept when verified.** A valid candidate registers through the public API. Non-candidate, invalid/no-eligible-group and disallowed duplicate placements return false without placement or event effects. Allowed placements and configured duplicate rules still work.

[S2 spec](S2-spec.md) Â· [wave2 checkpoint](wave2-checkpoint.md)

### Communication (tasks 11–13)

### 11. COMMS-01 â€” Clear generation state together and retain retries

**Approved, implementation pending.** Depends on `ZONE-01`, `SHELTER-01`.

On failed tower generation clear towers, lookups, visuals and warning statuses together. Clear dependent stale hover/panel state. Keep explicit regeneration, bounded startup retry, and existing mode/preview generation entry points. Complete an eligible generation yielding zero towers as success, with an empty result and the generated flag set. Preserve the 120-frame startup retry window and final diagnostic attempt.

**Dev feature work.** [CommunicationController.cs](../../../Dev_CommunicationSystem/CommunicationController.cs) Â· [CommunicationState.cs](../../../Dev_CommunicationSystem/CommunicationState.cs) Â· [CommunicationPresentation.cs](../../../Dev_CommunicationSystem/CommunicationPresentation.cs) Â· [CommunicationTowerVisuals.cs](../../../Dev_CommunicationSystem/CommunicationTowerVisuals.cs) Â· [CommunicationPanelController.cs](../../../Dev_CommunicationSystem/CommunicationPanelController.cs)

**Accept when verified.** After a nonempty result, force missing dependencies and observe no stale towers, visuals or warning statuses. Restore readiness and verify retry succeeds. A completed zero-tower result has an empty state and does not keep retrying.

[C2 spec](C2-spec.md)

### 12. COMMS-02 â€” Detach tower query snapshots

**Approved, implementation pending.** Depends on `COMMS-01`.

Return detached collections and detached tower records, including mutable served-GEOID data, from public queries such as `GetAllTowers` and `GetActiveTowers`. Preserve order, lookup behavior and current values at capture.

**Dev feature work.** [CommunicationController.cs](../../../Dev_CommunicationSystem/CommunicationController.cs) Â· [CommunicationState.cs](../../../Dev_CommunicationSystem/CommunicationState.cs)

**Accept when verified.** Mutating a returned collection or mutable snapshot fields cannot alter live towers, lookup results or warning state. A retained snapshot does not change on activation or regeneration.

### 13. COMMS-03 â€” Centralize collapse and restore in CommunicationPanelController

**Approved, implementation pending.** Depends on `COMMS-01`.

Remove the Communication entry from the shared scene collapse bindings and let `CommunicationPanelController` own minimize, restore, tower show and hide. Keep full panel, `com_panel_collapsed` and `com_panel_collapsed_btn` synchronized. Remove redundant inline `display: none` from the authored restore button and rebind once on remount or re-enable.

**Dev feature work.** [CommunicationPanelController.cs](../../../Dev_CommunicationSystem/CommunicationPanelController.cs)

**Shared Dev owner handoff.** [CollapsiblePanelController.cs](../../../Scripts/PanelController/CollapsiblePanelController.cs)

**Production owner handoff.** [CommunicationPanel.uxml](../../../../Game/Features/UI/UI_Documents/UI_Panels_Tooltips/CommunicationPanel.uxml) Â· [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Accept when verified.** A minimize click triggers one transition and exposes a visible, clickable restore button. Restore, tower selection, hide, disable/re-enable and document remount retain coherent display with one callback.

[P3 standards](P3-standards.md) Â· [Wave4FixPlan](Dev_Wave4FixPlan.md#give-communicationpanelcontroller-sole-ownership-of-collapse-and-restore)

### Evacuation (tasks 14–18)

### 14. EVAC-01 â€” Publish only successful route rebuilds

**Approved, implementation pending.** Depends on `ZONE-01`, `SHELTER-01`.

Stage route rebuilds and distinguish failure from completed empty results. A failure retains the last successful committed routes, selection, confirmation and mitigation together, including their lookup and applicable presentation. A completed empty result replaces the prior snapshot and reconciles dependent state. Publish build success only after a completed commit.

**Dev feature work.** [EvacuationController.cs](../../../Dev_EvacuationSystem/EvacuationController.cs) Â· [EvacuationState.cs](../../../Dev_EvacuationSystem/EvacuationState.cs) Â· [EvacuationRouteGenerator.cs](../../../Dev_EvacuationSystem/EvacuationRouteGenerator.cs) Â· [EvacuationMitigationCalculator.cs](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs)

**Accept when verified.** After confirmed selection and positive mitigation, a forced rebuild failure preserves all committed values and emits no success event. A successful empty rebuild clears routes, selection, confirmation and mitigation coherently.

[E2 spec](E2-spec.md) Â· [wave3 checkpoint](wave3-checkpoint.md)

### 15. EVAC-02 â€” Make the remaining-population query passive

**Approved, implementation pending.** Depends on `EVAC-01`.

Have `GetRemainingPopulationAfterEvacuation` read committed mitigation and already-available authored population. Resolve baseline readiness explicitly at calculation/rebuild entry. Preserve populated results and use the existing unavailable/zero convention when no population data is ready.

**Dev feature work.** [EvacuationController.cs](../../../Dev_EvacuationSystem/EvacuationController.cs) Â· [EvacuationMitigationCalculator.cs](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs) Â· [EvacuationRouteGenerator.cs](../../../Dev_EvacuationSystem/EvacuationRouteGenerator.cs)

**Shared Dev owner handoff.** [ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs)

**Accept when verified.** Cold and missing-GEOID reads neither initialize baseline state nor publish baseline or gameplay events. Warm selected and unselected results match committed allocation and population.

### 16. EVAC-03 â€” Protect selections and confirmation during callbacks

**Approved, implementation pending.** Depends on `EVAC-01`.

Keep the configured selection limit and locking rules valid across synchronous `OnEvacuationRouteDeselected` and `OnEvacuationRouteSelected` callbacks. Revalidate current selection and target availability after callbacks where outer work would otherwise apply stale assumptions. Publish `OnEvacuationRouteConfirmed` only while that route remains the current confirmed route.

**Dev feature work.** [EvacuationController.cs](../../../Dev_EvacuationSystem/EvacuationController.cs) Â· [EvacuationState.cs](../../../Dev_EvacuationSystem/EvacuationState.cs)

**Accept when verified.** With max one and lock disabled, select B while A is selected and reselect A in the deselection callback. All observable states obey the limit. A Selected callback that clears or replaces the confirmation suppresses the stale Confirmed publication. Ordinary replacement and lock behavior still work.

### 17. EVAC-04 â€” Hit-test the routes actually drawn

**Approved, implementation pending.** Depends on `EVAC-01`, `EVAC-03`.

Use the same routes and cells that the visualizer actually draws for hover and click hit testing. Keep visible route selection, cached redraw and cleared/hidden hit state synchronized under show-only selection, multiple selections and hide/reopen.

**Dev feature work.** [EvacuationController.cs](../../../Dev_EvacuationSystem/EvacuationController.cs) Â· [EvacuationPresentation.cs](../../../Dev_EvacuationSystem/EvacuationPresentation.cs) Â· [EvacuationRouteVisualizer.cs](../../../Dev_EvacuationSystem/EvacuationRouteVisualizer.cs) Â· [EvacuationInputController.cs](../../../Dev_EvacuationSystem/EvacuationInputController.cs)

**Accept when verified.** In a multi-selection configuration with one route displayed, only displayed cells produce hover/tooltip and click selection. Hidden, filtered or stale paths are not hittable after redraw or hide.

### 18. EVAC-05 â€” Publish committed mitigation and updated route estimates

**Approved, implementation pending.** Depends on `EVAC-01`, `EVAC-02`, `EVAC-03`.

On selection, deselection, clearing and shelter-driven recalculation, commit mitigation, then refresh route estimates from committed remaining population and remaining shelter capacity. Preserve the committed allocations. Publish `OnEvacuationMitigationChanged` as the dedicated C# event after both are coherent. Give Flood Impact the dedicated event as its refresh trigger. Keep hover-only `OnEvacuationRoutesChanged` separate from this contract.

**Dev feature work.** [EvacuationController.cs](../../../Dev_EvacuationSystem/EvacuationController.cs) Â· [EvacuationMitigationCalculator.cs](../../../Dev_EvacuationSystem/EvacuationMitigationCalculator.cs) Â· [EvacuationState.cs](../../../Dev_EvacuationSystem/EvacuationState.cs)

**Accept when verified.** Observe estimates, allocations and capacity together in the dedicated callback for each committed change, including while water is paused. Hover and failed rebuild do not emit it. A successful empty rebuild publishes the clearing if mitigation changed.

[wave5 checkpoint](wave5-checkpoint.md#developer-review-decisions)

### Flood Impact (tasks 19–23)

### 19. IMPACT-01 â€” Sample all required water depths before publishing impact

**Approved, implementation pending.** Depends on `ZONE-01`, `WATER-01`, `BARRIER-02`.

Convert normalized zone tiles through ZoneController to absolute Water cells. Require successful `TryGetWaterDepth` for every required sample and stage the calculation. Retry on a relevant reset or committed step, and diagnose the GEOID and mapped cell when sampling fails in initialized water. Use the same passive depth query in F2's independent sampler and report unavailable comparisons for missing samples.

**Shared Dev owner handoff.** [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs) Â· [FloodImpactValidationWindow.cs](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs)

**Accept when verified.** Uninitialized, dry, wet and misaligned cell cases distinguish unavailable from successful zero. Missing data produces neither a partial ranking nor `FloodImpactRefreshed`.

### 20. IMPACT-02 â€” Publish a detached, ranked impact snapshot

**Approved, implementation pending.** Depends on `IMPACT-01`.

Publish a detached read-only copy of the sorted results, matching GEOID lookup and `HasCalculatedLiveImpact` together before `FloodImpactRefreshed`. Publish an empty snapshot on clear. Keep `GetTopFloodImpactZones(int count)` caller-owned.

**Shared Dev owner handoff.** [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs)

**Accept when verified.** Consumers cannot mutate the ranking. A saved snapshot keeps its values and order through refresh and clear. Ranking and lookup agree within the refresh callback.

### 21. IMPACT-03 â€” Invalidate impact and rebuild downstream output

**Approved, implementation pending.** Depends on `IMPACT-02`, `EVAC-05`.

On disable detach publishers, clear ranking and lookup and set `HasCalculatedLiveImpact` false. Reuse this clear on failed recalculation. Publish `FloodImpactInvalidated` once on transition from available to unavailable, after clearing. During Play Mode guard disabled entry and recheck before commit. On enable subscribe and attempt one ready calculation, with retry on reset/step.

Rebuild A2 JSON on refresh and invalidation, showing unavailable impact and cleared totals when invalidated. Rebuild an already-published summary on re-enable to catch missed changes. Redraw the overlay through its existing path, honoring visibility and refresh settings. Consumers read committed data without recursively recalculating F1.

Subscribe F1 to Evacuation's dedicated committed-mitigation event. Coordinate A2 publication with the resulting impact refresh or invalidation so a mitigation change publishes matching route estimates and live-impact totals, including while water is paused. Audit existing route callbacks for early or duplicate mixed-state publication.

**Shared Dev owner handoff.** [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs) Â· [GameStateSummaryBuilder.cs](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs) Â· [FloodImpactOverlayManager.cs](../../../Scripts/Flood/FloodImpactOverlayManager.cs)

**Accept when verified.** Disable F1, reset Water while disabled and re-enable before a step. Impact stays empty while disabled and refreshes if ready on enable. A failed sample after success clears A2 and the overlay once, repeated failures are silent, and recovery publishes new data. Repeat with A2 also disabled. An Evacuation change while paused refreshes F1 and publishes coherent estimates/totals to A2. Hover does not request a recalculation.

[wave5 checkpoint](wave5-checkpoint.md#developer-review-decisions)

### 22. IMPACT-04 â€” Report the threshold applied to cached impact

**Approved, implementation pending.** Depends on `IMPACT-02`.

Capture the effective `floodedDepthThreshold` at calculation, use it for classification and publish it in `ZoneFloodImpactResult` through the cached result query. In F2 `CaptureSnapshot`, replace `TryGetControllerFloodThreshold` and its private `SerializedObject` lookup with the cached applied value. Keep independent sampling and its own threshold.

**Shared Dev owner handoff.** [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs) Â· [FloodImpactValidationWindow.cs](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs)

**Accept when verified.** F2 distinguishes matching, differing and unavailable comparisons. An Inspector edit alone leaves the reported applied threshold unchanged until the next F1 refresh.

### 23. IMPACT-05 â€” Publish preliminary flooding once after the batch commits

**Approved, implementation pending.** Depends on `IMPACT-03`.

In `RunPreliminaryFlooding`, finish substeps and install final state. Publish one `OnWaterSimulationStepped` with the final `WaterStepSummary` before `WaterRenderer.Initialize` updates the Tilemap. Preserve ordinary step cadence.

**Dev feature work.** [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs) Â· [WaterRenderer.cs](../../../WaterSystemRefactor/Scripts/WaterRenderer.cs)

**Shared Dev owner handoff.** [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs) Â· [GameStateSummaryBuilder.cs](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs)

**Accept when verified.** A successful multi-substep batch produces one step event, one F1 refresh and one A2 rebuild before the Tilemap update. Refresh reads final depths. Failure produces no batch completion.

### UI (tasks 24–26)

### HUD (tasks 27–32)

### 24. UI-01 â€” Guard nested popup opens and focus

**Approved, implementation pending.**

In `OpenPanel`, after the nested Preparation open for ExtraInfo, recheck initialization and live parent membership and honor a failed open. After `RefreshVisibility`, resolve and focus only if the requested popup still belongs to the mounted manager and is the visible top entry. Return success consistent with live open state.

**Dev feature work.** [UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs)

**Accept when verified.** Normal child open/close and repeated opening work. Closing Preparation, navigating elsewhere, disabling or unmounting during callbacks leaves no orphan ExtraInfo, stale controller dereference or stolen focus.

### 25. UI-02 â€” Route the Preparation button through UIManager

**Approved, implementation pending.** Depends on `UI-01`.

Use `UIManager.TogglePanel(UIPanelId.PreparationCards)` as the sole toggle path for Actions button `action_Button7`. Remove legacy lookup, dispatch, subscription and active-state fallback. Return false for missing or rejected toggle, diagnose missing/unready configuration and preserve intentional refusal with Extra Info open. Check serialized and code callbacks before changing a public signature.

**Shared Dev owner handoff.** [ActionsPanelController.cs](../../../Scripts/PanelController/ActionsPanelController.cs)

**Dev feature work.** [UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs)

**Accept when verified.** Button 7 opens and closes Preparation with a ready manager. Missing/unready configuration reports failure even with a legacy controller in the fixture. With Extra Info open, the stack remains intact.

### 26. UI-03 â€” Keep the Preparation active class synchronized

**Approved, implementation pending.** Depends on `UI-02`.

Initialize button 7's active class in `TryBindButtons`, reusing the visibility refresh path. On Preparation visibility notifications, query current `GetPanelVisibility(UIPanelId.PreparationCards)` instead of trusting event payload ordering.

**Shared Dev owner handoff.** [ActionsPanelController.cs](../../../Scripts/PanelController/ActionsPanelController.cs)

**Dev feature work.** [UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs)

**Accept when verified.** Late binding and remount reflect current visibility. A nested close from an earlier subscriber defeats the stale outer open notification. Opening and closing Extra Info updates the class.

### 27. HUD-01 â€” Move storm intensity to modern Water

**Approved, implementation pending.** Depends on `WATER-01`, `IMPACT-05`.

Move storm settings and calculation to Water. Scale the configured starting percent toward 100 using the greater of flooded-cell fraction and maximum depth/full-storm depth, clamping both inputs. Preserve the strict depth threshold and optional increase-only behavior. Preserve authored settings (legacy defaults are 70%, threshold 0.01, full depth 1.0 and increase-only true). Use existing authored map cells, including initial water bodies, to preserve the legacy formulaâ€™s coverage of all non-null tiles. Exclude missing cells and padding. Verify the denominator against the configured map before reusing any step-summary fields.

Update from committed initialization/reset, ordinary/preliminary steps and relevant direct depth writes. Expose a passive Water query and notification coverage. Seed HUD on enable/bind. Keep presentation and percent formatting in HUD and remove storm polling and legacy storm water reads.

**Dev feature work.** [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs)

**Shared Dev owner handoff.** [ResourceBarRuntimeController.cs](../../../Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs)

**Production owner handoff.** [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Accept when verified.** Modern-only updates, reset, late HUD binding, threshold equality, full scale, direct writes and recession with increase-only on and off show the committed value. Verify the authored-cell denominator and initial-body treatment against the selected map.

### 28. HUD-02 â€” Tie HUD subscriptions to the enabled lifetime

**Approved, implementation pending.** Depends on `HUD-01`.

Attach before the initial forced `onStormChanged`. Recheck `isActiveAndEnabled` after external callbacks and inside all reconcile paths, including `RefreshNow`. Track exact Communication, Evacuation and Water publishers, following the Shelter pattern. Detach the old publisher on replacement and detach all subscriptions and work on disable.

**Shared Dev owner handoff.** [ResourceBarRuntimeController.cs](../../../Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs)

**Accept when verified.** Disabling the HUD from its initial notification leaves no subscriptions or work. Late or replaced publishers, re-enable and destruction produce correct attachment counts and one callback per event.

### 29. HUD-03 â€” Bind to the correct complete Resource Bar

**Approved, implementation pending.** Depends on `HUD-02`.

Prefer the assigned HUD document. For discovery require one active document with one `TopResourceBar` subtree containing `TurnValue`, `pop_label`, `StormValue` (labels) and `StormGauge` (VisualElement), using configured names when present. Diagnose ambiguity or missing elements and bind the validated subtree. Resolve the intended document before checking for an existing controller, and reuse the controller for that document.

**Shared Dev owner handoff.** [ResourceBarRuntimeController.cs](../../../Scripts/Main_UI/UI_Overlay/Dev_ResourceBarRuntime/Scripts/ResourceBarRuntimeController.cs)

**Production owner handoff.** [ResourceBar.uxml](../../../../Game/Features/UI/UI_Documents/UI_HUD/ResourceBar.uxml)

**Accept when verified.** A partial decoy, two complete documents, an inactive controller for another document and delayed visual-tree population each behave according to the discovery contract.

### 30. HUD-04 â€” Toggle Shelter once per completed inventory click

**Approved, implementation pending.** Depends on `SHELTER-01`.

Keep one primary-button `ClickEvent` on `inventory_tool_2`, stop the handled click from propagating and call `ToggleShelterPlacementMode()` once. Remove `PointerDownEvent` activation and frame deduplication. Derive `inventory-tool-selected` from actual Shelter mode.

**Shared Dev owner handoff.** [InventoryToolsController.cs](../../../Scripts/Main_UI/UI_Controller_Scripts/InventoryToolsController.cs)

**Dev feature work.** [ShelterController.cs](../../../Dev_Shelter/Scripts/ShelterController.cs)

**Accept when verified.** A held click across frames toggles once, cancellation toggles zero times, two quick completed clicks toggle twice, and the activation click does not place a Shelter.

### 31. HUD-05 â€” Keep the hovered GEOID raw

**Approved, implementation pending.**

In `GlobalHUDController`, save the raw GEOID or `null`. Normalize the serialized `--` placeholder to clear, render `Zone: --` directly and call `DemoDisplayIdFormatter` only while rendering a real GEOID.

**Shared Dev owner handoff.** [GlobalHUDController.cs](../../../Scripts/Zones/GlobalHUDController.cs) Â· [DemoDisplayIdFormatter.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Utilities/DemoDisplayIdFormatter.cs)

**Accept when verified.** Repeat refreshes with a real GEOID and repeat disable/re-enable after clear. The short ID is stable, the cleared label is `Zone: --`, and a new hover renders normally.

### 32. HUD-06 â€” Present typed tower status from Communication

**Approved, implementation pending.** Depends on `COMMS-01`, `COMMS-02`.

Compute a typed tower summary in CommunicationController with tower ID, served GEOIDs or count, overall status, and Warned/Pending/Unreached counts. Use the controller's Unreached default for absent records and keep the overall rule explicit (inactive is Unreached, active with a nonempty fully warned set is Warned, and other active towers are Pending). Pass the summary through `CommunicationPresentation.TooltipBindings`. Keep formatting and UI in the presenter and remove its status-source binding and controller lookup.

**Dev feature work.** [CommunicationController.cs](../../../Dev_CommunicationSystem/CommunicationController.cs) Â· [CommunicationPresentation.cs](../../../Dev_CommunicationSystem/CommunicationPresentation.cs)

**Shared Dev owner handoff.** [MapHoverTooltipController.cs](../../../Scripts/Zones/MapHoverTooltipController.cs)

**Accept when verified.** Inactive, active mixed, missing-record and all-warned towers display corresponding status and counts. A warning update refreshes the currently hovered tower.

### 33. ALERTS-01 â€” Publish committed baseline assessment for Alerts

**Approved, implementation pending.** Depends on `ZONE-01`, `ZONE-04`.

BaselineRisk uses its existing startup readiness and explicit recalculation paths and publishes `BaselineRiskCalculated` after committing results. Expose readiness and the completed result through a passive controller query. Alerts reads it and displays `High-risk zones pending assessment` while unavailable and a zero count on a completed empty High/Critical count.

**Shared Dev owner handoff.** [ZoneBaselineRiskController.cs](../../../Scripts/Zones/ZoneBaselineRiskController.cs) Â· [AlertsController.cs](../../../Scripts/PanelController/AlertsController.cs)

**Accept when verified.** With Alerts enabled before or after assessment, delayed prerequisites and explicit recalculation, current committed results render. An Alerts read never starts a calculation or nested refresh.

### 34. ALERTS-02 â€” Refresh Alerts as each label binds

**Approved, implementation pending.** Depends on `ALERTS-01`.

Discover `high_risk_zones_alert_label`, `barrier_units_alert_label` and `time_before_flood_alert_label` independently, and render current values into available labels as each binds. Keep enable, `BaselineRiskCalculated` and barrier-unit/turn setters as triggers. Keep discovery outside rendering and retry missing labels up to the existing 30-frame limit.

**Shared Dev owner handoff.** [AlertsController.cs](../../../Scripts/PanelController/AlertsController.cs)

**Accept when verified.** Labels arriving on separate frames get current values, including updates before binding. A missing label does not block the others, retry is bounded, and re-enable shows current values.

### Alerts and flow (tasks 33–36)

### Score, Water start and Advisor (tasks 37–40)

### Barrier toast (task 41)

### 35. FLOW-01 â€” Give the opening briefing one transition owner

**Approved, implementation pending.** Depends on `UI-01`, `ALERTS-01`.

Make GameIntroOutroSequenceController the shared briefing visibility and transition owner. Remove competing visibility writes and delayed reopening from ScenarioIntroController and AdvisorMainController while preserving their needed initialization, accepted risk request, small-advisor restoration and weather/event behavior. Audit the existing dynamically added AdvisorMainController before transferring or retiring any responsibilities.

Inspect advances and starts weather only after the risk action has actually been accepted. Establish a real success result where the current `ShowBaselineRiskOverlay()` void call provides none. Close completes the fade once. An early dismissal cancels reopening.

**Shared Dev owner handoff.** [GameIntroOutroSequenceController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs) Â· [ScenarioIntroController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/ScenarioIntroController.cs) Â· [HighRiskManager.cs](../../../Scripts/Zones/HighRiskManager.cs)

**Production owner handoff.** [AdvisorMainController.cs](../../../../Game/Features/UI/Scripts/UI_Advisor_Scripts/AdvisorMainController.cs)

**Accept when verified.** Exercise immediate and delayed Inspect and Close, failed/missing risk inputs, visible fade before HUD reveal, small-advisor restoration and single weather notification. The briefing stays dismissed.

[Wave6FixPlan](Dev_Wave6FixPlan.md#opening-briefing-ownership)

### 36. FLOW-02 â€” Constrain weather binding and clean up its lifetime

**Approved, implementation pending.** Depends on `FLOW-01`.

Require the intended `Rainfall` particle system. Reject unrelated fallback and ambiguous discovery, diagnose missing setup, and bind lightning deliberately. Resolve and validate rain and capture authored defaults before calculating transition targets. Schedule lightning only after successful heavy-rain entry.

On disable cancel rain blends and delayed lightning, stop active rain and the owned lightning loop, and return to Clear. Check spawned-strike cleanup and leave unrelated effects alone.

**Production owner handoff.** [WeatherSequenceController.cs](../../../../Game/Features/UI/Scripts/UI_Controller_Scripts/WeatherController/WeatherSequenceController.cs) Â· [LightningController.cs](../../../../Game/Features/UI/Scripts/UI_Controller_Scripts/WeatherController/LightningController.cs) Â· [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Shared Dev owner handoff.** [ScenarioIntroController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/ScenarioIntroController.cs)

**Accept when verified.** Missing or ambiguous rain does not affect unrelated particles. Late binding uses authored emission. Rapid transitions, failed heavy-rain entry, disable during a storm and re-enable leave correct rain, lightning and spawned strike state.

### 37. SCORE-01 â€” Wire and verify both temporary Score exits

**Approved, implementation pending.** Depends on `UI-01`.

Bind the authored X `sp_close_btn` and Continue `sp_continue_btn` to the same guarded exit in `GameIntroOutroSequenceController`. Capture the current `Time.timeScale` once per Score entry, including `0`, and restore it exactly once on exit or disable cleanup. Hide Score, restore gameplay HUD and navigation/focus, and handle an open Preparation or Extra Info popup without leaving a stale popup stack.

Detach the old callbacks on disable or document replacement and bind once to each current button on remount. Repeated clicks and repeated cleanup are idempotent. Keep this flow temporary until Phase/Time owns scoring and pause.

**Shared Dev owner handoff.** [GameIntroOutroSequenceController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs) Â· [UIVisibilityGroupController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/UIVisibilityGroupController.cs)

**Dev feature work.** [UIManager.cs](../../../Dev_UINavigation/Scripts/UIManager.cs)

**Production owner handoff.** [ScorePanel.uxml](../../../../Game/Features/UI/UI_Documents/UI_Panels_Tooltips/ScorePanel.uxml)

**Accept when verified.** Open Score manually in the integrated fixture and exercise X and Continue separately before enabling the Water-driven timer. For each, verify one exit, restored HUD/navigation and the captured time scale, including `0` and a nondefault positive value. Repeat with double clicks, a popup open, disable while open, and remount.

[L1 spec](L1-spec.md) Â· [DeferredReviewWork](Dev_DeferredReviewWork.md#d-w6-05--score-panel-has-no-working-player-exit)

### 38. WATER-03 â€” Publish a successful modern Water start signal

**Approved, implementation pending.** Depends on `BARRIER-02`.

Publish an explicit successful-start C# notification after `BeginSimulation` commits the first real start for the run. Keep a passive way for late subscribers to catch up once, including auto-start. Use the run/reset boundary to scope deduplication and reset the start marker only on a successful new-run reset. Failure, reset alone, repeated begin and pause/resume do not publish another first start. Water retains reset and step as separate notifications.

**Dev feature work.** [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs) Â· [WaterLifecycleCoordinator.cs](../../../WaterSystemRefactor/Scripts/WaterLifecycleCoordinator.cs)

**Accept when verified.** Observe a single start on successful automatic/manual first start, no start on failures, initialization/reset alone or pause/resume, and a new start following a successful reset and start. Early and late subscribers can each react once per run.

[Wave6FixPlan](Dev_Wave6FixPlan.md#remove-legacy-score-trigger)

### 39. SCORE-02 â€” Arm the temporary Score timer from modern Water

**Approved, implementation pending.** Depends on `SCORE-01`, `WATER-03`.

After `SCORE-01` passes both exits, replace the legacy `WaterSimulator.OnSimulationStarted` subscription, lookup, serialized references and legacy flood-start path with the successful modern start signal. Audit serialized and code callers before retiring public entry points. Keep the configured delay (20 seconds in the reviewed scene, with the 7-second code default preserved), bind and detach with enable/disable, and handle late enable, reset and resume without duplicate or stale timers. Hand long-term scheduling to Phase/Time.

**Shared Dev owner handoff.** [GameIntroOutroSequenceController.cs](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Scripts/GameIntroOutroSequenceController.cs)

**Dev feature work.** [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs)

**Production owner handoff.** [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Accept when verified.** With the legacy simulator inactive, a successful modern start arms one Score countdown, including configured late catch-up. Pause/resume cannot arm another. Disable and reset do not leave a stale countdown. The new run shows Score and both exits still work.

### 40. ADVISOR-01 â€” Announce modern flood start once

**Approved, implementation pending.** Depends on `WATER-03`.

Replace the Advisor's legacy WaterSimulator field, resolution and subscription with the same modern successful-start contract. Reconcile late enable/startup, unsubscribe the exact publisher, and scope message deduplication to the run.

**Production owner handoff.** [AdvisorPanelController.cs](../../../../Game/Features/UI/Scripts/UI_Advisor_Scripts/AdvisorPanelController.cs) Â· [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Dev feature work.** [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs)

**Accept when verified.** With modern-only automatic or manual start, the notice appears once. Failure, reset alone and resume do not duplicate it. Late enable and disable/re-enable honor catch-up and cleanup.

### 41. BARRIER-04 â€” Provide a Barrier toast document in the Dev fixture

**Approved, implementation pending.** Depends on `BARRIER-01`.

Author Dev UXML and USS with `npc_toast`, `npc_toast_text`, optional `npc_toast_name`, and `hidden`, `npc-toast-bottom`, `npc-toast-top`. Use gameplay HUD styling and input passthrough.

In a Dev-owned copy of PlayableTilemap, attach a `UIDocument` to the active `NpcSystem` GameObject so the existing `GetComponent<UIDocument>()` binds. Assign Dev UXML and gameplay Panel Settings, choose document sort order against HUD/popups/briefing/Score, retain timings and a single `NpcToastController` instance.

Hand production `PlayableTilemap` wiring to the authorized scene owner. The owner assigns the accepted template and Panel Settings to a same-object UIDocument and transfers the verified sort order.

Use production scene and NpcToastController read-only in the Dev fixture. Handoff covers production scene wiring.

**Dev feature work.** `Assets/Dev/Dev_BarrierNotifications/` Â· [BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs)

**Production owner handoff.** [NpcToastController.cs](../../../../Game/Features/UI/Scripts/UI_Advisor_Scripts/NpcToastController.cs) Â· [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Accept when verified.** Clean import and Play Mode have no missing-document or missing-element error. An actual Barrier action produces delay, typing, hold and hide. Check repeated notices, both anchors, empty speaker, scaling, overlay order, input passthrough and disable/re-enable.

[Wave6FixPlan](Dev_Wave6FixPlan.md#barrier-notification-document--first-round)

### Hygiene and minimap (tasks 42–44)

### Integrated verification and cleanup (tasks 45–46)

### 42. HYGIENE-01 â€” Drop the three tracked editor-session changes

**Approved, implementation pending.**

Restore these three tracked paths to the reviewed base content on the PR. Preserve the existing ignore policy and tracking rules. The repository owner prepares this change while preserving unrelated editor state.

- `UserSettings/EditorUserSettings.asset`
- `UserSettings/Layouts/CurrentMaximizeLayout.dwlt`
- `UserSettings/Layouts/default-6000.dwlt`

The authorized repository owner applies this cleanup.

**Accept when verified.** The three paths have no diff against the reviewed base. Existing `.gitignore` rules and tracking scope are preserved.

[P4 standards](P4-standards.md)

### 43. HYGIENE-02 â€” Drop merge artifacts and empty folder metadata

**Approved, implementation pending.**

Remove the two added root artifacts and the eight incoming empty-folder metadata identities from the PR. Preserve the existing populated `Assets/Third Party/` folders and GUIDs. `Assets/Dark UI.meta` is an incoming identity, even though rename detection pairs it with retired `Assets/Dev/Ash_dev/ash_dev_scripts.meta`.

- `merge-conflicts.txt`
- `mono_crash.44484ba24.0.json`
- `Assets/Dark UI.meta`
- `Assets/IsoTools.meta`
- `Assets/IsoTools/Examples.meta`
- `Assets/LeanTween.meta`
- `Assets/TextMesh Pro.meta`
- `Assets/_Project.meta`
- `Assets/_Project/Models.meta`
- `Assets/_Project/Models/tempIsoFiles.meta`

The authorized repository owner applies this cleanup.

**Accept when verified.** With rename detection disabled, the ten incoming additions are gone and no populated third-party folder identity is removed. Check that the retired Dev folder metadata remains retired.

[P4 standards](P4-standards.md#folder-identity)

### 44. MINIMAP-01 â€” Keep the inactive minimap inactive

**Preserve current behavior.**

Preserve `Minimap` with `m_IsActive: 0`. If an authorized scene cleanup is already touching the inactive object, confirm it is unused and remove stale missing-script or retired `MiniMapPanel.uxml` bindings where present.

Production scene instruction for the authorized owner only.

**Production owner handoff.** [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Accept when verified.** The integrated fixture leaves Minimap inactive. A scene cleanup touching it leaves no stale binding on the edited object.

[DeferredReviewWork](Dev_DeferredReviewWork.md#d-w7-01--minimap-remains-disabled-until-its-ui-is-restored)

### 45. VERIFY-01 â€” Import and exercise the integrated Dev fixture

**Disposition (2026-12-17):** The user accepted the integrated evidence as satisfactory for assessing PR24 fixes and authorized proceeding to PREFIX-01. The clean import, live legacy comparison, full controller mid-batch rejection and native/rendered interaction evidence were not established; see the latest testing handoff. Performance and separate focused tests remain deferred. URP diagnostics are tracked in GitHub issue #38.

The original verification plan depended on `ZONE-01`, `ZONE-02`, `ZONE-03`, `ZONE-04`, `WATER-01`, `WATER-02`, `BARRIER-01`, `BARRIER-02`, `BARRIER-03`, `SHELTER-01`, `COMMS-01`, `COMMS-02`, `COMMS-03`, `EVAC-01`, `EVAC-02`, `EVAC-03`, `EVAC-04`, `EVAC-05`, `IMPACT-01`, `IMPACT-02`, `IMPACT-03`, `IMPACT-04`, `IMPACT-05`, `UI-01`, `UI-02`, `UI-03`, `HUD-01`, `HUD-02`, `HUD-03`, `HUD-04`, `HUD-05`, `HUD-06`, `ALERTS-01`, `ALERTS-02`, `FLOW-01`, `FLOW-02`, `SCORE-01`, `WATER-03`, `SCORE-02`, `ADVISOR-01`, `BARRIER-04`.

Use an approved integrated Dev fixture, preferably the Dev-owned PlayableTilemap copy for the toast, and record revision, editor version (project pin `6000.0.63f1`), scene, serialized bindings and actual results. Fresh import and compile are pending. Existing Dev scenes do not establish the integrated chain.

Trace delayed readiness and enable/disable, then a small Barrier, Shelter, Communication and Evacuation action chain through Water step and reset. Compare known dry/land and wet readings at identical absolute cells in modern and legacy water. Capture Barrier state and Water edges, action/event counts, mitigation, F1 impact, HUD and A2 JSON at the step/reset boundaries.

Exercise rejected mid-batch placement, failed and successful-empty rebuilds, selection/confirmation callback re-entry, popup re-entry, route display/hit agreement, and modal click/tool switching while Barrier activation is pending. Record tool contention under the existing Tool FSM deferral. Run both manual Score exits before enabling the modern timer, then rerun the full Score flow. Confirm toast and modern flood notice.

After the small trace is reproducible, record CPU, allocations, frame spikes, event counts and object counts at larger load. Compare shared operations at both reviewed pins with matched fixture/settings and record any differences in setup.

Use the production scene as the read-only fixture template.

**Dev feature work.** `Assets/Dev/Dev_BarrierNotifications/`

**Production owner handoff.** [PlayableTilemap.unity](../../../../Game/Content/Scenes/PlayableTilemap.unity)

**Accept when verified.** A fresh import and compile succeed and records name the exact run and fixture. The successful chain, reset, failures, callbacks and both Score exits have observable results. Load evidence follows the reproducible small trace. Keep Unity verification pending until the integrated checks run.

[wave8 checkpoint](wave8-checkpoint.md#runtime-evidence-and-pending-follow-up) Â· [review plan](review-plan.md#x1-focused-cross-system-stress-plan)

### 46. PREFIX-01 â€” Run one final PR-wide filename-prefix cleanup

**Safe Dev pass complete.** The user approved deferring production-dependent renames. The [move and owner handoff map](../../Records/Dev_PREFIX01_Map.md) lists all 127 completed pairs and 111 deferred candidates. A clean Unity import of the merge candidate remains open.

Re-inventory the final PR diff in one pass after implementation and integrated verification. Start with the pinned packet selectors recorded here, including Wave 2 and 3. Include only agreed applicable Dev files and exclude all files under Assets/Dev/AgentRef, per user decision. Route protected/shared moves to their owners.

Move each applicable payload with its existing `.meta`; preserve the GUID, fileID and Unity component identity. Coordinate type/class changes where Unity requires matching filenames. Update path-based and serialized references with the moves, including protected consumers via the authorized owner. Record the old-to-new map.

The write rules apply individually to every selected payload, sidecar and referencing asset, including shared Dev and protected production/repository paths.

**Dev feature work.** [Dev](../../../)

**Read-only archive.** [inventory.csv](inventory.csv)

Use these selectors on `inventory.csv`. Keep matching change rows under `Assets/Dev/` with a non-`Dev_` payload basename, then pair the existing sidecar. These counts describe the reviewed diff. Recheck all packets against the final diff for added first-round files and other applicable names.

| Reported scope | Diff status | Pinned payloads |
| --- | --- | ---: |
| Z1, Z3, Z4 | A | 10 |
| B1, B2, S1, S2, S3 | A | 19 |
| C1, C3, E1, E3 | A | 12 |
| F1, F2, Z5, A2 | A | 5 |
| P1 | A | 3 |
| P2 | A | 22 |
| P3 | A, R100 | 126 |
| D1 | A | 1 |

The P3 count includes 95 additions and 31 moves within Dev. The P2 count covers the 22 added images. D1 identifies `Assets/Dev/Ash_dev/ReadME.md`. All AgentRef payloads and sidecars are excluded from PREFIX-01 by user decision. [Inventory](inventory.csv) Â· [Wave 2](wave2-checkpoint.md) Â· [Wave 3](wave3-checkpoint.md) Â· [Wave 7](wave7-checkpoint.md) Â· [DOC Standards](DOC-standards.md)

**Accept when verified.** All agreed pairs move once with their existing GUIDs. Check unique metadata owners, class/asset imports, script and prefab/scene bindings and path references after a fresh import/compile. No unrelated names or review archive files change.

[DeferredReviewWork](Dev_DeferredReviewWork.md#d-w7-04--final-filename-prefix-and-asset-cleanup) Â· [inventory](inventory.csv)

## Other review dispositions

The archived checkpoint statuses govern any finding outside these master IDs. The temporary Score exit and Dev Barrier toast are now tracked above.

| Finding | Status | Owner or dependency |
| --- | --- | --- |
| Settings button action and Settings UI [Review record](Dev_DeferredReviewWork.md#d-w6-04--settings-button-has-no-action) | pending decision | Menu/UI |
| Baseline-risk presentation ownership, including authored colors and limits and Advisor fallback migration [Review record](Dev_Wave1FixPlan.md#4-z4-ownership-information-for-a-human-decision) | pending decision | Baseline Risk and UI |
| Legacy Zone, Barrier, Communication and Evacuation input migration, tool arbitration and shared hover/tooltip mounting and document ownership [Review record](Dev_DeferredReviewWork.md#d-w4-01--u2-tool-mode-arbitration) | deferred | New Input System and Tool State FSM |
| HUD turn accounting, A2 authoritative phase/turn, long-term navigation/scoring/pause and population authority [Review record](Dev_DeferredReviewWork.md#d-w6-01--phase-driven-navigation-and-scoring) | deferred | Phase/Time and Resources |
| Remaining live-water migration for damage, route passability, Shelter candidate checks and placement safety, and legacy scene trigger retirement [Review record](Dev_DeferredReviewWork.md#d-w7-03--migrate-remaining-live-water-consumers-to-watercontroller-refactor) | deferred | Water and consuming subsystem owners |
| Disabled Actions late resubscription guard [Review record](Dev_Wave4FixPlan.md#u2-follow-ups) | pending approval | Actions/UI |
| Unapproved Zone visibility, Barrier static-event policy, Shelter origin/recovery, Communication/Evacuation asset lookup, helper callback direction and other checkpoint findings [Review record](wave3-checkpoint.md#pending-follow-ups-and-next-wave-contract) | pending | Respective subsystem owners |
| F1 immediate resume refresh cadence, F2 cold readiness policy and unapproved Z4 evacuation-adjusted risk refresh ownership [Review record](wave5-checkpoint.md#verification-and-pending-work) | pending | Water, Flood Impact, Zone and Editor owners |
| Z5 overlay manager consolidation and A2 publisher replacement [Review record](wave5-checkpoint.md#developer-review-decisions) | no follow-up | Review owner |
| Deterministic systematic display labels [Review record](Dev_DeferredReviewWork.md#d-w6-02--optional-systematic-display-labels) | optional | Presentation |
| Small Advisor X typing cleanup [Review record](Dev_DeferredReviewWork.md#d-w6-06--small-advisor-close-does-not-stop-typing) | deferred | Advisor/UI |
| Whether the tower activation artwork's 2Ã— rendered size is intentional (32 versus 64 PPU) [Review record](Dev_DeferredReviewWork.md#d-w7-05--confirm-tower-activation-artwork-scale) | pending decision | Communication visuals |
| Stale serialized asset URLs with resolving GUIDs and fallback Shelter artwork require observed import/reference or fallback failure [Review record](Dev_Wave7FixPlan.md#deferred-to-final-cleanup) | conditional only | UI/asset owners |
| Possible duplicate UI code and Ash_dev README provenance [Review record](Dev_Wave7FixPlan.md#deferred-to-final-cleanup) | ignored | Review owner |
| AgentRef records/mockup prefix scope and all other unapproved checkpoint findings retain their archived status [Review record](DOC-standards.md) | pending decision | Review/repository owners |

## Reference checks

Validate unique fix IDs, dependency order, matching coverage in both files, current targets, and the exact Wave 7 path lists against the pinned diff. Record runtime evidence only after the integrated Dev fixture runs. The project guidanceâ€™s `Assets/Game/Features/WaterSystem/README.md` path is absent in this checkout. The pinned review uses the existing Water refactor guide. [Water refactor guide](../../../WaterSystemRefactor/README.md) Â· [Wave 8 verification handoff](wave8-checkpoint.md)

