# Dev Game State

This folder contains the disposable Game State foundation. It owns the
authoritative Game Flow, Game Phase, and Tool State values, but not UI, Water physics,
input routing, placement validation, LLM behavior, or scene lookup. Its Time Controller
owns the Preparation calendar, scheduled work, and Crisis clock.

## Ownership and lifetime

`Dev_GameStateController` is a scene-independent C# module. The application owner must
retain one instance across menu and scenario scene changes; the controller does not use a
singleton or discover its owner. Its public queries and C# events are the seam for UI and
future gameplay systems.

## Lifecycle contract

Game Flow is `MainMenu -> CampaignSelect -> Loading -> Gameplay`, with `Loading` returning
to `CampaignSelect` when scenario initialization fails and `Gameplay <-> Pause`. Game Phase
is one-way per scenario: `Preparation -> Crisis -> Scoring`. Tool State identifies the
interaction directly. Its values are `Normal`, `Inspection`, `BarrierPlacement`,
`ShelterPlacement`, and `EvacuationSelection`. The Dev Tool Controller requests
activation during Gameplay in Preparation or Crisis.

Pausing, ending a scenario, and every Phase transition reset Tool State to `Normal` before
the owning Flow or Phase event is published. Redundant and illegal requests return a failed
result without changing state or publishing a transition event.

## Scenario initialization

The selected scenario is passed directly as `IScenarioConfiguration`; Game State does not
load assets. Configured initializer adapters run in this order:

1. Modifiers
2. Resources
3. Preparation Actions
4. LLM/persona setup
5. Water
6. Risk Overlay

`ScenarioInitialized` is published only after all configured adapters succeed. A failure
tears down attempted adapters in reverse order, returns to Campaign Select, and publishes
`ScenarioInitializationFailed`. `ScenarioEnding` is published before scenario teardown so
future save/meta-progression subscribers can observe live runtime state.

## Modifiers and Resources

Create one `Dev_ModifierController` and one `Dev_ResourceController` for the Game State
owner. Register `Dev_ModifierInitializer` and `Dev_ResourceInitializer` in the ordered
initializer set. Supply the selected scenario's values through their input delegates.
`Dev_LedgerScenarioConfig` can author those values in Unity and create both inputs.
Each run loads its own protected modifier baseline and starting resource amounts.

Construct `Dev_PreparationTransactionController` with the same Game State and ledger
controllers. Pass one unique action ID and source ID with both lists of effects. Pass
an empty list for a ledger with zero effects. Undo the most recent applied action in
the open decision window using its ID. Retained history records expose whether each
original transaction is still applied. Use the ledger controllers directly for
irreversible gameplay effects that do not belong to a reversible Preparation action.

For Water, bind `Dev_WaterModifierProvider` to the Modifier controller before scenario
initialization and assign the component to the existing Water modifier provider field.
The adapter returns the current resolved values whenever Water asks for them.

## Preparation calendar and scheduled work

Create a Dev Preparation Schedule asset with the start date, end date, and total
turns. Pass `CreateSchedule()` to the selected scenario configuration. Dates use
`yyyy-MM-dd`. The calendar reaches the end date after the final turn even when the
span does not divide evenly into turns. Read the current calendar and turn through
`GetPreparationTime()` and observe successful completions on `OnPreparationTurnAdvanced`.

Schedule work with `TrySchedulePreparationWork` during an open decision window or
through the scenario initialization context. Give each entry a unique ID for the
scenario and its due completed-turn number. For a duration in turns, add that
duration to the current completed-turn count. Use `TryCancelPreparationWork` to
cancel a pending entry during an open window. An owning action system can cancel
its pending entry when it undoes the action.

Completion handlers use the public effect controllers and run in due-turn order,
then registration order. A handler resolves normal gameplay outcomes within its
own system. When it reports a technical failure, it must leave its effects untouched.

## Water and Time handoff

Pass the ID from `GetOpenPreparationDecisionWindow()` to `TryAdvancePreparationTurn`.
Game State suspends actions and undo, runs due work, and sends the completed-turn
count to Water. If a handler or Water fails, pass the same ID to
`TryRetryPreparationTurn`. Previously successful work stays committed. The next
window opens after time is published. The final turn closes Preparation and requests
Crisis. If only the Crisis transition fails, retry it with `TryBeginCrisis`.

## Crisis clock

Create a Dev Crisis Schedule asset and pass its `CreateSchedule()` result to the
selected scenario configuration. Author the start time in 24-hour `HH:mm` format and
the real seconds per game hour. The asset defaults to 24 game hours and one Water
simulation second per game hour. Adjust the Water rate per scenario to control the
amount of Water simulation over the configured Crisis duration.

Bind a single `Dev_CrisisClockDriver` to the application's Game State instance. Display
the announcement in response to `OnCrisisPresentationRequested` and submit
`TryAcknowledgeCrisisStart` after it is dismissed. The clock and live Water stay still
until then and during Flow Pause. Each tick uses the latest resolved Event Pacing.

Read the clock with `GetCrisisTime()` and observe `OnCrisisTimeAdvanced` for successful
advances. The final advance completes Water progression, enters Scoring, and publishes
`OnCrisisDurationElapsed` once. Scoring presentation and LLM work can subscribe to
`OnGamePhaseChanged`.
