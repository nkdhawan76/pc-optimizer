# PC Optimizer

**Complete Windows PC Maintenance, Monitoring & Performance Toolkit.**

PC Optimizer is a lightweight native Windows desktop application built with C# WinForms and .NET Framework 4.8. It is designed to help users monitor system resources, manage startup applications, analyze storage, clean unnecessary files safely, and maintain Windows systems without damaging Windows or user data.

## Project Status

**Current Version:** `v0.1.0` (Phase 1 — Core & System Dashboard)

Features are being developed and tested in phases. Only verified functionality is marked as available below. See [Documentation/FEATURE_STATUS.md](Documentation/FEATURE_STATUS.md) for the complete module-by-module roadmap.

## Features

### Implemented (`v0.1.0`)
- **System Dashboard**: Live CPU usage (`GetSystemTimes`), physical RAM usage (`GlobalMemoryStatusEx`), fixed disk breakdown (`DriveInfo`), Windows version/build & x86/x64 architecture detection (`Registry64`/`Registry32`, `GetTickCount64`), and last cleanup report summary.
- **Navigation Shell**: Light-theme WinForms UI (`#1677F8`) with a collapsible sidebar.
- **Structured Local Logging**: Thread-safe daily logs in `%LocalAppData%\PCOptimizer\logs`.
- **Least-Privilege Execution**: Standard user (`asInvoker`) by default.

### Planned (Phased Roadmap)
- **Smart Cleaner (`v0.2.0` / Phase 2)**: Scan-first, preview-before-delete cleanup for User Temp, Windows Temp, Windows Update/Delivery Optimization caches, Thumbnail/DirectX caches, Browser caches, crash dumps, and Recycle Bin.
- **RAM Manager (`v0.3.0` / Phase 3)**: Process memory breakdown, memory history, usage alerts, and optional standby-list purge with confirmation.
- **Startup & Background Manager (`v0.4.0` / Phase 4)**: Startup applications, impact analysis, enable/disable entries, scheduled tasks, and background services inspection.
- **Disk Analyzer & Software Manager (`v1.5`)**: Folder-wise storage usage, large/duplicate/empty/old file finders, SMART disk health, and installed software management.
- **Performance, Privacy & Security (`v2.0`)**: Power plans, network/DNS diagnostics, SFC/DISM shortcuts, firewall/Defender status, and hosts file inspection.
- **Automation, Monitoring & Backup (`v2.5`–`v3.0`)**: Scheduled maintenance, live resource graphs, restore points, configuration backup/undo, gaming/work profiles, and benchmarks.

## Technology Stack

- C# (.NET Framework 4.8)
- Windows Forms
- Windows API (P/Invoke) & WMI
- SQLite (planned for local settings, history, and reports)
- Inno Setup (planned for x86/x64 installers)

## Platform Compatibility

Target platforms:
- Windows 7 SP1
- Windows 8.1
- Windows 10
- Windows 11 (64-bit only)

Build architectures:
- `x86` (32-bit)
- `x64` (64-bit)

## Development Setup

### Requirements
- Windows development environment
- .NET Framework 4.8 (Visual Studio / Build Tools / MSBuild 4.8)
- Git
- Inno Setup (for installer builds)

### Clone Repository

```bash
git clone https://github.com/nkdhawan76/pc-optimizer.git
cd pc-optimizer
```

### Build x86

```powershell
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe" PCOptimizer.sln /p:Configuration=Release /p:Platform=x86
```

### Build x64

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" PCOptimizer.sln /p:Configuration=Release /p:Platform=x64
```

## Project Structure & Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Feature Status](Documentation/FEATURE_STATUS.md)
- [Testing Guide](Documentation/TESTING.md)
- [Development Guide](Documentation/DEVELOPMENT.md)
- [Installation Guide](Documentation/INSTALLATION.md)
- [Security Model](docs/SECURITY.md)
- [Contributing](CONTRIBUTING.md)

## Development Workflow

- `main`: stable and release-ready code
- `develop`: integration branch
- `feature/*`: new functionality
- `fix/*`: bug fixes
- `hotfix/*`: urgent production fixes

## Versioning

This project follows Semantic Versioning (`MAJOR.MINOR.PATCH`). See [CHANGELOG.md](CHANGELOG.md) for release history.

## Security

Never commit API keys, passwords, private certificates, or user data. See [docs/SECURITY.md](docs/SECURITY.md).
