# Changelog

All notable changes to **TaskbarGhost** will be documented in this file.

## [Unreleased]

### Phase 1 - Window Discovery
- Added visible top-level window discovery, process identification, and a refreshable main window list.
- Added an xUnit smoke test for desktop window discovery.

### Phase 0 - Project Initialization
- Initialized modular directory structure (`src/`, `tests/`, `docs/`, `scripts/`, `releases/`).
- Configured `.NET 10` (`net10.0-windows`, `x64`) WinForms application with a runnable blank `MainForm`.
- Set up `xUnit` test project (`TaskbarGhost.Tests`) with Phase 0 environment and form smoke tests.
- Added PowerShell build, verify, and publish scripts (`scripts/build.ps1`, `scripts/verify.ps1`, `scripts/publish.ps1`).
- Added baseline project documentation under `docs/`.
