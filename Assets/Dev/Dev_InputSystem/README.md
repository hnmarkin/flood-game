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
| `PrimaryPressed`, `PrimaryReleasedOrCanceled` | Left mouse button | Button lifecycle |
| `SecondaryPressed` | Right mouse button or Escape | Secondary/cancel request |
| `PanChanged` | WASD or arrow keys | Direction; zero when released |
| `Zoomed` | Vertical mouse scroll | Net signed scroll delta per Input System update |

Use `TryGetPointerPosition(out position)` when handling a button press to read
the screen position even when the pointer has been stationary since enabling.
Bind subscribers while active and detach them on disable. Reset held actions
and gestures when map input shuts off. The adapter suppresses notifications
during shutdown, including cancellation callbacks. The `KeyboardMouse` scheme
describes the default bindings. Additional bindings and schemes can use the
same semantic actions.

The future Tool subsystem owns tool registration and activation. It observes
`OnToolStateChanged`, reads `GetToolState()` and `GetActiveToolId()`, and routes map
input to the single active tool. Game State clears active-tool identity before
publishing the associated Pause, scenario-exit, or Phase event. UI continues to
handle its own input. Consumers own UI hit testing, camera conversion, and map
gesture interpretation.
