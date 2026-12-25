# Personal Edition & Trusted Distribution

## Product Identity & Privacy

- **Personal Utility**: Designed for individual Windows owners on Windows 7 SP1 through Windows 11 (`x86` and `x64`).
- **Offline-First**: No mandatory cloud account, no background telemetry, no advertising SDKs, and no automatic uploading of system reports.
- **Local Data**: Logs and settings remain in `%LocalAppData%\PCOptimizer`.

## Digital Code Signing

- `scripts/Sign-Artifacts.ps1` uses Windows SDK `signtool.exe` with `/fd SHA256` and RFC 3161 trusted timestamping (`/tr ... /td SHA256`), followed by `signtool verify /pa /v`.
- Private keys and `.pfx` files are never committed to Git. Production CI uses protected GitHub Secrets (`SIGNING_CERT_BASE64`, `SIGNING_CERT_PASSWORD`, `TIMESTAMP_URL`) and deletes temporary certificate files immediately after signing.
- If signing credentials are unavailable, the release workflow marks the release as an **Unsigned Development/Preview Build**.

## Smart Installer (`installer/setup-x86.iss`, `installer/setup-x64.iss`)

- Enforces `MinVersion=6.1sp1`.
- Enforces `ArchitecturesAllowed=x64` on the 64-bit installer so x64 builds cannot be installed on 32-bit Windows.
- Defaults to per-user installation (`PrivilegesRequired=lowest`) and offers all-users installation (`PrivilegesRequiredOverridesAllowed=dialog`) when administrator rights are available.
- Preserves user settings and logs in `%LocalAppData%\PCOptimizer` across upgrades.

## Software Update Center

- User-initiated checks against `https://api.github.com/repos/nkdhawan76/pc-optimizer/releases/latest` over TLS 1.2.
- Enforces trusted GitHub HTTPS hosts (`github.com/nkdhawan76/pc-optimizer/`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`).
- Prevents downgrades via `SemanticVersionComparer`.
- Verifies both **SHA-256** (`Sha256HashVerifier`) and **Authenticode** (`AuthenticodeSignatureVerifier` via `WinVerifyTrust`) before prompting the user to launch the installer.
