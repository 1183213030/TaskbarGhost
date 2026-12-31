# Changelog

All notable changes to **TaskbarGhost** will be documented in this file.

## [Unreleased]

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
