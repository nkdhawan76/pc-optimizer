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

## 3. Sensor Matrix: `Sensor x (No Admin, Admin, Admin + PawnIO)`

Tested on: **Windows 11 Pro (64-bit)** — Desktop (`ASUS PRIME H310M-E R2.0`, `Intel Core i5-8500`, `16 GB RAM`, `NVIDIA GeForce GT 610` + `Intel(R) UHD Graphics 630`, `MATRIX 512 GB M.2` SSD + `ST1000DM010-2EP102` HDD).

> **Important Notes:**
> - **Zero (`0`) readings without access:** `LibreHardwareMonitorLib` reports `0` for `CPU Package/Cores/Memory/Platform [Power]` and `Intel(R) UHD Graphics 630 GPU Power` when MSR/driver access is unavailable. **In the PC Optimizer app, `0` readings for power or temperature without sensor/driver access must be treated as `N/A`**, never displayed as `0 W` or `0 °C`.
> - **32-bit Windows caveat:** Running the `x86` build on 64-bit Windows 11 tests WOW64 32-bit process behaviour only; **x86 on 64-bit Windows does NOT count as a 32-bit Windows test**. Native 32-bit Windows (Windows 7 / 8.1 / 10 x86) is `not tested`.
> - **Serial numbers:** All drive serial numbers are redacted/excluded.

| Hardware / Sensor Group | No Admin (`x64`) | No Admin (`x86`) | Admin (`x64`) | Admin (`x86`) | Admin + PawnIO (`x64`) | Admin + PawnIO (`x86`) |
| --- | --- | --- | --- | --- | --- | --- |
| **Motherboard (`ASUS PRIME H310M-E R2.0`)** — Fans, Voltages, Temps | `(No sensors exposed)` | `(No sensors exposed)` | `(No sensors exposed)` | `not tested` | `not tested` | `not tested` |
| **CPU (`Intel Core i5-8500`)** — Core & Total Load (`%`) | Works | Works | Works | `not tested` | `not tested` | `not tested` |
| **CPU (`Intel Core i5-8500`)** — Temperatures & TjMax Distance | `N/A` | `N/A` | `N/A` | `not tested` | `not tested` | `not tested` |
| **CPU (`Intel Core i5-8500`)** — Core Clocks (`MHz`) | `N/A` | `N/A` | `N/A` | `not tested` | `not tested` | `not tested` |
| **CPU (`Intel Core i5-8500`)** — Package/Cores/Memory/Platform Power | `0` *(treat as `N/A`)* | `0` *(treat as `N/A`)* | `0` *(treat as `N/A`)* | `not tested` | `not tested` | `not tested` |
| **Memory (`Total` & `Virtual`)** — Used, Available, Load (`%`) | Works | Works | Works | `not tested` | `not tested` | `not tested` |
| **RAM DIMM** — Temperature (`TSOD`) | Not exposed | Not exposed | Not exposed | `not tested` | `not tested` | `not tested` |
| **GPU (`NVIDIA GeForce GT 610`)** — Temp, Clocks, Core/Mem Load, VRAM | Works (`31°C`) | Works (`31°C`) | Works (`31°C`) | `not tested` | `not tested` | `not tested` |
| **GPU (`NVIDIA GeForce GT 610`)** — D3D Dedicated/Shared/Engine Load | Works | Not exposed | Works | `not tested` | `not tested` | `not tested` |
| **GPU (`Intel UHD Graphics 630`)** — D3D Shared Mem & 3D/Video Load | Works | Works | Works | `not tested` | `not tested` | `not tested` |
| **GPU (`Intel UHD Graphics 630`)** — `GPU Power` | `0` *(treat as `N/A`)* | `0` *(treat as `N/A`)* | `0` *(treat as `N/A`)* | `not tested` | `not tested` | `not tested` |
| **Storage (`MATRIX 512 GB M.2` SSD)** — Temp, Life (`99%`), Space, Activity | Not enumerated | Not enumerated | Works (`31°C`, `99%` life) | `not tested` | `not tested` | `not tested` |
| **Storage (`MATRIX 512 GB M.2` SSD)** — SMART Attributes | Not enumerated | Not enumerated | Works (15 attributes; Read/Write Rate `N/A`) | `not tested` | `not tested` | `not tested` |
| **Storage (`ST1000DM010-2EP102` HDD)** — Temp, Space, Power-On Hours, Activity | Not enumerated | Not enumerated | Works (`27°C`, `15549h`) | `not tested` | `not tested` | `not tested` |
| **Storage (`ST1000DM010-2EP102` HDD)** — SMART Attributes | Not enumerated | Not enumerated | Works (15 attributes; Read/Write Rate `N/A`) | `not tested` | `not tested` | `not tested` |
| **AMD CPU / Laptop Battery / Native 32-bit Windows (7/8.1/10)** | `not tested` | `not tested` | `not tested` | `not tested` | `not tested` | `not tested` |

### Key Conclusions from Observed Runs
1. **Storage & SMART require Administrator privileges, NOT PawnIO:** In `admin-nopawnio-x64.txt`, both the M.2 SSD (`MATRIX 512 GB M.2`) and SATA HDD (`ST1000DM010-2EP102`) exposed temperature, remaining life, power-on hours, space, activity, and SMART attribute tables without PawnIO.
2. **CPU Temperatures/Clocks/Power & Motherboard Super I/O require PawnIO:** Running as Administrator without PawnIO still leaves CPU temperatures/clocks at `N/A`, CPU power at `0` (treat as `N/A`), and Motherboard sensors unexposed.
3. **NVIDIA & Intel GPU + System RAM + CPU Load work without Admin or PawnIO:** Ideal for the standard `asInvoker` UI process.

*(Raw output text files are saved locally under `tools/SensorSpike/output/` and excluded from Git.)*

---

## 4. Commands for Remaining Admin & PawnIO Tests (User Action)

Run from the repository root (`C:\Users\Nikil Dhawan\Desktop\PC Optimizer`):

```powershell
# Admin without PawnIO (x86)
.\tools\SensorSpike\bin\x86\Release\SensorSpike.exe --out .\tools\SensorSpike\output\admin-nopawnio-x86.txt

# After creating a System Restore Point and installing PawnIO from https://pawnio.eu:
# Admin + PawnIO (x64 & x86)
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
