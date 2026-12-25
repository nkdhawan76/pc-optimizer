# Changelog

## [0.1.0] - 2026-12-26

### Features
- Initial solution structure (`PCOptimizer.Core`, `PCOptimizer.System`, `PCOptimizer.Infrastructure`, `PCOptimizer.UI`, and test projects).
- Real-time System Dashboard with CPU (`GetSystemTimes`), RAM (`GlobalMemoryStatusEx`), Disk (`DriveInfo`), OS/Architecture (`Registry64`/`Registry32` + `GetTickCount64`), and Last Cleanup summary.
- Collapsible sidebar navigation and light-theme WinForms UI (`#1677F8`).
- Structured local file logging (`FileAppLogger`).
- Explicit `Release|x86` and `Release|x64` build configurations.

### Security Changes
- Configured `app.manifest` with `requestedExecutionLevel level="asInvoker"` for least-privilege execution.

### Compatibility Notes
- Targets .NET Framework 4.8 for Windows 7 SP1 through Windows 11 (x86 and x64).
