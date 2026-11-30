# Durablast ERP release notes

Newest first. One entry per ClickOnce publish: version, date, what changed for users, new shortcuts.

## 0.1.0 (Phase 0, Foundation) — not yet published

For IT / test workstations only. No user-facing features yet.

- The app opens into the Item Scan & Lookup window. The menu shows every area; areas built in later phases are greyed out with the phase in the tooltip.
- Scan anything to check the scanner: the box flashes green/amber/red with a sound, and shows how the scan was read (code or command).
- **Shortcuts:** F2 / Esc go to the scan box · Ctrl+Shift+T prints a test label · F5 rechecks the database.
- Help → Test scan sounds, Help → Write test error to log, Help → About (version, workstation, settings and log locations).
- Errors are written to the log file and to `tblErrorLog` (next to the Access entries).
- The app refuses to start when it can't reach the database, when the database needs an update, or in maintenance mode, with one sentence saying what to do.
