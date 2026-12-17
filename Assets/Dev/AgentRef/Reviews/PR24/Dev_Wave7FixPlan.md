# PR24 Wave 7 — first-round and deferred decisions

This plan records the review owner's Wave 7 adjudication. It is planning documentation only; no gameplay, scene, prefab, image, project-setting, or repository artifact changes were made.

## First-round changes

| Packet | Decision | Developer action |
| --- | --- | --- |
| P2 water renderer | Fix now | Change `WaterTileType_RendererDef.asset` flooded replacement bands to contiguous `[0,1]`, `[1,3]`, `[3,1000]`. Preserve the three existing visual stages. |
| P4 ignore policy | Fix now | Drop the three tracked `UserSettings` edits from PR 24; do not change the ignore policy as part of this fix. |
| P4 repository hygiene | Fix now | Remove `merge-conflicts.txt`, `mono_crash.44484ba24.0.json`, and all eight incoming empty-folder `.meta` files from PR 24. |
| P3 Communication restore | Fix in first round — owner: CommunicationPanelController (C3) | Ensure the restore button `com_panel_collapsed_btn` becomes visible whenever its parent `com_panel_collapsed` is revealed. The UXML currently gives the button inline `display: none`, so changing only the parent display cannot restore it. Keep minimize/expand behavior consistent across both C3 and U5 handlers; verify restore after minimizing. |

## Deferred to final cleanup

- Defer the 22 added image assets and their paired metadata. Include them in the final Dev filename-prefix pass; preserve GUIDs and update references together if any asset is renamed.
- Defer all reported Wave 7 Dev filename-prefix findings to the final PR-wide pass. The scope is listed in [P2 Standards](P2-standards.md), [P3 Standards](P3-standards.md), [D1 Standards](D1-standards.md), and the other packet Standards reports. Rename applicable files with their Unity sidecars, preserve GUIDs, and verify serialized/path references. Do not rename files outside the agreed policy scope.
- Record the tower artwork sizing for a focused cleanup decision: the active and inactive sprites have identical pixels but different pixels-per-unit, so activation doubles their rendered dimensions at the shared scale. Confirm whether the 2x size is intentional with the communication visual owner; if not, normalize the import scale or presentation scale and verify both states.
- The shelter image is referenced as `defaultShelterSprite` and is a fallback when no shelter-specific sprite resolves. This can affect the fallback presentation, but is not a general shelter visual path. No PR 24 change is justified without an observed import or fallback failure; confirm the reference/import only if shelter defaults are changed.
- Asset-reference findings that have uniquely resolving GUIDs and only stale serialized URLs are low-impact in this review. Do not create cleanup work for those. Revisit only a reference shown to fail import or runtime resolution.
- Ignore the possible duplicated UI code finding. The shared layout is an intentional starting point; no shared class is requested.
- Ignore the Ash_dev README provenance finding; it is a private working reference.
- Keep the existing live-water consumer migration as the separate deferred Refactor entry D-W7-03.

## Deferred cleanup task scope

At the final PR cleanup, re-inventory all reported Dev filename-prefix findings across Wave 7 packet reports, including the 22 image assets and D1's added `Ash_dev/ReadME.md`. Pair Unity assets with existing `.meta` files and preserve GUIDs. Then resolve the tower-size intent with its owner. The low-impact stale URL references and shelter fallback extension do not enter this task absent evidence of a broken reference/import.

## Review limits

These are source and serialized-asset judgments from the pinned review. No Unity import, Play Mode, gameplay, or visual check was run. The checkout also contains unrelated pre-existing edits and untracked files; preserve them while a developer applies the first-round plan.

