# C2 Standards review

[Plan](review-plan.md) · [Wave 3](wave3-checkpoint.md) · [Spec](C2-spec.md)

Scope: [CommunicationController.cs](../../../Dev_CommunicationSystem/CommunicationController.cs#L1), [script metadata](../../../Dev_CommunicationSystem/CommunicationController.cs.meta#L1), [folder metadata](../../../Dev_CommunicationSystem.meta#L1). HEAD is `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; pinned `d2956f7...b4cebc3` diff is nonempty: three added files, 577 lines. Metadata retains script GUID `98e604977a2f4ef5ac4190852d01e7fa`.

**Rule finding — P2: public queries permit mutation outside the gateway.** [DTO fields:41–46](../../../Dev_CommunicationSystem/CommunicationController.cs#L41), [property:95](../../../Dev_CommunicationSystem/CommunicationController.cs#L95), and [queries:185–192](../../../Dev_CommunicationSystem/CommunicationController.cs#L185) expose mutable live objects; the all-towers collection is also the backing `List`. A consumer can set `isActive` without Pending transitions/events, change `tileCell` without updating lookup, or cast/clear the list. This violates [Controller rules 3/10](../../guidelines.md#controller-script-rules). Return immutable views/snapshots and retain writes behind validated controller operations. [C5:88–90](../../Records/CommunicationSystem_StageC5_FinalArchitectureAndRetirement.md#L88) preserves aliasing; compatibility does not establish standards compliance.

**Coordinator-confirmed rule conflict:** [asset discovery:544–556](../../../Dev_CommunicationSystem/CommunicationController.cs#L544) selects the first loaded TileMapData through Resources. [Controller rule 13](../../guidelines.md#controller-script-rules) excludes asset lookup from gameplay controllers; this controller's stated purpose does not grant that exception. Map selection under multiple loaded assets remains unverified.

**Smells:** no separate actionable finding across the supplied baseline. Required controller delegates are justified gateways, not removable Middle Men. Settings/context already bundle recurring arguments.

Contract: internal State owns towers/cells/statuses; queries do not generate, active queries copy the list but share DTOs, status snapshots copy entries. Successful initialization resets statuses; failed generation preserves statuses/mode while clearing towers. Nonblank unknown GEOIDs may become Warned. Activation commits active/Pending before synchronous activation event, then opens panel; repeats reopen without event. Warning events follow changes and suppress repeats. Mode setters publish even unchanged and can enable before readiness; generation can finish with zero towers. These match narrowly checked [C4 API claims](../../Records/CommunicationSystem_StageC4_PublicControllerMigration.md#L164) and C5 preservation claims, not independent acceptance.

External owners: C3 panel retains tower objects; U2 Actions consumes mode; U3 resources reacts to activation/warning; A1 advisor owns messages; A2 summary reads live counts/statuses. Narrow caller reads establish these edges only.

Advisory tests: mutation isolation; callbacks observing committed state; reentrant regeneration before panel opening; failed/zero-tower regeneration; repeated mode writes; disable during startup then re-enable. Startup cancellation has no restart; zone resolution occurs once; regeneration can retain stale presentation targets. Product acceptance remains unresolved.

Verification: static diff/source/metadata and targeted caller/record inspection only. Compilation, tests and Unity runtime were not run; historical execution claims were not reproduced.

### Why the public-query finding is actionable

`CommunicationTowerData` is a class with public writable fields, including `isActive` and `tileCell`. `CommunicationTowers` and `GetAllTowers()` are typed as `IReadOnlyList`, but both return the same backing `List` held by `CommunicationState`. A caller can cast that runtime object back to `List<CommunicationTowerData>` and clear it; even without a cast, it can mutate a returned tower object. For example, assigning `tower.isActive = true` does not run the controller's activation method, so Pending status changes and `OnTowerActivated` are skipped. Assigning `tileCell` does not rebuild the state's cell-to-tower dictionary. The issue is that the controller's public query surface exposes references that let callers bypass its write path; no such mutation by a current consumer was demonstrated.

### Why the asset lookup finding is separate

If the serialized `tileMapData` reference is absent, the controller's fallback calls `FindTileMapDataAsset()`. That method uses `Resources.FindObjectsOfTypeAll<TileMapData>()` and returns the first candidate with usable dimensions. The controller then uses that asset to constrain placement/search. With multiple loaded maps, the first result may not be the intended scenario map; the source does not establish that this happens in current scenes. The standards conflict is the lookup's location in the gameplay controller, while wrong-map selection remains an unverified risk.
