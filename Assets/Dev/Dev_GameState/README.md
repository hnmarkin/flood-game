# Dev Game State

This folder contains the disposable Game State foundation. It owns the
authoritative Game Flow, Game Phase, and Tool State values, but not UI, Water physics,
input routing, placement validation, time calculation, LLM behavior, or scene lookup.

## Ownership and lifetime

`Dev_GameStateController` is a scene-independent C# module. The application owner must
retain one instance across menu and scenario scene changes; the controller does not use a
singleton or discover its owner. Its public queries and C# events are the seam for UI and
future gameplay systems.

## Lifecycle contract

Game Flow is `MainMenu -> CampaignSelect -> Loading -> Gameplay`, with `Loading` returning
to `CampaignSelect` when scenario initialization fails and `Gameplay <-> Pause`. Game Phase
is one-way per scenario: `Preparation -> Crisis -> Scoring`. Tool State is `Normal`,
`Placement`, or `Inspection` and may be changed only during active Gameplay.

Pausing, ending a scenario, and every Phase transition clear active-tool identity before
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

## Water and Time handoff

`IDevGameStateWaterAdapter` receives lifecycle values from `GameFlow` and `GamePhase`.
For issue #33, pass the ID from `GetOpenPreparationDecisionWindow()` to
`TrySuspendPreparationDecisionWindow` before the Water handoff. Call
`TryCompletePreparationDecisionWindow` for that ID only after Water succeeds, including
on a retry. Completion opens the next window or closes Preparation on the final turn.

Issue #41 will start the Crisis clock after `TryAcknowledgeCrisisStart` and report
duration expiry through `TryReportCrisisDurationElapsed`.
