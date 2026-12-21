# Dev Tool System

Construct one `Dev_ToolController` with the Game State used by the map input
source, a fixed state-to-handler dictionary, and a screen-space hit test for
blocking UI. Enable both controllers while the map is available and dispose of
both when the owner shuts down. UI requests a state through `TryActivate` and
can display the returned refusal reason. `Normal` has no tool handler.

Prepare feature data before activation so `CanEnter` can check readiness without
changing it. A successful transition exits the old handler before entering the
new one. A handler clears its held gesture, selection, and preview on exit. A
pointer notification with no position means the pointer is unavailable for map
hover. A handler can return `GestureCanceled` in response to `CancelGesture`
or return `Completed` to request a return to Normal.

The automated Shelter fixture refreshes candidates, wires the Shelter
adapter, and drives the real Dev action asset. It runs in Play Mode through
`Dev_ShelterToolPlayModeTests` in the EditMode runner so the test can directly
configure Shelter's existing components.
