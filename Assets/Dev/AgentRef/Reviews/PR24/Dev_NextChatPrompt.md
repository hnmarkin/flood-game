# PR24 continuation prompt — 2026-12-17

Copy everything below into the next chat.

---

You are continuing an ongoing task in `C:\Users\hmark\flood-game-pr24`. Work autonomously and finish promptly. Use **Luna subagents for individual tasks**, as requested earlier. Do not stop at a plan or at a status report when you can perform the next authorized action. If you encounter a real blocker, explain it precisely and finish independent work first. Send concise progress updates.

## Required project instructions

Read and follow the repository's `AGENTS.md` instructions and `Assets/Dev/AgentRef/guidelines.md`. For development, read `Assets/README.md` and `Assets/Game/Core/Architecture/architecture.md`; for UI work also read `Assets/Dev/AgentRef/UIArchitectureReference.md`. The named `Assets/Game/Features/WaterSystem/README.md` does not exist; the available relevant refactor documentation is `Assets/Dev/WaterSystemRefactor/README.md`.

- **Never write anything under `Assets/Game`**. Production scripts, scenes and assets there are read-only. User-owned production changes already exist; preserve them. Do not use Unity to save a protected scene.
- Work within `Assets/Dev` and respect the project guidelines and existing user authorization. The user earlier authorized work anywhere under `Assets/Dev`; preserve their edits and existing work. Do not revert, clean, reset, or overwrite unrelated changes.
- Record relevant implementation changes briefly under `Assets/Dev/AgentRef/Records`. Preserve Unity `.meta` identities and serialized references.
- Inspect `git status` before edits or operations that could affect the working tree. No commits or pushes have been requested.

## User decisions and priority — these override older handoff instructions

The user wants to finish soon. They explicitly **skipped the remaining separate focused acceptance checks** and asked that possible future tests be recorded under `D-PR24-VERIFY-FOLLOWUP` in `Assets/Dev/AgentRef/Reviews/PR24/Dev_DeferredReviewWork.md`. Do not restart those individual acceptance suites as prerequisites to VERIFY-01. This does not waive the integrated VERIFY-01 evidence itself.

They also explicitly **deferred the historical matched-load performance comparison**, recorded under `D-PR24-LOAD` in the same file. Do not run it as a prerequisite for this task or treat its absence as an obstacle. The reviewed pins were main `d2956f773a717cbafa03419472bd094e6c617ea3` and PR snapshot `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; the current uncommitted work is later than the PR snapshot. Do not imply performance was verified.

The immediate objective is to **continue and finish VERIFY-01**, using the existing Dev fixture and the evidence already obtained. Move directly to the outstanding integrated checks, avoid repeating earlier work without a reason, and report actual failures or unavailable evidence honestly. Then follow the project's stated subsequent steps, including `PREFIX-01` only when its dependencies and scope permit; do not silently expand into unrelated cleanup or write protected paths.

Read, in order:

1. `Assets/Dev/AgentRef/Reviews/PR24/Dev_TestingHandoff.md` — especially the latest entries at the end. Older entries instructing completion of the separate acceptance suites and the historical benchmark first are **superseded** by the user decisions above. Some interim statements are historical and have been superseded by later results.
2. `Assets/Dev/AgentRef/Reviews/PR24/Dev_Round1Master.md`, especially `VERIFY-01` and `PREFIX-01`.
3. `Assets/Dev/AgentRef/Reviews/PR24/Dev_DeferredReviewWork.md`, especially the two PR24 deferrals above.
4. `Assets/Dev/AgentRef/Reviews/PR24/Dev_VERIFY01_Trace.json` — actual recorded before/step/reset A2 JSON snapshots from the partial integrated run.
5. `Assets/Dev/AgentRef/Reviews/PR24/Dev_Round1Status.md`; its older checkmarks and narratives are historical and do not independently prove acceptance or production integration.

## Workspace and Unity state at handoff

- HEAD was `4a8f7fc35448605d91c14c7a78308d7095ff9383`, with extensive tracked and untracked work. Recheck, as it may have changed.
- Unity MCP instance was project `flood-game-pr24`, Unity `6000.0.63f1`; the editor was in Edit Mode with production `Assets/Game/Content/Scenes/PlayableTilemap.unity` active. After the last run, `Time.timeScale` was restored to 1 and `Application.runInBackground` to false; verify rather than assume.
- Before using Unity tools, read `mcpforunity://editor/state`, `mcpforunity://project/info`, `mcpforunity://instances` and `mcpforunity://custom-tools`. If using the Unity MCP skill, read its instructions. Check the active scene and whether it is dirty before switching. The test scene is `Assets/Dev/Dev_BarrierNotifications/Dev_PlayableTilemap.unity`.
- If background execution is needed for unfocused Play Mode, temporarily set `Application.runInBackground=true`, then restore its prior value **after stopping** Play Mode. Stop Play Mode and restore the previous clean scene without saving protected files. Preserve existing user changes and avoid reverting EditorSettings, layouts, TMP assets or other files unless you know they were generated by your own operation and were initially clean.
- Explicitly user-owned modified files include `Assets/Game/Features/LegacyWaterSystem/WaterTileType_RendererDef.asset`, `Assets/Game/Features/UI/Scripts/UI_Advisor_Scripts/NpcToastController.cs`, and `Assets/Dev/Scripts/Main_UI/UI_Flow_Controllers/ScenarioIntroController.cs`. The user fixed `NpcToastController.OnDisable()` to call `HideNow()`; it now stops the coroutine, clears text and hides the toast. Do not undo this. `UserSettings/Layouts/CurrentMaximizeLayout.dwlt` was already modified; `UserSettings/EditorUserSettings.asset` is also modified and must be preserved.

## Dev fixture and implementation context

The refreshed Dev scene was copied from the user's production scene and has a toast UIDocument on NpcSystem with shared PanelSettings, Dev toast UXML and sort order 13; `LightningController.playOnStart` is false in the fixture. It adds `ScenarioIntroController` for the Dev scene name and substitutes `Dev_AdvisorPanelController` for production Advisor, bound to modern Water. Seven unreferenced missing-script components inherited from production were removed **in the Dev fixture only**. Check current scene data before relying on these bindings.

The shared `GameIntroOutroSequenceController` supports manual Score exits and a modern Water timer. Its `subscribeToWaterStarted` defaults false and is saved disabled in the fixture; the scene's delay is 20 seconds. VERIFY-01 specifies manual exits first, then temporarily enabling the timer and repeating the flow. The production `PlayableTilemap` scene has Lightning Play On Start enabled; its owner must change that separately. The modern Advisor production integration, legacy start-button disposition and production NpcSystem toast document remain owner handoffs. These production changes are distinct from running the Dev fixture.

The Dev toast template was fixed: `picking-mode=Ignore` is now on the UXML toast and both labels; the ineffective USS picking-mode declarations were removed. Unity reported Ignore on each in Play Mode. Do not confuse this with a native input passthrough test.

## What has actually been observed

On the current working tree, Unity refreshed changed assets and compiled in `6000.0.63f1`. This was **not** a clean Library reimport. The console still reported `UniversalRenderPipelineGlobalSettings` missing types; don't claim a clean import or clean console. Whether it affects confidence is not established. Other prior startup warnings involved Zone readiness/outline, tooltip roots and `DontDestroyOnLoad` on a non-root object; some may be transient.

An integrated Dev-fixture Play Mode trace was started:

- Water and Zone index became ready; 23 zones and eight Communication towers were present. Three Shelter candidates appeared after refresh. A Shelter was placed at `(17,47,0)`.
- A Barrier was committed for GEOID `01097002400` by invoking its actual private zone commit path with live data. This was **not a native pointer click**. A Communication tower (`tower_01`) was activated via its private method, and an Evacuation route was selected. One event was observed for each successful Barrier commit, tower activation and route selection. An earlier attempt activated a detached tower snapshot and did not affect live state; it was corrected by using the actual live tower instance. Do not treat the earlier attempt as a success.
- One Water step and one reset succeeded and each emitted one event; Flood Impact refreshed twice. One selected route evacuated 250. After reset, an X barrier edge for the committed zone remained at height 40 and seepage 0.001. Impact for the selected route's zone reported 250 evacuated and evacuation mitigation approximately 0.1356484.
- `Dev_VERIFY01_Trace.json` contains actual summary JSON before the step, after the step and after reset, including risk, impact, Shelter, Evacuation and Communication data. Do not manufacture additional observed values.
- At absolute cell `(0,63)` modern Water reported depth 0; at `(30,63)` it reported approximately 5.194. The legacy `TileMapData.water` grid was null and the legacy tile-water values were 0, so the requested **live modern-versus-legacy comparison was not established**. Explain this limitation or find a valid equivalent comparison without activating unsafe/irrelevant legacy systems.
- Manual Score X and Continue, followed by a temporary one-second Water timer and Continue, worked using simulated Clickable methods. Advisor displayed text after modern start. These are simulated interactions, not native hardware clicks. HUD controller presence was established, but complete HUD boundary values were not captured.
- Prior focused observations include ZONE-04 full two-zone calculation with exactly one overflow warning and finite risk, WATER-02 asset-band resolution, and many Score, Advisor and weather lifecycle checks. Their exact scope is in the handoff; avoid turning them into blanket pass claims.

## Remaining VERIFY-01 work

Work through the remaining applicable **integrated** portions of `Dev_Round1Master.md` without reopening the deferred standalone checks or benchmark:

- Assess whether a fresh import/compile can be performed safely without writing protected assets or destroying user state. The prior operation was only an incremental refresh plus compile. If a genuinely clean Library import is not feasible within the constraints, record the concrete limitation instead of claiming it happened.
- Complete or clearly characterize the legacy-versus-modern dry/wet depth comparison, preserving the distinction between unavailable legacy live data and a numerical mismatch. Capture meaningful HUD and Barrier/Water edge evidence at step/reset boundaries beyond mere component presence.
- Exercise the required integrated failure and callback/re-entry paths, including partial/rejected Barrier batch, failed and successful-empty rebuilds, selection/confirmation re-entry, popup re-entry, route display/hit agreement, and modal/tool switching during pending Barrier activation, as feasible in the fixture. The project explicitly defers broader Tool FSM/input migration: report actual contention rather than inventing a clean ownership model. Distinguish private invocation, simulated UI events and native input.
- The recorded manual Score exits and modern timer run can be reused as evidence with their stated limitations. Confirm toast and modern notice only to the extent necessary for the integrated trace. Reuse the captured JSON and recorded state rather than repeating the successful chain unnecessarily.
- Update the testing handoff and status with what was actually observed. Mark VERIFY-01 complete only if its non-deferred requirements were satisfied; otherwise identify the exact remaining blocker or incomplete evidence and do not manufacture a pass. Do not reclassify user-deferred performance or separate focused checks as blockers.

The user values speed, concrete results and continuity. Do not ask for repeated approval for work already authorized. Any action requiring `Assets/Game` changes must be handed to its owner, not performed by you.
