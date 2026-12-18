# Issue 31: Dev Game State foundation

Added a scene-independent Game State controller with authoritative Flow, Phase, and Tool State transitions, typed C# events, explicit results, ordered scenario initialization, reverse teardown, and crisis/scoring handoffs. Added public-seam EditMode coverage and documentation. Integrated the existing Dev Water coordinator through the Game State lifecycle enums and explicit crisis-time handoff, while preventing production Water progression from using Unity wall-clock `Update()`.

PR #35 review fixes resume acknowledged Crisis Water after Pause, refresh forecasts on profile changes, initialize Water once after Modifiers, detach rendering on teardown, and preserve Campaign Select and Main Menu recovery after cleanup errors. Crisis expiry now requires start acknowledgement.

Game State now binds Water to the selected map and scenario definitions. Transactional Crisis advancement was deferred after benchmarking the full-grid copy. Revisit partial-advance retry behavior when Time Tracker takes over Crisis progression in issue #33.
