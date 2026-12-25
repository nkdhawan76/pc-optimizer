# Security Policy — PC Optimizer

## Supported Versions

PC Optimizer is a free, open-source Windows desktop utility maintained by Nikhil Dhawan (DevSparks India). Security fixes target the latest release on the `main` branch.

## Security Principles

- **Least-Privilege Execution:** `app.manifest` requests `asInvoker` so PC Optimizer runs as a standard user by default.
- **No Silent Destructive Actions:** Junk Cleaner uses a scan-first, preview-before-delete workflow and enforces `ProtectedPathGuard` to exclude personal folders (`Documents`, `Desktop`, `Downloads`, `Pictures`), Windows system files, and browser credential/cookie stores.
- **Local-Only Storage:** Logs and cleanup history are stored locally in `%LOCALAPPDATA%\PCOptimizer` with no cloud upload or telemetry.
- **Verified Updates:** User-initiated updates in **Settings -> Software Update Center** query GitHub Releases over HTTPS and verify both SHA-256 checksums and Authenticode (`WinVerifyTrust`) signatures before offering to launch an installer.
- **No Secrets in Source Control:** Never commit `.env` files, `.pfx` certificates, private keys, or credentials.

## Reporting a Vulnerability

Please **do not** open a public GitHub issue for security vulnerabilities.

Instead, report vulnerabilities privately via GitHub Security Advisories:
<https://github.com/nkdhawan76/pc-optimizer/security/advisories/new>

Include steps to reproduce, affected version/architecture (`x86` or `x64`), and any relevant logs. We will acknowledge receipt and coordinate a fix before public disclosure.
