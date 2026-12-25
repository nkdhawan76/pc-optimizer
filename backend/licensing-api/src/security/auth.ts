import crypto from "crypto";
import { Request, Response, NextFunction } from "express";
import { config } from "../config";
import { UserModel, UserRole } from "../models/User";

export interface AuthenticatedRequest extends Request {
  authUser?: {
    userId: string;
    email: string;
    role: UserRole;
    fullName: string;
  };
}

export function hashPassword(password: string): string {
  const salt = crypto.randomBytes(16).toString("hex");
  const derived = crypto.scryptSync(password, salt, 64).toString("hex");
  return `${salt}:${derived}`;
}

export function verifyPassword(password: string, storedHash: string): boolean {
  if (!storedHash || !storedHash.includes(":")) return false;
  const [salt, keyHex] = storedHash.split(":", 2);
  const derived = crypto.scryptSync(password, salt, 64);
  const expected = Buffer.from(keyHex, "hex");
  if (derived.length !== expected.length) return false;
  return crypto.timingSafeEqual(derived, expected);
}

export function hashOpaqueToken(token: string): string {
  return crypto.createHash("sha256").update(token).digest("hex");
}

export function signAccessToken(payload: { userId: string; email: string; role: UserRole }, ttlSeconds = 3600): string {
  if (!config.tokenSigningSecret) throw new Error("TOKEN_SIGNING_SECRET is not configured.");
  const exp = Math.floor(Date.now() / 1000) + ttlSeconds;
  const encoded = Buffer.from(JSON.stringify({ ...payload, exp }), "utf8").toString("base64url");
  const sig = crypto.createHmac("sha256", config.tokenSigningSecret).update(encoded).digest("base64url");
  return `${encoded}.${sig}`;
}

export function verifyAccessToken(token: string): { userId: string; email: string; role: UserRole; exp: number } | null {
  if (!config.tokenSigningSecret || !token || !token.includes(".")) return null;
  const [encoded, providedSig] = token.split(".", 2);
  const expectedSig = crypto.createHmac("sha256", config.tokenSigningSecret).update(encoded).digest("base64url");
  const a = Buffer.from(providedSig, "utf8");
  const b = Buffer.from(expectedSig, "utf8");
  if (a.length !== b.length || !crypto.timingSafeEqual(a, b)) return null;
  const claims = JSON.parse(Buffer.from(encoded, "base64url").toString("utf8"));
  if (!claims.exp || claims.exp < Math.floor(Date.now() / 1000)) return null;
  return claims;
}

export function verifyTotp(secretHex: string, code: string): boolean {
  if (!secretHex || !code || code.length !== 6) return false;
  const step = Math.floor(Date.now() / 30000);
  for (let delta = -1; delta <= 1; delta++) {
    const counter = Buffer.alloc(8);
    counter.writeUInt32BE(0, 0);
    counter.writeUInt32BE(step + delta, 4);
    const hmac = crypto.createHmac("sha1", Buffer.from(secretHex, "hex")).update(counter).digest();
    const offset = hmac[hmac.length - 1] & 0x0f;
    const bin =
      ((hmac[offset] & 0x7f) << 24) |
      ((hmac[offset + 1] & 0xff) << 16) |
      ((hmac[offset + 2] & 0xff) << 8) |
      (hmac[offset + 3] & 0xff);
    const otp = String(bin % 1000000).padStart(6, "0");
    if (otp === code) return true;
  }
  return false;
}

export async function requireAuth(req: AuthenticatedRequest, res: Response, next: NextFunction): Promise<void> {
  const header = req.headers.authorization || "";
  const token = header.startsWith("Bearer ") ? header.slice(7).trim() : "";
  const claims = verifyAccessToken(token);
  if (!claims) {
    res.status(401).json({ message: "Authentication required." });
    return;
  }

  const user = await UserModel.findById(claims.userId).lean();
  if (!user || user.status === "suspended") {
    res.status(403).json({ message: "Account is inactive or suspended." });
    return;
  }

  req.authUser = {
    userId: String(user._id),
    email: user.email,
    role: user.role,
    fullName: user.fullName
  };
  next();
}

export function requireRole(allowedRoles: UserRole[]) {
  return (req: AuthenticatedRequest, res: Response, next: NextFunction): void => {
    if (!req.authUser || !allowedRoles.includes(req.authUser.role)) {
      res.status(403).json({ message: "Insufficient permissions for this resource." });
      return;
    }
    next();
  };
}
