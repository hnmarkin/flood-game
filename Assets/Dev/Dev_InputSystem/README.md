# Dev Map Input

The application owner constructs one `Dev_MapInputController` with
`Dev_MapInputActions.inputactions` and the same persistent `IDevGameState` used by
the scenario. Call `Enable()` when the owner becomes active, `Disable()` when it
becomes inactive, and `Dispose()` when it is finished. The controller owns a
runtime copy of the action asset and listens for Game Flow and Phase changes
while enabled. It accepts input during Gameplay in Preparation or Crisis, and
stops when Game State signals that the scenario is ending.
See the [Game State lifecycle contract](../Dev_GameState/README.md).

| Event | Default binding | Value |
| --- | --- | --- |
| `PointerPositionChanged` | Mouse position | Screen coordinates in pixels |
| `PrimaryPressed`, `PrimaryReleased`, `PrimaryCanceled` | Left mouse button | Button lifecycle |
| `SecondaryPressed` | Right mouse button | Secondary tool input |
| `EscapePressed` | Escape | Tool gesture cancellation or deselection |
| `PanChanged` | WASD or arrow keys | Direction; zero when released |
| `EdgePanChanged` | Pointer near a configured viewport edge | Normalized direction; zero on leaving the edge |
| `Zoomed` | Vertical mouse scroll | Net signed scroll delta per Input System update |

Use `TryGetPointerPosition(out position)` when handling a button press to read
the screen position even when the pointer has been stationary since enabling.
Bind subscribers while active and detach them on disable. Reset held actions
and gestures when map input shuts off. The adapter suppresses notifications
during shutdown, including cancellation callbacks. The `KeyboardMouse` scheme
describes the default bindings. Additional bindings and schemes can use the
same semantic actions.

Use one [Dev Tool Controller](../Dev_ToolSystem/Dev_ToolSystem.md) per map to activate
tools and deliver their gestures. It observes the same Game State and subscribes to
this input source. `Disabled` signals when the owner disables the source and pending
input has been cleared. Camera consumers can independently subscribe to the pan and zoom
events and apply their existing UI gates. See the [input reference](Dev_Input.md)
for controls by context.

## Mouse edge scrolling

To enable detection, pass a viewport provider such as `() => mapCamera.pixelRect`
to the controller constructor. The default edge width is 24 pixels. A pointer
inside that strip requests pan toward the edge at full strength. Corners request
a normalized diagonal. The strips shrink for viewports smaller than twice the
configured width.

The controller checks the pointer and viewport after each Input System update
and raises `EdgePanChanged` when the direction changes. A stationary pointer
keeps its direction without repeated events. Use `GetEdgePanDirection()` for
continuous movement in a camera update. It returns zero when map input is
unavailable. Listeners that cache the event value must clear it on shutdown,
when the controller suppresses events.

Camera movement, bounds, UI hit testing, and combining edge pan with keyboard
pan belong to the eventual camera consumer.
