# Hardware Sensor Spike (`tools/SensorSpike`)

**Branch:** `spike/sensors`  
**Status:** Prototype only (standalone console app, **not** added to `PCOptimizer.sln`, existing projects untouched)  
**Target Framework:** `.NET Framework 4.8` (`Release|x64` and `Release|x86`)  
**Library:** `LibreHardwareMonitorLib 0.9.6` (read-only sensor & SMART inspection)

---

## 1. Driver & WinRing0 Verification

- **WinRing0 check:** Inspected `LibreHardwareMonitorLib.dll` (`0.9.6`) for both ASCII and UTF-16 occurrences of `WinRing0` -> **0 matches**. No `WinRing0` driver is referenced or extracted by `0.9.6`.
- **PawnIO:** `LibreHardwareMonitorLib.dll` (`0.9.6`) contains **7** ASCII references to `PawnIO`, which is used for low-level MSR/SMBus/Super I/O hardware access instead of `WinRing0`.
- **Safety:** `SensorSpike` is strictly **read-only** (no fan control, no voltage or clock writes), does not install any driver, and does not auto-elevate. Missing sensors/drivers do not crash the process and report `N/A`.

---

## 2. Build Verification

Both architectures built cleanly with `MSBuild 4.8.9221.0` (`FrameworkPathOverride` -> `v4.0.30319`):

- **Release|x64:** Build succeeded (`tools\SensorSpike\bin\x64\Release\SensorSpike.exe`)
- **Release|x86:** Build succeeded (`tools\SensorSpike\bin\x86\Release\SensorSpike.exe`)

---

## 3. Test Matrix & Observed Results

Tested on: **Windows 11 Pro (x64)** — Desktop (`ASUS PRIME H310M-E R2.0`, `Intel Core i5-8500`, `16 GB RAM`, `NVIDIA GeForce GT 610` + `Intel(R) UHD Graphics 630`).

| Scenario | x64 | x86 | Notes |
| --- | --- | --- | --- |
| Non-Admin, without PawnIO | Tested (Pass, exit 0) | Tested (Pass, exit 0) | See findings below |
| Admin, without PawnIO | `not tested` | `not tested` | Requires user elevation |
| Non-Admin, with PawnIO | `not tested` | `not tested` | PawnIO not installed |
| Admin, with PawnIO | `not tested` | `not tested` | Requires PawnIO + user elevation |
| Windows 10 (32-bit / 64-bit) | `not tested` | `not tested` | — |
| Windows 8.1 (32-bit / 64-bit) | `not tested` | `not tested` | — |
| Windows 7 SP1 (32-bit / 64-bit) | `not tested` | `not tested` | — |
| AMD CPU / Laptop Battery / DIMM TSOD | `not tested` | `not tested` | Hardware not present on test machine |

### Non-Admin, Without PawnIO — Observed Findings (`x64` & `x86`)

- **Motherboard (`ASUS PRIME H310M-E R2.0`):** `(No sensors exposed)`. Super I/O fan/voltage/board temperature sensors require PawnIO + Administrator privileges.
- **CPU (`Intel Core i5-8500`):**
  - **Worked:** `CPU Core #1..#6 [Load]`, `CPU Total [Load]`, `CPU Core Max [Load]`.
  - **Missing (`N/A`):** All CPU temperatures (`Core Max`, `Core Average`, `CPU Core #1..#6`, `CPU Package`, `Distance to TjMax`) and per-core clocks (`CPU Core #1..#6 [Clock]`) returned `N/A`.
  - **Zeroed (`0`):** `CPU Package`, `CPU Cores`, `CPU Memory`, `CPU Platform` power sensors returned `0` (MSR access unavailable without PawnIO + Admin).
- **Memory (`Virtual Memory`, `Total Memory`):**
  - **Worked:** `Memory Used`, `Memory Available`, `Memory [Load]`.
  - **RAM DIMM Temperatures:** Not exposed (requires SMBus/PawnIO + Admin, and DIMM must have an onboard temperature sensor).
- **GPU (`NVIDIA GeForce GT 610`):**
  - **Worked (x64 & x86):** `GPU Core [Temperature]` (`31`), `GPU Core/Memory/Shader [Clock]`, `GPU Core/Memory Controller/Video Engine/Bus [Load]`, `GPU Memory Total/Free/Used/Load`.
  - **Arch difference:** In `x64`, `D3D Dedicated/Shared Memory Used` and `D3D 3D/Compute/Copy/Video Decode/Overlay [Load]` sensors also appeared; in `x86`, those D3D sub-sensors were omitted for the NVIDIA GPU.
- **GPU (`Intel(R) UHD Graphics 630`):**
  - **Worked (x64 & x86):** `D3D Shared Memory Total`, `D3D Shared Memory Used`, `D3D 3D [Load]`, etc. (`GPU Power` returned `0`; `D3D Shared Memory Free` returned `N/A`).
- **Storage & SMART/NVMe:**
  - **Not enumerated:** Zero `Storage` hardware items appeared in non-admin mode on both `x64` and `x86`. Disk enumeration and SMART/NVMe health attributes require Administrator privileges.

*(Raw output text files are saved locally under `tools/SensorSpike/output/` and excluded from Git; all serial numbers are excluded from documentation.)*

---

## 4. Commands for Admin & PawnIO Testing (User Action)

Run these from an **Administrator PowerShell** in the repository root (`C:\Users\Nikil Dhawan\Desktop\PC Optimizer`):

### A. Admin, without PawnIO

```powershell
.\tools\SensorSpike\bin\x64\Release\SensorSpike.exe --out .\tools\SensorSpike\output\admin-nopawnio-x64.txt
.\tools\SensorSpike\bin\x86\Release\SensorSpike.exe --out .\tools\SensorSpike\output\admin-nopawnio-x86.txt
```

### B. With PawnIO (Optional Kernel Driver)

1. Create a Windows System Restore Point first.
2. Install PawnIO manually from `https://pawnio.eu`.
3. Run **Non-Admin with PawnIO** (normal PowerShell):

```powershell
.\tools\SensorSpike\bin\x64\Release\SensorSpike.exe --out .\tools\SensorSpike\output\nonadmin-pawnio-x64.txt
.\tools\SensorSpike\bin\x86\Release\SensorSpike.exe --out .\tools\SensorSpike\output\nonadmin-pawnio-x86.txt
```

4. Run **Admin with PawnIO** (Administrator PowerShell):

```powershell
.\tools\SensorSpike\bin\x64\Release\SensorSpike.exe --out .\tools\SensorSpike\output\admin-pawnio-x64.txt
.\tools\SensorSpike\bin\x86\Release\SensorSpike.exe --out .\tools\SensorSpike\output\admin-pawnio-x86.txt
```

---

## 5. Third-Party Licences

| Package / Component | Version | Licence | Source |
| --- | --- | --- | --- |
| `LibreHardwareMonitorLib` | `0.9.6` | `MPL-2.0` | https://github.com/LibreHardwareMonitor/LibreHardwareMonitor |
| `DiskInfoToolkit` | `1.1.2` | `MPL-2.0` | https://github.com/Blacktempel/DiskInfoToolkit |
| `RAMSPDToolkit-NDD` | `1.4.2` | `MPL-2.0` | https://github.com/Blacktempel/RAMSPDToolkit |
| `BlackSharp.Core` | `1.0.7` | `MPL-2.0` | https://github.com/Blacktempel/BlackSharp |
| `HidSharp` | `2.6.4` | `Apache-2.0` | https://software.seekye.com/hidsharp |
| `System.Memory` | `4.6.3` | `MIT` | https://github.com/dotnet/maintenance-packages |
| `System.Buffers` | `4.6.1` | `MIT` | https://github.com/dotnet/maintenance-packages |
| `System.Numerics.Vectors` | `4.6.1` | `MIT` | https://github.com/dotnet/maintenance-packages |
| `System.Runtime.CompilerServices.Unsafe` | `6.1.2` | `MIT` | https://github.com/dotnet/maintenance-packages |
| `System.Threading.AccessControl` | `10.0.3` | `MIT` | https://dot.net/ |
| `PawnIO` *(external kernel driver, not bundled)* | — | Check `pawnio.eu` / GPL obligations before bundling | https://pawnio.eu |

> **Note:** For `MPL-2.0` dependencies, keep source/licence notices intact if distributed. For `PawnIO`, do not bundle the driver into the installer until its licence obligations (GPL) and target OS compatibility (Windows 7/8.1/x86) are reviewed.
