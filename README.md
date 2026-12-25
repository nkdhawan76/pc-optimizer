<div align="center">

<img src="src/PCOptimizer.UI/Assets/logo.png" alt="PC Optimizer Logo" width="88" height="88" />

# PC Optimizer

**Clean. Monitor. Optimize. Protect.**

*A native Windows desktop utility for safe junk cleanup, real-time system monitoring, PC health diagnostics, and maintenance management.*

[![Platform](https://img.shields.io/badge/Platform-Windows%207%20SP1%20--%2011-1677F8?style=flat-square)](Documentation/INSTALLATION.md)
[![Framework](https://img.shields.io/badge/.NET%20Framework-4.8-55A9FF?style=flat-square)](README.md#build-from-source)
[![Architecture](https://img.shields.io/badge/Arch-x86%20%7C%20x64-172033?style=flat-square)](README.md#build-from-source)
[![CI](https://github.com/nkdhawan76/pc-optimizer/actions/workflows/build.yml/badge.svg)](https://github.com/nkdhawan76/pc-optimizer/actions/workflows/build.yml)

[Features](#feature-showcase) • [Screenshots](#product-screenshots) • [Installation](#installation) • [Build from Source](#build-from-source) • [Architecture](#architecture-overview) • [Documentation](#documentation)

</div>

---

## Overview

**PC Optimizer** is developed by **DevSparks India** using **C#**, **Windows Forms**, and **.NET Framework 4.8**, targeting both **32-bit (x86)** and **64-bit (x64)** Windows installations.

It is built around a safety-first, local-first philosophy:
- **Offline-first**: Core monitoring, health checks, and cleanup work without an internet connection or cloud account.
- **No silent destructive actions**: Cleanup uses a strict scan-first, preview-before-delete workflow with protected-path exclusions.
- **Least-privilege execution**: Runs as a standard user (`asInvoker`) by default.

---

## Product Screenshots

> **Status:** Screenshot captures are pending for the redesigned UI. Placeholders below mark the planned visual gallery; no fabricated images are included.

| View | Status | Description |
|---|---|---|
| **Smart Dashboard** | Pending capture | System Health gauge, live CPU/RAM/Storage cards, multi-series performance chart, Drive Overview, and Quick Actions. |
| **PC Health Check** | Pending capture | One-click non-destructive diagnostic scan with transparent 0–100 scoring and severity-grouped findings. |
| **Junk Cleaner** | Pending capture | Category checklist, individual file preview, cancellation, and post-cleanup recovery summary. |
| **RAM Manager** | Planned (Phase 3) | Process-level memory breakdown, usage history, and optional standby-list diagnostics. |
| **Startup Manager** | Planned (Phase 4) | Startup application discovery, publisher verification, and reversible enable/disable controls. |
| **Disk Analyzer** | Planned (Phase 4) | Folder-wise storage breakdown, large file finder, and hash-based duplicate detection. |

---

## Feature Showcase

### System Monitoring
- **Live CPU, RAM & Storage**: Real-time sampling via `GetSystemTimes`, `GlobalMemoryStatusEx`, and `DriveInfo`.
- **Performance History**: Multi-series live chart and per-card sparklines driven by actual sampled metrics.
- **Hardware & OS Detection**: Architecture-aware (`Registry64`/`Registry32`) Windows version/build, uptime (`GetTickCount64`), desktop/laptop form factor, and battery status (`GetSystemPowerStatus`).

### PC Maintenance & Diagnostics
- **One-Click PC Health Check**: Evaluates CPU load, memory pressure, drive capacity, and temporary files without modifying files or Windows settings.
- **Smart Junk Cleaner**: Scans User Temp, Windows Temp, Thumbnail Cache, DirectX Shader Cache, Edge/Chrome `Cache_Data`, Crash Dumps, and Recycle Bin with `ProtectedPathGuard` exclusions for personal folders and browser credentials.
- **Cleanup Summary & Logging**: Tracks actual deleted/skipped counts and recovered bytes locally in `%LocalAppData%\PCOptimizer`.

### Trusted Distribution & Licensing
- **Software Update Center**: User-initiated GitHub Releases check over TLS 1.2 with SHA-256 and Authenticode (`WinVerifyTrust`) verification.
- **Device Licensing**: Optional Pro activation with Windows DPAPI-protected installation Device ID and entitlement caching, backed by a separate Node.js + TypeScript + MongoDB API.

---

## Feature Status

> For the full 18-module product roadmap, see [Documentation/FEATURE_STATUS.md](Documentation/FEATURE_STATUS.md).

| Module | Status | Notes |
|---|---|---|
| **Smart Dashboard** | **Implemented** | Live CPU, RAM, Storage, Health gauge, multi-series chart, Drive cards |
| **PC Health Check** | **Implemented** | Non-destructive scan with transparent 0–100 scoring |
| **Junk Cleaner** | **Implemented** | Scan, preview, protected-path guard, locked-file skipping, Recycle Bin |
| **Software Update Center** | **Implemented** | GitHub Releases HTTPS check, SHA-256 + Authenticode verification |
| **License & Activation** | **Implemented** | DPAPI local storage + separate Node.js/TypeScript/MongoDB backend |
| **RAM Manager** | **Planned** | Phase 3 — process memory inspection and history |
| **Startup Manager** | **Planned** | Phase 3/4 — Run/RunOnce/Startup folder discovery & toggle |
| **Disk Analyzer** | **Planned** | Phase 4 — folder sizes, large/duplicate/empty files |
| **Performance, Health, Network, Security, Software, Hardware, Reports, Automation, Backup** | **Planned** | Phases 5–10 |

---

## Installation

> **Release Availability:** Pre-built installer `.exe` packages are **not yet published** on GitHub Releases. The files in `installer/` (`setup-x86.iss` and `setup-x64.iss`) are **Inno Setup source scripts**, not executable installers.

### System Requirements
- **OS**: Windows 7 SP1, Windows 8.1, Windows 10 (`x86` / `x64`), or Windows 11 (`x64` only)
- **Runtime**: .NET Framework 4.8
- **Privileges**: Standard user (`asInvoker`) for normal monitoring and user-level cleanup; administrator rights only when cleaning system-protected locations or installing for all users

Once installers are published on [GitHub Releases](https://github.com/nkdhawan76/pc-optimizer/releases), download `PC-Optimizer-Setup-x64.exe` (64-bit Windows) or `PC-Optimizer-Setup-x86.exe` (32-bit Windows) and verify the checksum against `SHA256SUMS.txt`. See [Documentation/INSTALLATION.md](Documentation/INSTALLATION.md).

---

## Build from Source

### Prerequisites
- Windows with **.NET Framework 4.8** and **MSBuild 4.8+** (or Visual Studio)
- **Git**
- **Inno Setup 6** (`ISCC.exe`, optional — required only to compile `.iss` installer scripts)
- **Node.js 20+** and **MongoDB** (optional — required only for the separate `backend/licensing-api` server)

### 1. Clone the Repository

```bash
git clone https://github.com/nkdhawan76/pc-optimizer.git
cd pc-optimizer
```

### 2. Build x64 and x86 Configurations

No external NuGet restore is required for the desktop solution.

```powershell
# Release x64 (also copies PCOptimizer.exe to the repository root)
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" PCOptimizer.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64

# Release x86
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe" PCOptimizer.sln /t:Rebuild /p:Configuration=Release /p:Platform=x86
```

### 3. Run Automated Tests

```powershell
# x64 test suites
.\tests\PCOptimizer.Core.Tests\bin\x64\Release\PCOptimizer.Core.Tests.exe
.\tests\PCOptimizer.System.Tests\bin\x64\Release\PCOptimizer.System.Tests.exe
.\tests\PCOptimizer.Integration.Tests\bin\x64\Release\PCOptimizer.Integration.Tests.exe

# x86 test suites
.\tests\PCOptimizer.Core.Tests\bin\x86\Release\PCOptimizer.Core.Tests.exe
.\tests\PCOptimizer.System.Tests\bin\x86\Release\PCOptimizer.System.Tests.exe
.\tests\PCOptimizer.Integration.Tests\bin\x86\Release\PCOptimizer.Integration.Tests.exe
```

### 4. Compile Installers (Optional, Requires Inno Setup 6)

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" /O"installer\output" /F"PC-Optimizer-Setup-x64" "installer\setup-x64.iss"
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" /O"installer\output" /F"PC-Optimizer-Setup-x86" "installer\setup-x86.iss"
```

---

## Architecture Overview

PC Optimizer isolates WinForms UI from domain logic and Windows API integrations:

```mermaid
flowchart LR
    UI["PCOptimizer.UI (WinForms)"] --> Core["PCOptimizer.Core (Models & Interfaces)"]
    UI --> Sys["PCOptimizer.System (Win32 / Registry / IO)"]
    UI --> Infra["PCOptimizer.Infrastructure (Logging / DPAPI / Updates)"]
    Sys --> Core
    Infra --> Core
    Infra -.->|"HTTPS (Optional Pro)"| API["backend/licensing-api (Node.js / TS / MongoDB)"]
```

- **`PCOptimizer.UI`**: Light-theme WinForms shell, custom GDI+ charts/gauges/vector icons, and views.
- **`PCOptimizer.Core`**: Domain models, service interfaces, `DashboardService`, `ProtectedPathGuard`, `ByteFormatter`, and `SemanticVersionComparer`.
- **`PCOptimizer.System`**: Native Win32 interop (`GlobalMemoryStatusEx`, `GetSystemTimes`, `GetTickCount64`, `GetSystemPowerStatus`, `SHQueryRecycleBin`/`SHEmptyRecycleBin`), `JunkCleanerService`, and `HealthCheckService`.
- **`PCOptimizer.Infrastructure`**: `FileAppLogger`, `CleanupHistoryStore`, `Sha256HashVerifier`, `AuthenticodeSignatureVerifier`, `GitHubReleaseUpdateService`, and DPAPI licensing storage.
- **`backend/licensing-api`**: Standalone Node.js + TypeScript + MongoDB REST API (`scrypt` key hashing, rate limiting, replay protection).

---

## Project Roadmap

- **Phase 1 — Foundation & Dashboard** *(Completed)*: Layered solution, light-theme shell, live CPU/RAM/Disk/OS monitoring, logging, `x86`/`x64` builds.
- **Phase 2 — PC Health Check & Junk Cleaner** *(Completed)*: Safe scan-first cleaner, `ProtectedPathGuard`, locked-file handling, and transparent Health Check scoring.
- **Phase 3 — RAM & Startup Manager** *(Next)*: Process memory inspection, startup discovery, reversible enable/disable, and restore history.
- **Phases 4–10** *(Planned)*: Disk Analyzer, Performance & Windows Health, Network/Security/Software Managers, Hardware & Battery Monitoring, Automation/Reports/Backup, Gaming/Work Modes, and signed Production Releases.

---

## Documentation

| Document | Description |
|---|---|
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Layered architecture and component boundaries |
| [Documentation/FEATURE_STATUS.md](Documentation/FEATURE_STATUS.md) | Module implementation status and roadmap |
| [Documentation/INSTALLATION.md](Documentation/INSTALLATION.md) | System requirements and installation steps |
| [Documentation/DEVELOPMENT.md](Documentation/DEVELOPMENT.md) | Architectural rules and branch workflow |
| [Documentation/TESTING.md](Documentation/TESTING.md) | Automated test suites and execution guide |
| [Documentation/DISTRIBUTION.md](Documentation/DISTRIBUTION.md) | Authenticode signing, Inno Setup, and Update Center |
| [Documentation/LICENSING.md](Documentation/LICENSING.md) | Free/Pro licensing, DPAPI device ID, and offline grace policy |
| [docs/SECURITY.md](docs/SECURITY.md) | Least-privilege model and local-only logging |
| [CHANGELOG.md](CHANGELOG.md) | Release history |

---

## Contributing

Contributions follow the workflow in [CONTRIBUTING.md](CONTRIBUTING.md):
- **Branches**: `main` (release-ready), `develop` (integration), `feature/*`, `fix/*`, `hotfix/*`.
- **Commits**: Conventional Commits (`feat(scope): ...`, `fix(scope): ...`, `docs(scope): ...`).
- **Pull Requests**: Must pass both `x86` and `x64` builds and all test suites (see [.github/pull_request_template.md](.github/pull_request_template.md)).

---

## Security

- Never commit API keys, `.env` files, `.pfx` certificates, or private signing keys.
- All user data, logs, and DPAPI-protected tokens remain local in `%LocalAppData%\PCOptimizer`.
- See [docs/SECURITY.md](docs/SECURITY.md) for security principles and reporting guidelines.
