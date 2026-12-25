# Security Model

- **Least-Privilege Execution**: `app.manifest` requests `asInvoker` so the application runs as a standard user by default.
- **Explicit Elevation**: Administrative elevation will only be requested on demand in future phases for system-level operations (e.g., Windows Temp or HKLM startup entries).
- **Local-Only Logging**: Logs are stored locally in `%LocalAppData%\PCOptimizer\logs` without collecting personal file contents or sensitive user data.
