# Changes

## 2026-12-22 — window tracking, click safety, dropdown commits and clearer errors

Fixed:

- Tools no longer lose NSP after a restart, New Map or Save As. `nsp_open_map` had been storing the opened filename as a filter for every later call.
- Clicks are checked against what is actually on screen. A target scrolled out of view is scrolled in, or refused if another control covers it. NSP reports such controls as visible, and a click had landed on the navigation tree instead.
- Dropdown changes are committed the way Enter does. On some pages NSP had shown the new value, passed readback, and then discarded it.
- Tool failures return `tool_failed` with the reason instead of "An error occurred invoking".
- Read-only calls wait up to 15 seconds for their turn, in order. Edits, clicks and keystrokes are still rejected while busy, because the page may have changed.
- `nsp_read_table_snapshot` returns values with `axesAvailable: false` when the axis editor cannot open. Axis values are never guessed.
- Navigation also tries "Wiring" when NSP leaves a page out of its own search results.
- `nsp_list_setting_options` accepts `automationId`.

Added:

- `nsp_save_map_as`: saves under a new name, never overwrites, and returns the real path. NSP can add its version tag to the name.
- `nsp_read_io_report`: every pin's wire color code and assigned function.

Validation: Windows build with zero warnings, 88 logic tests, and live offline checks on NSP 1.49.2 with an R3 1.37.0 scratch map. The original map was reopened with an unchanged hash. Not tested with an ECU connected or on other NSP versions.

## 2026-10-26 — companion NSP skill

Added the architecture-independent `haltech-nsp` skill for Codex and Claude Code,
with focused connection, structured-edit, verification, and interrupted-operation
guidance. The skill is distributed as an additional ZIP alongside server
v0.1.0-alpha.1; the existing server binaries are unchanged. Future binary packages
include the skill and the release workflow also builds a standalone skill ZIP.

Validated skill metadata, reference links, and tool names against this source.
Independent offline scenarios covered a clamped preview, a timed-out partial range
write with insufficient recovery evidence, readable cells with unavailable axes,
and an authorized exact edit/save. No live NSP edit was performed for skill testing.

## 2026-10-22 — clipped table cells and unavailable axes

Fixed a reproduced case where selecting a clipped column of a wide 1D table clicked outside the visible grid and sent the requested value to the previously selected cell. NSP's UIA provider reported unclipped logical bounds and `IsOffscreen=false`. Grid selection now checks the native hit target and, when necessary, navigates from an exposed anchor cell using bounded native arrows. Focus is established before keyboard input. Grid discovery also respects native parent clipping instead of relying on cell (0,0) always being visible.

Whole-table/axis verification remains mandatory after each write. Diagnostics now distinguish a mismatch at the requested target from an unintended change elsewhere, with explicit coordinates for both where relevant.

Axis-editor failures return a structured `axes_unavailable` response, including during range-write preflight. This handles disabled Boost Control tables whose values remain readable while their native axis editor cannot open. No function is automatically enabled and no axis values are guessed. Axis-dialog lookup is bounded and successful reads cancel the dialog using its verified native close path.

Map status now refreshes native window identity/title instead of reusing a cached title while the HWND is alive. Save verification polls for up to five seconds rather than checking once after 300 ms, checks that map/window identity remains the same, and reports pending dialogs or uncertain outcomes without replaying the save.

Journal replacement tolerates brief Windows access/sharing failures with bounded retries. If persisting intent still fails **before dispatch**, the server returns `journal_write_failed` and restores the previous in-memory ownership state; the request is not sent to the worker. A failure recording an already-dispatched outcome remains quarantined and retains interrupted intent. The original journal and any pending replacement are preserved rather than deleted as a recovery workaround.

Validation: Windows build with zero warnings/errors and 81 passing logic tests. Live offline checks covered individual columns 14/15, an entire 16-cell row write and restore with complete snapshots, an enabled table's axes, a 2D table edit and exact restoration, and both disabled boost tables returning structured axes refusal while cell reads still worked. A forced Windows journal lock returned a structured no-dispatch failure with no stuck owner; normal reads resumed after unlocking without a restart. Map dirty/clean status changed correctly across an edit/save, and saving after opening Function Manager succeeded. Boost remained disabled. The original saved map was reopened clean/offline and its file hash was unchanged. These checks are limited evidence, not a guarantee of calibration safety or compatibility with other NSP versions.

## 2026-10-22 — initial public source import

Published the full implementation through the Phase 17 development checkpoint, with source, tests, portable deployment scripts, Codex/Claude Code setup, explicit work-in-progress warnings, and loopback network defaults. The original 67-case logic suite and a clean Windows build/publish passed. Private maps, session captures, and machine-specific logs were excluded.
