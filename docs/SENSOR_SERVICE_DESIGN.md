# Phase 2 Security Design — Read-Only Sensor Service

**Target Branch:** `integration/next`  
**Service Binary:** `PCOptimizer.SensorService.exe` (`.NET Framework 4.8`, separate `x86` and `x64` builds)  
**Pipe Name:** `\\.\pipe\PCOptimizer.SensorService.v1`  
**Status:** Approved with security hardening updates

---

## 1. Service Account & Mandatory Install Location

- **Account:** `LocalSystem` (`NT AUTHORITY\SYSTEM`).
- **Justification:**
  - `LibreHardwareMonitorLib` requires `SYSTEM` or Administrator privileges to open physical disk handles (`\\.\PhysicalDriveN`) for SATA/NVMe SMART health and temperature attributes.
  - Communicating with the optional `PawnIO` kernel driver (for CPU MSR temperatures/clocks/power and Motherboard Super I/O sensors) also requires elevated/system privileges.
  - `LocalSystem` avoids storing any user passwords and operates without user-profile credentials.
- **Mandatory `%ProgramFiles%` Install Path:**
  - The service **must always** install under `%ProgramFiles%\PC Optimizer\Service\PCOptimizer.SensorService.exe`, even if the user selects a custom or per-user folder for the main UI application. A `SYSTEM` service in a user-writable folder enables trivial local privilege escalation.
- **Read-Only Scope:** The service exposes **no** `LibreHardwareMonitor` control/write functions (`IControl`, fan, voltage, or clock writes). It never spawns child processes, never opens network listeners, and never writes to user directories.

---

## 2. Named Pipe ACL (Local-Only, Network Denied, No `CreateNewInstance`)

The named pipe server creates an explicit `PipeSecurity` DACL (no permissive default ACL):

| Principal / SID | Access Type | Rights | Purpose |
| --- | --- | --- | --- |
| `NT AUTHORITY\SYSTEM` (`S-1-5-18`) | Allow | `FullControl` | Service owner |
| `BUILTIN\Administrators` (`S-1-5-32-544`) | Allow | `FullControl` | Local admin diagnostics |
| `NT AUTHORITY\INTERACTIVE` (`S-1-5-4`) | Allow | `ReadData \| WriteData` (`ReadWrite` **without** `CreateNewInstance` or `WriteAttributes`) | Locally logged-on `asInvoker` UI sessions only |
| `NT AUTHORITY\NETWORK` (`S-1-5-2`) | **Deny** | `FullControl` | Blocks all SMB / remote network access |
| `NT AUTHORITY\ANONYMOUS LOGON` (`S-1-5-7`) | **Deny** | `FullControl` | Blocks anonymous/null-session access |

- **Critical:** `NT AUTHORITY\INTERACTIVE` must **never** be granted `PipeAccessRights.CreateNewInstance`. Effective ACLs are verified by automated tests.

---

## 3. Client & Server Identity Checks (Pipe Squatting & Impersonation Defense)

- **Server-Side (`CreateNamedPipe` P/Invoke):**
  - `.NET Framework 4.8` `NamedPipeServerStream` has no managed `FirstPipeInstance` option.
  - The service calls Win32 `CreateNamedPipe` (P/Invoke) with `FILE_FLAG_OVERLAPPED | FILE_FLAG_FIRST_PIPE_INSTANCE` (on the first instance) and `PIPE_REJECT_REMOTE_CLIENTS` (`0x00000008`), with a safe fallback omitting `PIPE_REJECT_REMOTE_CLIENTS` only if `ERROR_INVALID_PARAMETER` is returned on legacy Windows.
  - The resulting `SafePipeHandle` is wrapped in `NamedPipeServerStream`. If a squatter pre-created the pipe, `CreateNamedPipe` fails immediately instead of attaching to the attacker's pipe.
- **Client-Side (Impersonation Level & Owner Verification):**
  - The `asInvoker` UI connects using `TokenImpersonationLevel.Identification` (or lower, never `Impersonation` or `Delegation`), so a fake server cannot impersonate the user.
  - Before sending any request or trusting any response, the client verifies the pipe's security owner SID is `NT AUTHORITY\SYSTEM` (`S-1-5-18`) or `BUILTIN\Administrators` (`S-1-5-32-544`). If owned by any other account, the client immediately closes the handle and falls back to `N/A` / `asInvoker` mode.

---

## 4. Concurrency, Deadlines, Message Limits & Untrusted Parsing

- **Bounded Concurrency & Async I/O:**
  - Maximum **4** concurrent pipe instances/connections.
  - All I/O (`WaitForConnectionAsync`, `ReadAsync`, `WriteAsync`) is asynchronous with a **3,000 ms total deadline** per connection (`CancellationTokenSource`), ensuring one slow or stalled client never blocks other clients.
- **Size Limits:**
  - **Request (Server):** Hard cap of **256 bytes** (without buffering past 256 bytes).
  - **Response (Client):** Hard cap of **256 KB**.
- **Client Timeouts:**
  - Connect timeout: **500 ms** (fast fallback when service is absent/stopped).
  - Total R/W deadline: **3,000 ms**.
- **Rate Limiting:**
  - Server caches the latest `HardwareSensorSnapshot` and refreshes hardware at most once every **1,000 ms**.
- **Untrusted Input / Output Parsing:**
  - Server rejects oversized (> 256 bytes), non-UTF-8, invalid JSON, or unknown commands with `{"ok":false,"error":"INVALID_REQUEST"}` and closes the connection.
  - Client treats all server responses as untrusted: enforces the 256 KB cap, uses strict JSON parsing **without** type-name deserialization (no `SimpleTypeResolver` / `__type`), and validates numeric bounds.

---

## 5. Fixed Read-Only Requests

Only three fixed read-only commands are accepted:

1. `PING` — returns service version and liveness.
2. `GET_CAPABILITIES` — returns boolean flags (`ServiceRunning`, `PawnIODetected`, `StorageSmartAvailable`).
3. `GET_SNAPSHOT` — returns a sanitized `HardwareSensorSnapshot` (via `SensorValueSanitizer`: drive serials redacted, packed SMART `188`/`190`/`194` hidden, `0` power/temp without access -> `N/A`).

**Strictly Rejected:** File paths, registry keys, process IDs, shell commands, fan/voltage/clock writes, or raw driver IOCTL pass-throughs.

---

## 6. Folder Permissions, Quoted Service Path & DLL Hijacking

- **Install Directory:** `%ProgramFiles%\PC Optimizer\Service\PCOptimizer.SensorService.exe`.
- **Folder ACL:** Inherited `Program Files` permissions (`SYSTEM` and `Administrators` Full Control; `Users` Read & Execute only).
- **Quoted Service Path:** SCM `ImagePath` is always double-quoted:
  `"C:\Program Files\PC Optimizer\Service\PCOptimizer.SensorService.exe"`
- **DLL Hijacking Prevention:**
  - All service dependencies reside side-by-side in `%ProgramFiles%\PC Optimizer\Service\`.
  - At startup (before loading `LibreHardwareMonitorLib`), the service calls `SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_SYSTEM32 | LOAD_LIBRARY_SEARCH_APPLICATION_DIR)` with safe fallback for unpatched Windows 7.

---

## 7. Behaviour Without PawnIO, Without Service, and on Uninstall

- **Without PawnIO:** Service still exposes `Storage` temperatures, life %, and SMART attributes (via `LocalSystem`), plus `GPU`, `Memory`, and `CPU Load`. `CPU` temperatures/clocks/power and `Motherboard` Super I/O sensors report `N/A`.
- **Without Service (or Stopped):** The `asInvoker` UI times out in `<= 500 ms` and falls back to standard-user monitoring; unavailable sensors display `N/A`. No UAC prompts and no scare popups.
- **On Uninstall:** Uninstaller stops (`Stop-Service`) and deletes (`sc.exe delete`) the service before removing `Service\` binaries, leaving no orphaned SCM registration.

---

## 8. Manual Install, Verification & Removal Commands (Administrator PowerShell 5.1)

Use `New-Service` (rather than `sc.exe create`) so the quoted `BinaryPathName` is preserved reliably in Windows PowerShell 5.1:

```powershell
# 1. Copy x64 service binaries to mandatory %ProgramFiles% location
$svcDir = "$env:ProgramFiles\PC Optimizer\Service"
New-Item -ItemType Directory -Force -Path $svcDir | Out-Null
Copy-Item "src\PCOptimizer.SensorService\bin\x64\Release\*" $svcDir -Recurse -Force

# 2. Register and start the service (quoted BinaryPathName, LocalSystem)
New-Service -Name PCOptimizerSensorService `
  -BinaryPathName "`"$svcDir\PCOptimizer.SensorService.exe`"" `
  -DisplayName "PC Optimizer Sensor Service" `
  -StartupType Automatic
Start-Service PCOptimizerSensorService

# 3. Verify BINARY_PATH_NAME is quoted, account is LocalSystem, and state is RUNNING
sc.exe qc PCOptimizerSensorService
sc.exe query PCOptimizerSensorService

# 4. Stop and remove the service
Stop-Service PCOptimizerSensorService
sc.exe delete PCOptimizerSensorService
Remove-Item -Recurse -Force "$env:ProgramFiles\PC Optimizer\Service"
```

---

## 9. Local Threats & Mitigations

| Threat (Standard User / Local Malware) | Mitigation |
| --- | --- |
| Pipe name squatting before service starts | `FILE_FLAG_FIRST_PIPE_INSTANCE` via `CreateNamedPipe` + client verifies pipe owner SID is `SYSTEM` or `Administrators` |
| Fake server impersonating the user | Client connects with `TokenImpersonationLevel.Identification` |
| Standard user creating extra pipe instances | `INTERACTIVE` granted `ReadData \| WriteData` only — **no** `CreateNewInstance` |
| Remote/SMB pipe access | `PIPE_REJECT_REMOTE_CLIENTS` + explicit `Deny NETWORK` and `Deny ANONYMOUS LOGON` |
| Slow-loris / DoS via oversized or flooding clients | Max 4 instances, 3s total deadline with async cancellation, 256-byte request cap, 1s cached snapshot |
| Type-confusion / deserialization attack on client | Client uses strict JSON parsing without type-name deserialization + 256 KB cap |
| Privilege escalation via DLL hijacking or custom folder | Mandatory `%ProgramFiles%` read-only ACL, quoted `ImagePath`, `SetDefaultDllDirectories` |
| Hardware serial number leakage | `SensorValueSanitizer` redacts serial lines before serializing pipe responses |
