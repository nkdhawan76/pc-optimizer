# Device Licensing & Activation System

## Licence Tiers

- **Free**: Offline-first, no account required, works independently on any Windows PC.
- **Pro Monthly / Pro Yearly / Pro Lifetime**: 1 device activation by default, configurable pricing and offline grace period on the licensing backend.

## Privacy-Conscious Device Identification

- Uses an installation-generated 128-bit GUID stored via Windows DPAPI (`DataProtectionScope.CurrentUser`) in `%LocalAppData%\PCOptimizer\license\device.dat`.
- Does **not** use MAC addresses or invasive hardware serials, so normal hardware upgrades do not immediately invalidate a licence.
- Plaintext licence keys are never stored on disk; only DPAPI-protected signed entitlement tokens (`entitlement.dat`) are cached locally.

## Offline Behaviour

- Free edition features always work offline.
- Pro entitlements remain active offline for the configured `OfflineGraceDays` (default 7 days) since `LastVerifiedUtc`. Once the grace period or subscription expires, the app gracefully reverts to Free edition without locking users out of their files or Windows.

## Separate Backend (`backend/licensing-api`)

- **Stack**: Node.js, TypeScript, Express, Helmet, MongoDB (Mongoose).
- **Security**: `scrypt` hashed licence keys, HMAC-SHA256 signed entitlement tokens, rate limiting, replay nonce detection, and audit logging (`ActivationAuditLog`).
- **Endpoints**:
  - `POST /api/v1/license/activate`
  - `POST /api/v1/license/validate`
  - `POST /api/v1/license/deactivate`
  - `GET /api/v1/license/status`
  - `POST /api/v1/license/restore`
