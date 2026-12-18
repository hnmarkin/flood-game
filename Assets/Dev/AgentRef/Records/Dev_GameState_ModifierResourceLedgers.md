# Dev Game State Modifier and Resource ledgers

Issue #32 adds scenario-initialized Modifier and Resource controllers with retained
history. Preparation actions share an ID across both ledgers and apply or undo together
within the current decision window. The turn handoff can suspend undo until Water
finishes, and the Water provider reads resolved Modifier values through the controller.
