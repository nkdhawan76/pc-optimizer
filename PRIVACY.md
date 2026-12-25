# Privacy Policy — PC Optimizer

PC Optimizer is a free, open-source, offline-first Windows desktop utility maintained by Nikhil Dhawan (DevSparks India).

## 1. Data Collection & Telemetry

- **No accounts or login:** PC Optimizer does not require or support user accounts, sign-in, or cloud profiles.
- **No license servers:** PC Optimizer is free and open-source under the MIT License; it never contacts any licensing or activation server.
- **No telemetry or analytics:** The application does not collect, track, or transmit usage analytics, crash telemetry, hardware inventories, or system reports.
- **No advertising SDKs:** There are no ads, trackers, or third-party analytics libraries.

## 2. Local Storage on Your PC

All operational data stays strictly on your machine under `%LOCALAPPDATA%\PCOptimizer`:

- **Application logs:** `%LOCALAPPDATA%\PCOptimizer\logs\` (diagnostic events, cleanup actions, errors).
- **Cleanup history:** `%LOCALAPPDATA%\PCOptimizer\cleanup-history.json` (timestamps, recovered bytes, and processed file counts from Junk Cleaner runs).

You can inspect or delete these files at any time. The uninstaller preserves `%LOCALAPPDATA%\PCOptimizer` by default and prompts you if you also want to remove it.

## 3. Outbound Network Activity

By default, PC Optimizer makes **zero** background network requests.

The only outbound network activity in the application is **user-initiated** in **Settings -> Software Update Center**:

- Clicking **Check for Updates** sends an HTTPS `GET` request to the GitHub Releases API (`https://api.github.com/repos/nkdhawan76/pc-optimizer/releases/latest`) with a `PC-Optimizer-Updater/0.1` User-Agent header.
- Clicking **Download & Verify** downloads the selected release asset over HTTPS from `github.com` / `githubusercontent.com` into `%LOCALAPPDATA%\PCOptimizer\updates\` and verifies its SHA-256 hash and Authenticode signature before offering to launch it.

Standard HTTPS server access logs (such as your IP address and User-Agent) are governed by GitHub's Privacy Statement when you trigger an update check.

## 4. Safety Guarantees for Local Files

- Junk Cleaner never deletes personal folders (`Documents`, `Desktop`, `Downloads`, `Pictures`), system files, or browser credential/cookie databases (`ProtectedPathGuard`).
- System Tools, Disk Analyzer, Startup Manager, and RAM Optimizer operate strictly on your local Windows system without uploading any data.
