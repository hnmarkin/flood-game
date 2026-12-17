# PR24 B2 Standards Review

[Review plan](review-plan.md) | [Wave 2 checkpoint](wave2-checkpoint.md) | [Counterpart report](B2-spec.md)

**Pin and coverage.** HEAD verified as b4cebc30f4bae389a7086cbe8161d0a0ced05e9b; reviewed the exact three-dot scoped diff from d2956f773a717cbafa03419472bd094e6c617ea3...HEAD and all current contents of the three owned .cs files and paired .meta files. The seven commits match the handoff. Also read B2's BarrierSystem.md and relevant excerpts from guidelines.md, Assets/README.md, architecture.md, and UIArchitectureReference.md. A recursive search incidentally surfaced matching lines/path names from BarrierController.cs, BarrierPlacementState.cs, and BarrierPlacementStateTests.cs (B1 controller/state/test area); those files were not inspected in full and are excluded from findings.

## Hard documented breaches

- All three scripts and their paired metadata are named without the required Dev_ prefix, contrary to Assets/README.md:15 (example at 18): BarrierPhysicsAdapter.cs[.meta], BarrierPlacementInput.cs[.meta], BarrierVisuals.cs[.meta]. Rename source and matching Unity metadata together.
- BarrierPlacementInput uses legacy Input.GetKeyDown, Input.GetMouseButtonDown, and Input.mousePosition (BarrierPlacementInput.cs:10-11,36), contrary to architecture.md:225-227 requiring the New Input System.

  **Call path:** `BarrierController.Update()` first checks whether placement mode is active; only then does it poll the `BarrierPlacementInput` component for Escape/click state and hovered-zone data. `BarrierPlacementInput` implements those reads with the legacy static `UnityEngine.Input` API (`GetKeyDown`, `GetMouseButtonDown`, `mousePosition`). The controller therefore owns the update/request flow, while the input helper is the point where the documented New Input System rule is violated. This finding is about the API used to sample input, not a claim that the placement behavior currently fails.

## No-finding paths and advisory

Owned files contain no event subscriptions/lambdas; the adapter uses controller APIs rather than internal trackers and validates/builds all requests before TrySetBarrierX/Y writes (BarrierPhysicsAdapter.cs:54-61,131-210). No impure GetX method or gameplay/UI mixing in a controller was found. BarrierVisuals is the separate tile-visualization component, with no forecast logic (consistent with UIArchitectureReference.md:355,362-369).

**Possible Duplicated Code (judgment only):** DrawZoneBoundaryPreview and PaintCommittedZoneOutline repeat boundary lookup, normalized-cell iteration, tile setting, and refresh (BarrierVisuals.cs:49-61,71-83); distinct maps/tints may justify keeping both.

**Contracts / pending edges.** Per task handoff, ZoneController owns normalized boundary/cell conversion; WaterController owns absolute-cell writes, rejection, no rollback, and reset behavior; B1 owns mode gating and legacy-state commit. Partial registration and no barrier reapplication after reset are documented limitations (BarrierSystem.md:34-37), not new standards findings. The coordinator separately inspected B1's commit/state/event order and the WaterController reset path; this review remains scoped to B2 adapter/input/visual coverage.

**Verification.** Confirmed pin, commit list, scoped diff, source/meta, and guidance excerpts. No tests or Unity runs performed as instructed.
