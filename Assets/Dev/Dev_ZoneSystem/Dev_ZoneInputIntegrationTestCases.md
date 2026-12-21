# Zone hover and map input integration test cases

The input controller supplies the current screen position and determines when map input is available. The Zone System uses that position and the current camera to resolve the hovered zone and update its hover outline. These are proposed Play Mode cases for the integration. The existing zone hover controller still reads the pointer directly.

## Setup

Use the real map input controller and its action asset, a simulated mouse and keyboard, and a camera looking at a map with two adjacent zones (A and B) and unzoned space. Start in Gameplay with the hover outline enabled. Advance the scene through the camera and hover updates before checking the displayed outlines.

| Case | Action | Expected result |
| --- | --- | --- |
| Stationary pointer at startup | Set the pointer over A before enabling map input. Advance one frame without moving it. | A is highlighted on the first eligible hover update. |
| Move within one zone | Move between two tiles in A over successive frames. | A stays highlighted and its outline is reused. |
| Cross a zone boundary | Move from A to B and advance a frame. | B is highlighted and A's hover outline is cleared. |
| Several moves in one frame | Queue movement from A through B and back to A before the next hover update. | The displayed highlight follows the final pointer position. Hover resolves at most once that frame. |
| Move off a zone | Move from A into unzoned space, then back. | The hover outline clears, then A is highlighted again. |
| Camera moves under a stationary pointer | Leave the pointer over A, then pan until B is under the same screen coordinates. Repeat with zoom around an off-center pointer. | Hover follows the zone under the pointer using the updated camera. |
| Hover is suppressed | Move the pointer over UI that blocks map interaction, then back to B. | The hover outline clears over the UI and reappears over B. |
| Pause and resume | Pause while A is highlighted, move to B, then resume without moving again. | The hover outline clears on pause and shows B on the first eligible update after resuming. |
| Scenario ends | End the scenario while a zone is highlighted, then start another scenario under the same pointer. | The outgoing outline clears and hover resolves against the new map when it is ready. |
