# PR #24 round one, Group 3

Communication clears towers, cell lookup, warnings, visuals, hover outlines, and the selected panel during regeneration. Regeneration from an activation callback keeps the stale tower panel closed. Startup keeps its 120-frame retry window and final diagnostic, and a ready map with zero towers completes generation. Public tower queries return detached records and served-GEOID lists. The panel controller owns visibility and rebinds its callbacks when the document remounts or the controller is re-enabled.

See the [round-one status](../Reviews/PR24/Dev_Round1Status.md#communication) for verification and the production scene and UXML handoffs.
