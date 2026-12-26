# Changelog

All notable changes to PC Optimizer are documented in this file.

## [Unreleased]

### Added
- Multi-step native Windows Installer Wizard (`PC-Optimizer-Setup-x64.exe` / `PC-Optimizer-Setup-x86.exe`) with MIT License display, Start Menu/Desktop shortcuts, and `--uninstall` data preservation prompt.
- GitHub repository workflow (`.github/workflows/build.yml`), PR/issue templates, `.gitignore`, `.editorconfig`, `.gitattributes`, and `CONTRIBUTING.md`.
- Detailed module roadmap and feature tracking in `Documentation/FEATURE_STATUS.md`.

## [0.1.0] - 2026-12-26

### Added
- Initial solution structure (`PCOptimizer.Core`, `PCOptimizer.System`, `PCOptimizer.Infrastructure`, `PCOptimizer.UI`, and test projects).
- Collapsible sidebar shell (`MainForm`) with light theme (`#1677F8`).
- Real-time System Dashboard (`DashboardForm`) with CPU (`GetSystemTimes`), RAM (`GlobalMemoryStatusEx`), Fixed Disks (`DriveInfo`), OS/Architecture (`Registry64`/`Registry32`, `GetTickCount64`), and Last Cleanup summary (`CleanupHistoryStore`).
- Thread-safe structured local logging (`FileAppLogger`).
- Least-privilege `app.manifest` (`asInvoker`) and explicit `Release|x86` / `Release|x64` build targets.
