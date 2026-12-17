# Z3 Standards
[Review plan](review-plan.md) | [Wave 1 checkpoint](wave1-checkpoint.md) | [Counterpart report](Z3-spec.md)

Reviewed base `d2956f773a717cbafa03419472bd094e6c617ea3` to HEAD `b4cebc30f4bae389a7086cbe8161d0a0ced05e9b`; commits supplied: `b4cebc3`, `b905838`, `4780006`, `bf289f7`, `e388ac8`, `4eefb6a`, `6562749`. Standards only.

## Findings

1. **Hard standard, P2 — legacy input API.** [ZoneHoverInputController.cs:53](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs#L53) reads `Input.mousePosition`. [Assets/Game/Core/Architecture/architecture.md:227](../../../../Game/Core/Architecture/architecture.md#L227) requires: “We are using the New Input System, not the legacy InputManager.” Route pointer position through the New Input System. This is a documented policy conflict; no runtime exception or project input configuration is inferred.
2. **Hard standard, P3 — missing disposable filename prefixes.** All five added script filenames listed below omit `Dev_`. [Assets/README.md:14–15](../../../../README.md#L14) requires all Dev files to be explicitly disposable and says “Prefix filenames with `Dev_`.” Align filenames and their metadata together, preserving GUIDs and Unity component bindings. The feature-folder prefix does not satisfy the stated filename rule.
3. **Judgment, possible Mysterious Name.** [ZoneOutlineRenderer.cs:265–281](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs#L265), `CreateMaterialInstance`, returns either the assigned shared material or one cached fallback. Rename to `GetLineMaterial` to communicate reuse and reduce ownership ambiguity; this is advisory, not an observed cleanup defect.

## Assessment and limits

Source inspection supports the separation of prepared-segment rendering, hover input, and visibility policy. Pools retain channel masks independently of transient suppression; replacement retires surplus slots; clear resets active counts. Disposal is idempotent and destroys generated lines/fallback material, retaining assigned assets. Hover caches commit after successful submissions and invalidate on clear; policy cleanup releases its remembered controller.

Accepted W1/Z1/Z2 contracts constrain this assessment: controller lifetime/readiness, normalized zone edges, absolute tile cells, fixed-map sessions, and temporarily mutable tile sets. No additional hard separation or lifecycle violation is established. Requested masks and barrier suppression intentionally remain distinct.

Actual verification: one scoped diff/source review; no build, harness, Editor, import, Play Mode, or scene verification. Advisory native cases include enable/disable/destroy ordering, missing/restored references, all barrier flag combinations, replacement while hidden, line-pool reuse, and deferred material destruction. **Native P0: Pending.** Existing reports' test claims are not evidence for this assessment.

## Exact coverage appendix

Owned added rows, all inspected (paths relative to repository root):

| Path | Rows |
| --- | --- |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs) | 1–334 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineRenderer.cs.meta) | 1–2 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs) | 1–108 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneHoverInputController.cs.meta) | 1–11 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs) | 1–119 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneOutlineVisibilityController.cs.meta) | 1–11 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs) | 1–13 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/TileOutlineRequest.cs.meta) | 1–11 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs) | 1–13 |
| [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs.meta](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneRiskOutlineRequest.cs.meta) | 1–11 |

Secondary source coverage:

- [Assets/Dev/Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs](../../../Dev_ZoneSystem/Scripts/ZoneSystem/ZoneController.cs) (owner Z2): outline-related declarations/call-site search, then lines 245–367 and 410–495 for gateway validation, non-null replacement lists, visibility/cache ownership and teardown. Prerequisite startup behavior accepted as supplied.
- [Assets/Dev/Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs](../../../Dev_BarrierSystem/Scripts/BarrierSystem/BarrierController.cs) (owner B1): declaration line 8 and `IsZoneBoundaryModeActive` line 82 only, to verify the policy reads a controller gateway.
- Standards/context: root [AGENTS.md](../../../../../AGENTS.md); [Assets/Dev/AgentRef/guidelines.md](../../guidelines.md); [Assets/README.md](../../../../README.md); [Assets/Game/Core/Architecture/architecture.md](../../../../Game/Core/Architecture/architecture.md); [Assets/Dev/AgentRef/UIArchitectureReference.md](../../UIArchitectureReference.md); [Assets/Dev/Dev_ZoneSystem/ZoneSystem.md](../../../Dev_ZoneSystem/ZoneSystem.md).
- [Assets/Dev/AgentRef/Records/ZoneSystem_Stage5FG_LegacyOutlineRetirement.md](../../Records/ZoneSystem_Stage5FG_LegacyOutlineRetirement.md): evidence restricted to ownership paragraph line 22 and preserved configuration table lines 44–48. Adjacent record sections surfaced incidentally in a context search and were excluded from evaluation.
- [.agents/skills/code-review/SKILL.md](../../../../../../.agents/skills/code-review/SKILL.md): Standards rules and all twelve smell definitions. No full PR, plan, inventory, model-test review, other-axis report or commit-history inspection.

All twelve smell checks: Mysterious Name advisory above; Duplicated Code, Feature Envy, Data Clumps, Primitive Obsession, Repeated Switches, Shotgun Surgery, Divergent Change, Speculative Generality, Message Chains and Refused Bequest: no actionable finding established. Middle Man: controller gateway delegation explicitly required by guidelines, suppressed. Routine Unity navigation/inheritance and accepted GEOID/mutable-set compatibility do not establish additional smells. Tool-enforced concerns excluded.

Contract for U1/tool-system reviewers: use `ZoneController` setters/clear/visibility; do not borrow renderer/pools or discover gameplay from rendering. Hover is transient; persistent channels retain independent requested masks and cached counts across suppression. Unknown single GEOID preserves; ready empty batch clears; unavailable readiness preserves. Tile requests contain absolute cells. Caller/native integration remains with its owner; no caller outside the two secondary owners was opened.
