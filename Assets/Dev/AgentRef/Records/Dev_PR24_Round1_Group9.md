# PR #24 round one, Group 9

Water now emits a successful modern simulation-start event once per run and exposes a passive started marker for late subscribers. A successful reset clears the marker; ordinary initialization, failed reset, repeat begin, and resume do not. Unity acceptance remains under VERIFY-01. Score flow and Advisor notification remain owner handoffs because their required shared-Dev and production targets are read-only.
