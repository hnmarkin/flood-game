# Issue #47 Dev tool input

Game State now identifies each tool directly. The Dev Tool Controller gates
activation by readiness, gives primary gestures one owner, and separates
Escape from secondary input. Lifecycle resets and router shutdown discard held
gestures. A Dev-only Shelter adapter uses existing candidate, preview, and
placement logic. Automated coverage exercises switching, lifecycle resets, UI
ownership, and Shelter placement.
