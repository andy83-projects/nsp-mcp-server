# Changes

## Unreleased — table reads on an Elite 2500

Read paths only. The write path and the write catalog are unchanged, and an unregistered
read never makes a table writable.

- `nsp_read_table_snapshot` reads any table by its exact `helpIdentity`, not only the 16
  registered ones. `searchText` is optional: it defaults to the identity's last path
  segment and retries with the parent segment if navigation runs out of steps.
- When axis setup cannot be opened, breakpoints fall back to the live grid headers and the
  result's `axisNote` says so. A third-axis slice is not checked in that case.
- A registered one-row table that has rows in the open map has its rows read from axis
  setup (Elite 2500 cranking ignition has two RPM rows).
- A registered table whose search runs out of steps is retried by its parent node. On an
  Elite 2500, "Flow Rate" and "Dead Time" match eight per-injector nodes before Stage 1.
- `nsp_list_tables` returns `readOnlyInventory`: 153 table identities from a bounded survey
  of an Elite 2500 (firmware 3.10.0). Several sit elsewhere than on a Nexus R3.

Automated: 23 new logic test cases (104 total). Live, read-only, on Elite 2500 maps
(firmware 3.10.0 and 3.13.2), win-x86 build: cranking ignition, boost target pressure, boost
closed loop duty, per-injector flow rate and dead time, overboost cut pressure, differential
fuel pressure minimum, idle target RPM and decel min RPM all read. Row order for
unregistered multi-row tables is assumed highest first; it matched NSP's display on the two
tables compared against a screenshot and is not verified per table. The parent-node retry
for registered tables is covered by the same code path as the unregistered retry but was
not itself confirmed live. Units and axis names are not returned for unregistered tables.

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
