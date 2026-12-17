# Z1 Standards review

[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z1-spec.md)

HEAD verified as `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; base resolves to `d2956f773a717cbafa03419472bd094e6c617ea3`. Eight owned additions, 436 lines, reviewed in one focused source pass. Owned working-tree paths were clean.

**Documented-standard finding (low; non-runtime):** the four added C# filenames omit `Dev_`: [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs:6](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs#L6), [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs:4](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs#L4), [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs:16](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs#L16), and [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs:5](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs#L5). [Assets/README.md:14–18](../../../../README.md#L14) explicitly requires disposable Dev files to use that filename prefix; the [Assets/Dev/Dev_ZoneSystem](../../../Dev_ZoneSystem) directory does not satisfy its literal filename rule. Apply the prefix with matching Unity metadata, or document an exception. General Practices rule 5's concise script examples create documentation tension. No controller filename violation or gameplay failure is inferred.

No other actionable documented breach or baseline smell found. All twelve supplied smells were considered as heuristics, with repo overrides applied. Controller delegation is required, and legacy mutable HashSet exposure is explicitly documented by [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md); neither is a finding here. Helpers do not call upward into the controller. Geometry performs no rendering, barrier placement, or water mutation.

**Contract inspected:** readiness checks require payload, nonempty cell mapping, and GEOID grid. Index rebuilding clears owned dictionaries, subtracts terrain-cell origin, clips to legacy square N, and builds forward/reverse lookup. Four-neighbor boundaries exclude shared sides; edge equality/hash/order consistently use orientation plus grid line; exterior classification checks the neighboring tile against map size. Legacy coordinates derive `GridLine + (1,1)`.

Accepted upstream context, not independently reverified here: loader R100 move, Awake order 100, painting `(c, rows-1-r)`, N=min(rows,cols), fixed-map session, and modern WaterController's separate MapDef. P0/W1 source coverage is accepted.

**Verification:** source/diff/metadata inspection only. No tests, scenes, or inventory writes. Native baseline remains **Pending**. Advisory deterministic tests should compare reversed insertion orders and cover holes, disconnected/diagonal zones, every exterior side, and offset-origin/square-crop indexing; existing four tests are narrower. Runtime gateway readiness/lifecycle remains with Z2; barrier integration and native +1 behavior remain with B1/B2. These edges are **Pending**, not demonstrated failures.

## Coverage appendix

Owned rows, all added and fully inspected:

| Path | Coverage |
| --- | --- |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs) | Lines 1–159; readiness, rebuilding, normalization, ownership, lookups |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs.meta) | Lines 1–2; format/GUID |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs) | Lines 1–116; topology, dedupe, sorting, exterior |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs.meta) | Lines 1–2; format/GUID |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs) | Lines 1–79; identity, ordering, legacy conversion |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs.meta) | Lines 1–2; format/GUID |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs) | Lines 1–74; all four existing test definitions, read only |
| [Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs.meta](../../../Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs.meta) | Lines 1–2; format/GUID |

Secondary coverage:

- [AGENTS.md](../../../../../AGENTS.md), [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md), [Assets/README.md](../../../../README.md), [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md): full required standards reads, no writes.
- [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md): full module entry read; gateway, helper responsibilities, temporary mutable compatibility.
- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs): targeted symbol/call-site search only (index ownership/readiness/build/access and geometry calls); owner **Z2**, caller not reviewed.
- [Assets/Dev/Dev_ZoneSystem/AutomatedTesting](../../../Dev_ZoneSystem/AutomatedTesting): filename listing only to establish available tests; no test execution or writes.
- [C:/Users/hmark/.agents/skills/code-review/SKILL.md](../../../../../../.agents/skills/code-review/SKILL.md): review procedure and smell baseline read.
- **B1/B2**: integration owners named from supplied contract; no barrier-source expansion or review.

Scoped command:

```text
git diff d2956f773a717cbafa03419472bd094e6c617ea3...b4cebc30f4bae389a7086cbe8161d0a0ced05e9b -- Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneIndex.cs.meta Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneGeometry.cs.meta Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneBoundaryEdge.cs.meta Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs Assets/Dev/Dev_ZoneSystem/AutomatedTesting/EditMode/Editor/ZoneGeometryTests.cs.meta
```

Supplied commits: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`.
