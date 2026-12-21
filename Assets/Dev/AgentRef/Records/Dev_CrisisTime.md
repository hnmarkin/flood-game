# Dev Crisis Time

Issue #41 adds a scenario-authored Crisis clock and a configurable Water simulation
rate. Game State waits for acknowledgement, advances the clock and Water together
using resolved Event Pacing, and transitions to Scoring when the configured duration
ends. Flow Pause suspends both systems. Game State–owned Water advances through the
coordinator, while standalone Dev Water retains its stepping controls. EditMode and
PlayMode coverage exercises the public Game State and live Water handoffs.
