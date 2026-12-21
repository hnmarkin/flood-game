# Issue #30 Dev runtime integration

Added a Dev Play Mode entry scene that composes Game State, Preparation transactions, Water, the Crisis clock, and exclusive Shelter input. The bootstrap keeps Game State across scenario runs. A fresh map scene owns Water, projection, and input for each run and is unloaded after teardown. The Dev HUD exposes the full scenario flow, initialization failures, and Preparation retry. Risk Overlay and the remaining feature integrations are deferred.

The rollback test now expects the invalid Crisis profile error before checking recovery. The modal test updates Canvas layout before raycasting and counts zero Shelter attempts on dismissal and one on a fresh map gesture.

Crisis modal buttons now use their requested dimensions. The full-loop test checks the Acknowledge Crisis hit area through the UI raycaster.
