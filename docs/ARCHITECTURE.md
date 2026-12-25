# Architecture Overview

## Layered Structure

1. **PCOptimizer.UI**: WinForms presentation layer (`MainForm`, `DashboardForm`, custom light-theme controls). Never calls destructive OS APIs directly.
2. **PCOptimizer.Core**: Platform-agnostic models, service interfaces (`ICpuMonitorService`, `IMemoryMonitorService`, `IDiskMonitorService`, `ISystemInfoService`, `IDashboardService`, `IAppLogger`), and `DashboardService`.
3. **PCOptimizer.System**: Windows API and .NET system integration (`GlobalMemoryStatusEx`, `GetSystemTimes`, `GetTickCount64`, `RegistryView` x86/x64-aware lookups, `DriveInfo`).
4. **PCOptimizer.Infrastructure**: Local structured logging (`FileAppLogger`) and cleanup history persistence (`CleanupHistoryStore`).
