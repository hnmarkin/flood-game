# Preparation time and scheduled work

Issue #33 adds a scenario-authored Preparation calendar and a centralized queue to
Dev Game State. Due work commits before the Water handoff. A retry resumes at the
failed item or Water without replaying successful work. Successful boundaries
publish the calendar and retire the prior undo window. The final turn requests
Crisis. EditMode tests cover ordering and recovery, and a PlayMode test exercises
the real preliminary flood handoff.
