import crypto from "crypto";
import { config } from "../config";

export function hashLicenseKey(licenseKey: string): string {
  const normalized = licenseKey.trim().toUpperCase();
  const salt = crypto.createHash("sha256").update(config.licensePepper).digest();
  return crypto.scryptSync(normalized, salt, 64).toString("hex");
}

export function signEntitlementToken(payload: Record<string, unknown>): string {
  if (!config.tokenSigningSecret) {
    throw new Error("TOKEN_SIGNING_SECRET is not configured.");
  }
  const encoded = Buffer.from(JSON.stringify(payload), "utf8").toString("base64url");
  const sig = crypto.createHmac("sha256", config.tokenSigningSecret).update(encoded).digest("base64url");
  return `${encoded}.${sig}`;
}

export function verifyEntitlementToken(token: string): Record<string, unknown> | null {
  if (!config.tokenSigningSecret || !token || !token.includes(".")) {
    return null;
  }
  const [encoded, providedSig] = token.split(".", 2);
  const expectedSig = crypto.createHmac("sha256", config.tokenSigningSecret).update(encoded).digest("base64url");
  const a = Buffer.from(providedSig, "utf8");
  const b = Buffer.from(expectedSig, "utf8");
  if (a.length !== b.length || !crypto.timingSafeEqual(a, b)) {
    return null;
  }
  return JSON.parse(Buffer.from(encoded, "base64url").toString("utf8"));
}
