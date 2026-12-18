# PR24 Barrier toast input passthrough

Moved picking-mode declarations from USS into the Dev toast UXML, matching the project's UI Toolkit examples. Unity reported the original toast as pickable; after import, the toast and both labels report Ignore in the active fixture. The production toast controller leaves a visible toast on screen when disabled because its hide coroutine stops; owner follow-up remains necessary.

Owner handoff: in production NpcToastController.OnDisable, stop the active routine and hide/clear the toast (for example through HideNow), then verify disabling a visible notice hides it immediately and re-enabling still permits a new notice. Production files remain read-only to the agent.
