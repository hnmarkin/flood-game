# Dev runtime integration

Open `Assets/Dev/Dev_RuntimeIntegration/Dev_RuntimeEntry.unity` in Unity 6000.0.63f1 and enter Play Mode. Select **Campaign Select**, then **Start Scenario**.

- In Preparation, apply and undo the drill. It costs 20 Money and multiplies Event Pacing by 1.25. Advance the turn to commit the decision window. The scenario grants 10 Money and runs its preliminary flood on turn two.
- Select **Place Shelter** and place a shelter on the marked candidate. Use Escape to cancel a held gesture or leave placement. Use WASD, the arrow keys, or the screen edge to pan, and the scroll wheel to zoom.
- After the final turn, acknowledge the Crisis announcement. Verify that Pause stops the clock and Water and that Resume continues from the same clock time. The scenario enters Scoring at the end of 24 game hours.
- Return to Main Menu and start again in the same Play session. Money, Preparation time, Water, and placed shelters start from the scenario baseline.

The entry scene owns Game State, the ledgers, and the Crisis clock. The scenario owns its map components, projection, camera, Shelter, and map input. Game State completes its ordered initializers before it publishes scenario success and tears down the run before the host unloads the scenario scene. The campaign screen shows initialization failures and accepts a new attempt after cleanup.

Use the Unity Test Runner's EditMode filter `Dev_RuntimeIntegrationTests` for the entry-scene acceptance tests. They enter Play Mode from the Editor to load the authored Dev scene. Run both full suites for repository-wide verification.
