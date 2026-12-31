# Changelog

All notable changes to **TaskbarGhost** will be documented in this file.

## [1.4.0] - 2026-12-31

### Changed & Added
- Switched default `Ctrl+Alt+H` hotkey action to **TaskbarOnly** (window stays visible on desktop while only its taskbar icon is hidden; configurable back to `HideWindow` in Settings).
- Updated **Quick-Open Popup (`Ctrl+Alt+R`)**, double-click rows, and **无任务栏 / 隐藏** view so opening/focusing a `TaskbarOnly` window brings it to the foreground (restoring from minimized if needed) **while keeping its taskbar icon hidden**, separating `置前打开` from explicit `恢复任务栏`.
- Added **无任务栏窗口（点击置前）** submenu to `TrayContextMenu` for one-click access to taskbar-hidden windows without restoring their taskbar icons.
- Added header **隐藏自身任务栏** button using `ITaskbarList.DeleteTab(Handle)` (keeps TaskbarGhost visible and Alt+Tab eligible without recreating the window handle or dropping registered hotkeys), plus `OnHandleCreated` hotkey re-registration safety.
- Added unit test verifying minimized `TaskbarOnly` window activation preserves hidden taskbar icon state (`35 / 35` tests passing).

## [1.3.0] - 2026-12-31

### Added
- Added Spotlight-style **Quick-Open Hidden Window Popup** (`QuickRestoreForm`, triggered via `Ctrl+Alt+R` or tray menu): instant search by title, process, browser profile, URL, or background tab, press `Enter` or double-click to immediately restore and bring the window to the foreground.
- Added double-click on any window row in `MainForm` to restore-and-open hidden windows (or focus visible windows), plus dynamic `恢复并打开` / `定位窗口` action button.
- Added 4th customizable global hotkey `Ctrl+Alt+T` to toggle `TaskbarGhost` main window visibility from anywhere.
- Added `ShortcutService` with one-click Desktop and Start Menu `.lnk` shortcut creation/removal in Settings, plus standalone `scripts/create-shortcut.ps1` bundled into Release packages.
- Added xUnit tests for `ShortcutService` and `QuickRestoreForm` (`34 / 34` tests passing).

## [1.2.0] - 2026-12-31

### Added
- Added browser profile (`AppUserModelID` / `RelaunchDisplayName` via `SHGetPropertyStoreForWindow`), active URL, and independent open tab list extraction (`BrowserTabInspector` via native UI Automation skipping web content DOMs, with 2.5s smart cache).
- Added **配置 / 独立标签页** column in `MainForm`, bottom selected-window detail bar listing all tabs & URL, one-click **定位窗口** button, search by tab/profile/URL, and right-click batch actions scoped to the same browser profile group.
- Extended `WindowRule`, `RuleEngine`, and `RuleEditorForm` with optional `ProfileFilter` and `TitleOrTabKeyword` matching (matching window title, active URL, or any open background tab inside the browser window, with specificity priority).
- Added unit and live Chrome tab/profile discovery tests (`32 / 32` tests passing).

## [1.1.0] - 2026-12-31

### Added
- Embedded multi-resolution Fluent application icon (`src/TaskbarGhost/Resources/TaskbarGhost.ico`, 16–256px) into `TaskbarGhost.exe`, main window titlebar, and system tray.
- Added full TaskbarGhost self-hide support: header `隐藏到托盘` button, configurable close-to-tray and minimize-to-tray behavior, option to hide TaskbarGhost's own taskbar icon even while the main window is open, tray double-click show/hide toggle, and dedicated `安全退出程序` action.
- Added xUnit STA verification for self-hide-to-tray, self-taskbar hiding, and embedded icon loading (`29 / 29` tests passing).

## [1.0.0] - 2026-12-31

### Phase 6 - Release Packaging
- Bumped project version to `1.0.0` and disabled Release PDB generation for clean portable distributions.
- Upgraded `scripts/publish.ps1` to support `framework-dependent`, `self-contained`, and single-file `self-contained` builds, automatic ZIP packaging, and portable .NET SHA256 checksum generation (`releases/SHA256SUMS.txt`).
- Published and verified all three Windows 10 x64 Release packages on live Windows 10 22H2 (0 warnings, 0 errors, 28/28 Release xUnit tests passing, all Release EXEs verified for startup and clean exit).
- Finalized `README.md` (install, usage, uninstall, publish comparison, reproducible build guide), `docs/ARCHITECTURE.md`, `docs/SECURITY.md`, and `docs/TEST_PLAN.md`.

### Phase 5 - Stability, Recovery & Security
- Added `LoggingService` (thread-safe daily file logs under `%LocalAppData%\TaskbarGhost\logs`), `RecoveryService` (atomic `recovery-state.json` persistence with HWND+PID validation, failure retention, and automatic startup crash recovery), and `StartupService` (per-user `HKCU\...\Run` startup toggle).
- Added `HotKeyManager` (`RegisterHotKey` / `UnregisterHotKey`, customizable `Ctrl+Alt+H` / `Ctrl+Alt+R` / `Ctrl+Alt+Shift+R`, conflict detection without crashing, and foreground active window hiding).
- Added `TaskbarCreated` (`explorer.exe` restart) and `SystemEvents.PowerModeChanged` (sleep/resume) handling to reinitialize `ITaskbarList` and reapply Mode 2 taskbar hiding.
- Hardened `MainForm` safe exit sequence with failure warning dialog, global unhandled exception logging in `Program.cs`, and Settings UI controls for hotkeys, startup, and log directory access.
- Added xUnit unit and live Windows 10 STA tests for crash recovery, Explorer restart handling, real Win32 hotkey conflicts, logging, and startup service, plus documented compatibility verification results.

### Phase 4 - Fluent UI & Rule Engine
- Rebuilt `MainForm` into a Fluent light-card desktop interface with left navigation rail (`窗口管理` / `自动规则` / `已隐藏` / `设置`), 4 overview cards, capsule filter/search bar, double-buffered anti-flicker tables, Lucide-style vector icons, same-process batch actions, and context menu.
- Added `WindowRule`, `AppSettings`, `ConfigurationService` (atomic JSON persistence with corrupt/reset backups), `RuleEngine` (strict full-path auto-apply matching, manual apply, and user-override protection), and `RuleEditorForm`.
- Added 1-second background-assisted window scanning and expanded `TrayContextMenu` with pause/resume auto-rules and settings shortcuts.
- Added xUnit tests for `RuleEngine`, `ConfigurationService`, process batching, and safe config preservation on close.

### Phase 3 - Window Hide & Restore
- Added `WINDOWPLACEMENT` / `ShowWindow` / `SetForegroundWindow` Win32 wrappers (`Native/WindowPlacement.cs`) and serializable `WindowPlacementSnapshot` model.
- Added `WindowVisibilityManager` and `WindowManager` to hide windows with `SW_HIDE` while keeping target processes running, save/restore original window placement and show state, validate `HWND + PID` on restore, and merge visible and hidden windows in the main list.
- Added `TrayContextMenu` (`NotifyIcon` + dynamic hidden-window restore submenu + restore-all + safe exit) and integrated Mode 2 / Mode 3 controls into `MainForm`.
- Added xUnit unit tests, TrayContextMenu tests, and live Windows 10 WinForms STA hide/restore integration tests.

### Phase 2 - Taskbar Button Management
- Added `ITaskbarList` COM interop wrapper (`TaskbarListClient`) supporting `HrInit`, `DeleteTab`, `AddTab`, and `Reinitialize` without mutating `WS_EX_TOOLWINDOW`.
- Added `WindowDisplayMode`, `WindowState`, `WindowOperationResult`, `WindowListItem`, `WindowStateStore`, and `TaskbarManager` with duplicate operation protection, HWND+PID reuse validation, failure state retention, and full restore support.
- Integrated taskbar status display and hide/restore/restore-all controls into `MainForm`, with automatic taskbar button restoration on form close.
- Added xUnit unit tests and live Windows 10 WinForms STA integration tests for `TaskbarManager`.

### Phase 1 - Window Discovery
- Added visible top-level window discovery, process identification, and a refreshable main window list.
- Filtered out Shell (`Progman`/`WorkerW`/`Shell_TrayWnd`), DWM-cloaked (`DWMWA_CLOAKED`), non-app tool (`WS_EX_TOOLWINDOW`), and owned popup windows.
- Added `QueryFullProcessImageName` executable path lookup with graceful fallback (preserving process name when path access is denied) and hexadecimal HWND display.
- Added xUnit unit and live desktop discovery tests.

### Phase 0 - Project Initialization
- Initialized modular directory structure (`src/`, `tests/`, `docs/`, `scripts/`, `releases/`).
- Configured `.NET 10` (`net10.0-windows`, `x64`) WinForms application with a runnable blank `MainForm`.
- Set up `xUnit` test project (`TaskbarGhost.Tests`) with Phase 0 environment and form smoke tests.
- Added PowerShell build, verify, and publish scripts (`scripts/build.ps1`, `scripts/verify.ps1`, `scripts/publish.ps1`).
- Added baseline project documentation under `docs/`.
