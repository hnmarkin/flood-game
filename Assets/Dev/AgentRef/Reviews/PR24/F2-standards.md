# F2 — Standards

[Plan](review-plan.md) · [Wave checkpoint](wave5-checkpoint.md) · [Spec](F2-spec.md)

**Pinned review:** `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; checked `HEAD` equals the pinned head. Commits: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`.

**Owned coverage:** [Editor.meta](../../../Dev_Scripts/Editor.meta), [FloodImpactValidationWindow.cs](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs), and [FloodImpactValidationWindow.cs.meta](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs.meta). No other changed paths were reviewed for this axis.

## Documented standards

- **Low; documented naming breach.** The new [FloodImpactValidationWindow.cs:8](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L8) lives under `Assets/Dev` without the required `Dev_` prefix. [Assets/README.md:14–15](../../../../README.md#L14) requires every Dev filename to identify it as disposable. Rename the script and its Unity `.meta` sidecar together with the `Dev_` prefix. Its `Editor/` placement satisfies the editor-only placement rule at [Assets/README.md:50](../../../../README.md#L50).

## Conditional external behavior and limits

- **Z2 read boundary (not an F2 Standards finding):** [F2 OnEnable](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L38) calls `RefreshZoneOptions`, which calls `ZoneController.GetAllZoneTiles` ([F2:336](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L336)). The current [Z2 getter](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L152) calls [EnsureZoneIndexReadyForExternalUse](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L103); when the index is cold this calls [RebuildZoneIndex](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L111) and [ZoneIndex.TryBuild](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L47), which compresses Tilemap bounds at [ZoneIndex.cs:91](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L91) and builds its cache. This can initialize zone data when the window opens or refreshes. It does not start, reset, or step the water simulation: F2 reads [WaterController initialization/depth](../../../WaterSystemRefactor/Scripts/WaterController.cs#L56) and does not call its mutation APIs. If “read-only” includes zone-index setup, F2 should avoid lazy queries until `ZoneController.IsInitialized` or Z2 should expose a non-initializing query. The getter side effect is owned by Z2 (with index construction in Z1), not attributed here as an F2 rule breach.
- **Map/freshness limits:** F2's [coordinate check](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L470) uses `TileMapData.N`; that matches the zone index's normalized grid size, but does not establish modern map authority. The F1 handoff leaves modern map authority and evacuation freshness unverified. F2 reads F1's cached result through [TryGetFloodImpactResult](../../../Scripts/Flood/FloodImpactController.cs#L184), so it cannot establish those upstream facts. This report does not assess F1 behavior.

## Fowler smell judgement

- **Possible Repeated Switches (advisory):** [GetStatusColor and FormatStatus](../../../Dev_Scripts/Editor/FloodImpactValidationWindow.cs#L696) both switch on `CheckStatus`. Adding a status requires keeping both mappings aligned; if the status set grows, centralize the display metadata or mapping. This is a judgement call, not a repo-rule breach.

## Verification

Static review of the pinned scoped diff and current sources only. No Unity Editor, compile, Play Mode, or tests were run; native/runtime behavior remains unverified.
