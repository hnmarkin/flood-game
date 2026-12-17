# A2 — Spec review

[Plan](review-plan.md) · [Wave 5 checkpoint](wave5-checkpoint.md) · [Standards counterpart](A2-standards.md)

## Result

**No confirmed Spec mismatch.** The only supplied behavior claim says this builder creates compact event-driven snapshots from shelter, risk, flood-impact, evacuation, and communication controllers; uses read-only helper APIs; hooks risk-inspection and barrier-complete events; and preserves stable friendly IDs alongside original IDs ([record](../../Records/2026-08-31-game-state-summary-builder.md#L3)). No independent acceptance spec was supplied.

The public summary contains game, risk, flood impact, shelters, evacuation, and communication sections ([builder](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L115)). It reads controller getters and subscribes to the stated events ([reads](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L271), [event hooks](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L155)). Display IDs are paired with original ID fields in the summary ([route fields](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L443)); the shared formatter reuses mappings for the loaded process ([formatter](../../../Scripts/Main_UI/UI_Flow_Controllers/Dev_UIIntroOutro/Utilities/DemoDisplayIdFormatter.cs#L9)).

**External reads and owners:** [ShelterController](../../../Dev_Shelter/Scripts/ShelterController.cs#L361) (S2), [ZoneBaselineRiskController](../../../Scripts/Zones/ZoneBaselineRiskController.cs#L291) (Z4), [FloodImpactController](../../../Scripts/Flood/FloodImpactController.cs#L159) (F1), [EvacuationController](../../../Dev_EvacuationSystem/EvacuationController.cs#L103) (E2), and [CommunicationController](../../../Dev_CommunicationSystem/CommunicationController.cs#L185) (C2). Event-only dependencies: [HighRiskManager](../../../Scripts/Zones/HighRiskManager.cs#L10) and [BarrierController](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs#L10). ID formatting uses the utility linked above. These are dependency assignments, not reviews of those packets.

## Advisory cases

- `OnEnable` subscribes without building an initial snapshot; a caller must invoke `BuildSummary` or `RefreshSummary` before any event ([lifecycle/API](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L65)). The record does not promise an initial snapshot.
- Evacuation callbacks synchronously rebuild the summary ([callbacks](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L617)), which reads cached Z4/F1 results ([risk](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L278), [impact](../../../Scripts/GameStateSummary/GameStateSummaryBuilder.cs#L333)). A repository search found no caller of their evacuation-adjusted refresh methods. Whether those caches must refresh after route changes remains unassigned; the supplied claim does not define that contract. Once assigned, cover route select/deselect with active risk and flood data.
- Friendly-ID stability is established for repeated lookups during one loaded process, but cross-session or order-independent stability is unspecified by the record.

**Static verification:** confirmed `HEAD` is `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; inspected the specified two-path diff, builder, record, direct APIs, formatter, and refresh-call search. Runtime not run; no tests run.
