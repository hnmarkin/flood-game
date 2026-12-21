# Flood Game input reference

Controls depend on the scene and the active interaction. Use **Dev map controls** for the Dev action map, **UI controls** for scenes using the project UI action map, and **Other scene controls** for existing prototypes.

## Dev map controls

| Input | What it does |
| --- | --- |
| **W** or **↑** | Move the viewport up. |
| **S** or **↓** | Move the viewport down. |
| **A** or **←** | Move the viewport left. |
| **D** or **→** | Move the viewport right. |
| **Mouse wheel up / down** | Request zoom in / out. |
| **Move the mouse** | Move the map pointer. In Shelter Placement, hover a candidate cell to see the placement preview. |
| **Move the mouse to a viewport edge** | Pan toward that edge when edge scrolling is enabled. Corners pan diagonally. The default edge strip is 24 pixels. |
| **Left mouse button** | Primary map gesture for the active tool. In routed Shelter Placement, press and release on the map to attempt placement at the release cell. Clicking blocking UI keeps the gesture in UI through release. |
| **Right mouse button** | Secondary action for the active tool. Shelter Placement has no secondary action. |
| **Esc** | In the issue #47 tool router, cancel a held map gesture and keep the tool selected. With no gesture in progress, deselect the tool and return to Normal. |

The Dev action map accepts input during Gameplay in Preparation or Crisis. Camera controls work independently of tool selection and follow the camera's input and UI gates. Before the issue #47 router is wired, the Dev input framework reports Esc through the secondary action. [Dev map bindings](Dev_MapInputActions.inputactions) · [Input framework setup](README.md) · [Issue #47](https://github.com/hnmarkin/flood-game/issues/47)

## UI controls

| Input | What it does |
| --- | --- |
| **WASD**, **arrow keys**, **gamepad D-pad or either stick**, **joystick stick** | Move focus between UI controls that support navigation. |
| **Enter** or **gamepad south button** (A / Cross) | Submit or activate the focused control. |
| **Esc** or **gamepad east button** (B / Circle) | Send Cancel to the focused UI. The screen decides how to respond. |
| **Mouse movement**, **pen movement**, **touch position** | Move the UI pointer. |
| **Left mouse button**, **pen tip**, **touch press**, **XR trigger** | Send a primary UI click. |
| **Right / middle mouse button** | Send a right / middle click to UI that handles it. |
| **Mouse wheel** | Scroll UI under the pointer when supported. |
| **XR controller position and rotation** | Supply a tracked pointer pose to supported UI. |

Submit and Cancel also accept other device controls with those Input System usages. [Project UI bindings](../../Settings/InputSystem_Actions.inputactions)

## Other scene controls

| Scene or feature | Input | What it does |
| --- | --- | --- |
| Existing map camera | **Left mouse drag** | Pan when drag panning is enabled. |
| Existing map camera | **WASD** or **arrow keys** | Pan when keyboard panning is enabled. |
| Existing Shelter placement | **Mouse hover**, **left click**, **Esc** | Preview a cell, attempt placement on press, or exit placement. |
| Existing barrier placement | **Mouse hover**, **left click**, **Esc** | Preview a zone, commit placement on press, or exit build mode. |
| Existing evacuation routes | **Mouse hover**, **left click** | Inspect a drawn route or toggle its selection. |
| Existing communication towers | **Mouse hover**, **left click** | Inspect a tower or send a tower click to its controller. |
| Prototype defense placer | **Hold left mouse button** | Drive placement while the placer is active. |
| Water simulation test scenes | **Space** | Step water in manual mode when the keyboard shortcut is enabled. |
| Old alert UI demo | **1**, **2**, **3**, **4**, **5**, **6** | Trigger the info, warning, critical, resident, corporate, or political sample alert, respectively. |
| Old dialogue UI demo | **Left click** | Reveal the full line immediately while it is typing. |

## Project Player action map

These actions are available to scenes wired to the project asset's `Player` map. The Dev map tool router uses the Dev map bindings above. [Project Player bindings](../../Settings/InputSystem_Actions.inputactions)

| Action | Keyboard and mouse | Other devices |
| --- | --- | --- |
| Move | WASD or arrow keys | Gamepad left stick, joystick stick, XR primary 2D control |
| Look | Mouse or other pointer movement | Gamepad right stick, joystick hat switch |
| Attack | Left mouse button or Enter | Touch tap, gamepad west button (X / Square), joystick trigger, XR primary action |
| Interact | E | Gamepad north button (Y / Triangle) |
| Crouch | C | Gamepad east button (B / Circle) |
| Jump | Space | Gamepad south button (A / Cross), XR secondary button |
| Previous / Next | 1 / 2 | Gamepad D-pad left / right |
| Sprint | Left Shift | Press gamepad left stick, XR trigger |
