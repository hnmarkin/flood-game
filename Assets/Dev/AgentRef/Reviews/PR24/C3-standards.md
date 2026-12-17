# C3 Standards review

[Plan](review-plan.md) · [Wave 3](wave3-checkpoint.md) · [Spec](C3-spec.md)

Scope (each source and metadata assessed):

- [Assets/Dev/Dev_CommunicationSystem/CommunicationInputController.cs](../../../Dev_CommunicationSystem/CommunicationInputController.cs#L1), [.cs.meta](../../../Dev_CommunicationSystem/CommunicationInputController.cs.meta#L1).
- [Assets/Dev/Dev_CommunicationSystem/CommunicationPanelController.cs](../../../Dev_CommunicationSystem/CommunicationPanelController.cs#L1), [.cs.meta](../../../Dev_CommunicationSystem/CommunicationPanelController.cs.meta#L1).
- [Assets/Dev/Dev_CommunicationSystem/CommunicationPresentation.cs](../../../Dev_CommunicationSystem/CommunicationPresentation.cs#L1), [.cs.meta](../../../Dev_CommunicationSystem/CommunicationPresentation.cs.meta#L1).
- [Assets/Dev/Dev_CommunicationSystem/CommunicationTowerVisuals.cs](../../../Dev_CommunicationSystem/CommunicationTowerVisuals.cs#L1), [.cs.meta](../../../Dev_CommunicationSystem/CommunicationTowerVisuals.cs.meta#L1).

HEAD matches `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`. Pinned `d2956f7...b4cebc3` diff is nonempty: eight added paths, 1,346 lines.

**Documented rules:**

**How the input path runs:** `CommunicationController.Update()` calls its private `UpdateHoveredTower()` ([controller:117,447–454](../../../Dev_CommunicationSystem/CommunicationController.cs#L447)). That method asks `CommunicationInputController.SamplePointer()` for the current pointer: it reads `Input.mousePosition`, projects that screen point through `Camera.ScreenToWorldPoint`, converts the result with `Tilemap.WorldToCell`, then asks `CommunicationState.TryGetTowerAtCell()` which tower, if any, occupies that cell. The controller passes that result to presentation to update hover visuals/tooltips. Only after that presentation call does `HandleTowerClick()` call `IsTowerClickRequested()` and poll `Input.GetMouseButtonDown(0)`; a click activates only when a tower is currently hovered. Thus the legacy APIs are in the new input helper, while ordering and activation remain coordinated by the public controller.

- **P2 — legacy input:** [input:22–45](../../../Dev_CommunicationSystem/CommunicationInputController.cs#L22) uses `Input.mousePosition`/`Input.GetMouseButtonDown(0)`, contrary to [architecture:227](../../../../Game/Core/Architecture/architecture.md#L227): “We are using the New Input System”. Migration must retain hover-before-click ordering. [C3 record:81](../../Records/CommunicationSystem_StageC3_VisualInputPresentationExtraction.md#L81) explicitly preserves this legacy behavior; parity does not waive the rule.
- **P3 — disposable naming:** all four source filenames omit `Dev_`, required by [Assets/README.md:15](../../../../README.md#L15). Their folder prefix does not satisfy the filename requirement. Coordinate any rename with type/serialized identity owners.

**Smell judgments:** no additional actionable finding across the supplied baseline. Settings, Context and ZoneTabBinding bundle related data. Controller delegation is the required gateway; presentation formatting does not justify moving UI into gameplay state. Separate document discovery policies do not establish harmful duplication.

Contract: input resolves a cell through authoritative state; visuals own GameObjects/renderers only; presentation owns hover and the CommunicationZones outline channel. Panel owns selection/display and delegates warning writes to CommunicationController. [Stored tab delegates:620–630](../../../Dev_CommunicationSystem/CommunicationPanelController.cs#L620) and [disable cleanup:116–131](../../../Dev_CommunicationSystem/CommunicationPanelController.cs#L116) satisfy normal subscription cleanup.

Advisory seams: UI pointer blocking; root replacement while bound; public ShowForTower after disable; regeneration retaining old tower/selection references; synchronous event reentry before panel opening; same-target outline recovery; shared-tooltip ownership. [Private GetPopulationForZone:777–787](../../../Dev_CommunicationSystem/CommunicationPanelController.cs#L777) initializes risk; consider separating readiness from display reads, but public gameplay gateway rule 8 applicability is uncertain here.

External owners remain U2 Actions mode exclusion, U4 tooltip host arbitration, A2 summary snapshots, S2 shelter queries and E2 evacuation queries; these edges are not acceptance claims. U1 routing does not automatically govern this independent panel.

Verification: static source/diff/metadata and narrow controller/caller inspection only. No compilation, tests or Unity runtime; historical managed execution was not reproduced. Native hit tests, remounts and stale-target behavior remain unresolved.
