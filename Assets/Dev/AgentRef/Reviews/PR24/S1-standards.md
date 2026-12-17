# PR24 S1 Standards Review

[Review plan](review-plan.md) | [Wave 2 checkpoint](wave2-checkpoint.md) | [Counterpart report](S1-spec.md)

**Scope:** Pinned `d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; HEAD matches. Reviewed the complete scoped diff and source for [ShelterCandidateResolver](../../../Dev_Shelter/Scripts/ShelterCandidateResolver.cs), [ShelterTypeDefinition](../../../Dev_Shelter/Scripts/ShelterTypeDefinition.cs), [ShelterTypes](../../../Dev_Shelter/Scripts/ShelterTypes.cs), plus narrow [ShelterController](../../../Dev_Shelter/Scripts/ShelterController.cs) caller excerpts.

## Hard findings

**Coordinate finding in execution order:** `ShelterController.RefreshShelterCandidates()` builds the resolver context and asks the resolver to refresh candidates. During candidate evaluation, normalized zone tiles are converted to cells for legacy map lookups through `ZoneController.NormalizedTileToCell()` (`TryGetRowColumn`, resolver:772-780). In the reverse direction, `TryCellToNormalizedTile()` takes a cell from the placement tilemap and subtracts that tilemap’s `cellBounds.xMin/yMin` (resolver:783-792). That bypasses the documented `ZoneController.CellToNormalizedTile()` conversion owner. If the placement tilemap and zone terrain use different origins, the derived normalized coordinate can refer to a different tile; source inspection does not establish whether the configured maps actually differ, so this remains an ownership breach with runtime alignment unverified.

1. **Dev filename rule —** [Assets/README.md:14–15](../../../../README.md#L14) requires every Dev filename to start with `Dev_`. All three added scripts and their three sibling `.meta` files omit it. Prefix each script/meta pair consistently, preserving its GUID.
2. **Coordinate ownership (P1; runtime alignment unverified) —** Controller Script Rule 3 ([guidelines.md:53](../../guidelines.md#L53)) and [ZoneSystem.md:8–10](../../../Dev_ZoneSystem/ZoneSystem.md#L8) make [ZoneController](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) the public gateway and owner of coordinate conversion. [ShelterCandidateResolver.cs:783–792](../../../Dev_Shelter/Scripts/ShelterCandidateResolver.cs#L783) derives normalized coordinates from `PlacementTilemap.cellBounds` instead of `ZoneController.CellToNormalizedTile` ([ZoneController.cs:199–203](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs#L199)). Runtime alignment between `TargetTilemap` and terrain bounds remains unverified; this ownership concern does not establish a gameplay failure.

## Smell judgments

Reviewed all 12 checks. **Advisories:** Duplicated Code / Repeated Switches: category labels recur in `IsSupportFeatureTile` (678–688) and `GetCategorySuitabilityScore` (718–740), but the predicates and scoring are distinct; possible drift, not a finding. Speculative Generality: `ZoneContext.worldCenter/hasWorldCenter` are set at 211 and never read; the `TryGetZoneCenterWorld` work at 744–770 only fills them. Remove or use them. **No actionable smell found** for Mysterious Name, Feature Envy, Data Clumps, Primitive Obsession, Shotgun Surgery, Divergent Change, Message Chains, Middle Man, or Refused Bequest. Context/data groupings are purposeful; resolver owns substantive candidate logic; no subclassing.

## Ownership and coverage

[ShelterController](../../../Dev_Shelter/Scripts/ShelterController.cs) is the external Shelter gateway and calls candidate refresh (110–145); [ShelterPresentation](../../../Dev_Shelter/Scripts/ShelterPresentation.cs) owns drawing. [ShelterCandidateResolver](../../../Dev_Shelter/Scripts/ShelterCandidateResolver.cs) owns grouping/scoring/selection. [ZoneController](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) owns zone queries and cell conversion; [ZoneBaselineRiskController](../../../Scripts/Zones/ZoneBaselineRiskController.cs) owns static baseline reads. Legacy `TileMapData/JsonMapLoader` use matches W1/Z4; no Modern MapDef path or event subscriptions found in owned files.

**Verification:** Confirmed HEAD and scoped three-dot diff; read all owned source/meta and narrow caller excerpts; searched GUID references and usages. No Unity/editor or test run, as instructed. **Pending:** apply the two hard fixes and validate coordinate origins in Unity; S1 acceptance remains unknown per Z4 prerequisite.

