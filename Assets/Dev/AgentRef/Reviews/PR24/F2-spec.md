# F2 Spec review

[Plan](review-plan.md) · [Wave checkpoint](wave5-checkpoint.md) · counterpart [Standards](F2-standards.md)

Base `d2956f773a717cbafa03419472bd094e6c617ea3`; HEAD `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b` (verified). The supplied behavior claim is [the validator record](../../Records/2026-10-12-flood-impact-validator.md#L3): sample ZoneController tiles against WaterController depths, read existing FloodImpactController results, report PASS/FAIL/UNAVAILABLE, and do not start, reset, or mutate simulation/gameplay state. No independent acceptance spec is supplied.

## Finding

No demonstrated mismatch against that claim. The window samples converted zone cells through `WaterController.GetWaterDepth`, reads the existing per-GEOID result through `TryGetFloodImpactResult`, and builds checks with PASS/FAIL/UNAVAILABLE branches ([sampling](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L380), [cached result lookup](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L315), [checks](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L436), [status gates](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L520)). Its refresh loop does not call water step/reset or flood recomputation APIs.

Cold-start caveat: option refresh calls `GetAllZoneTiles` and snapshot capture reads `TileOrigin` ([window](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L336), [TileOrigin read](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L283)). Z2's getters can rebuild the derived zone index (`GetAllZoneTiles` is at [ZoneController](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L152)); `ZoneController` delegates cold reads to `RebuildZoneIndex`, and both its uninitialized `TileOrigin` getter and `ZoneIndex.TryBuild` call `Tilemap.CompressBounds` ([getter](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L103), [TileOrigin](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L69), [index build](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L91)). This can update the index/cache and terrain Tilemap bounds. That is a source-side scene/map effect, distinct from stepping or resetting water; it does not contradict the narrower documented simulation/gameplay claim, but the window is not mutation-free across all editor/scene state.

## Coverage and verification

Owned diff, reviewed fully: [Editor.meta](../../../Dev_Scripts/Editor.meta), [FloodImpactValidationWindow.cs](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs), [FloodImpactValidationWindow.cs.meta](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs.meta). Commit list matches the assigned seven commits.

External contract reads: F1 [FloodImpactController.cs](../../../Scripts/Flood/FloodImpactController.cs#L184) returns cached per-zone results; W1 [WaterController.cs](../../../WaterSystemRefactor/Scripts/WaterController.cs#L236) exposes depth reads; Z2 owns the zone-index/conversion behavior cited above. F1 evacuation-refresh ownership and modern-versus-legacy water authority remain unresolved and are not adjudicated here.

Static source review only; no tests or Unity runtime were run. Advisory Editor checks: compare cold and warm zone-index behavior/bounds; test matching and mismatched thresholds, missing or uninitialized references/results, and snapshots after water step/reset. Also inspect comparison output when any sampled depth is invalid.


