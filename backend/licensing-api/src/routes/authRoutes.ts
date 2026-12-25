import crypto from "crypto";
import { Router, Response } from "express";
import { ActivationAuditModel, LicenseModel } from "../models/License";
import { SubscriptionModel } from "../models/Plan";
import { SessionModel } from "../models/Session";
import { UserModel } from "../models/User";
import {
  AuthenticatedRequest,
  hashOpaqueToken,
  hashPassword,
  requireAuth,
  signAccessToken,
  verifyPassword,
  verifyTotp
} from "../security/auth";

export const authRouter = Router();

authRouter.post("/register", async (req, res: Response) => {
  const { fullName, email, password, confirmPassword, acceptTerms } = req.body || {};
  if (!fullName || !email || !password || password !== confirmPassword || !acceptTerms) {
    res.status(400).json({ message: "Valid name, email, matching passwords, and Terms consent are required." });
    return;
  }
  if (String(password).length < 8) {
    res.status(400).json({ message: "Password must be at least 8 characters." });
    return;
  }

  const normalizedEmail = String(email).trim().toLowerCase();
  const existing = await UserModel.findOne({ email: normalizedEmail }).lean();
  if (existing) {
    res.status(409).json({ message: "An account with this email already exists." });
    return;
  }

  const verificationToken = crypto.randomBytes(24).toString("hex");
  const user = await UserModel.create({
    fullName: String(fullName).trim(),
    email: normalizedEmail,
    passwordHash: hashPassword(password),
    role: "user",
    status: "active",
    emailVerified: false,
    verificationTokenHash: hashOpaqueToken(verificationToken),
    termsAcceptedAtUtc: new Date()
  });

  await ActivationAuditModel.create({ action: "register", licenseId: String(user._id), deviceId: "web", success: true });

  res.status(201).json({
    userId: String(user._id),
    email: user.email,
    fullName: user.fullName,
    role: user.role,
    emailVerified: user.emailVerified,
    message: "Account created. Verify your email address to complete setup."
  });
});

authRouter.post("/verify-email", async (req, res: Response) => {
  const { email, token } = req.body || {};
  if (!email || !token) {
    res.status(400).json({ message: "Email and verification token are required." });
    return;
  }
  const user = await UserModel.findOne({ email: String(email).trim().toLowerCase() });
  if (!user || user.verificationTokenHash !== hashOpaqueToken(String(token))) {
    res.status(400).json({ message: "Invalid verification token." });
    return;
  }
  user.emailVerified = true;
  user.verificationTokenHash = null;
  await user.save();
  res.json({ message: "Email verified successfully." });
});

authRouter.post("/login", async (req, res: Response) => {
  const { email, password, deviceId, mfaCode } = req.body || {};
  if (!email || !password) {
    res.status(400).json({ message: "Email and password are required." });
    return;
  }

  const user = await UserModel.findOne({ email: String(email).trim().toLowerCase() });
  if (!user || !verifyPassword(password, user.passwordHash)) {
    await ActivationAuditModel.create({ action: "login", deviceId: deviceId || "web", success: false, reason: "Invalid credentials" });
    res.status(401).json({ message: "Invalid email or password." });
    return;
  }

  if (user.status === "suspended") {
    res.status(403).json({ message: "Account is suspended." });
    return;
  }

  if (user.role === "admin" && user.mfaEnabled) {
    if (!mfaCode || !verifyTotp(user.mfaSecret || "", String(mfaCode))) {
      res.status(403).json({ mfaRequired: true, message: "Valid administrator MFA code is required." });
      return;
    }
  }

  const refreshToken = crypto.randomBytes(32).toString("hex");
  await SessionModel.create({
    userId: String(user._id),
    refreshTokenHash: hashOpaqueToken(refreshToken),
    deviceId: deviceId || "web",
    ipAddress: req.ip || "",
    userAgent: req.headers["user-agent"] || "",
    expiresAtUtc: new Date(Date.now() + 30 * 24 * 3600 * 1000)
  });

  const accessToken = signAccessToken({ userId: String(user._id), email: user.email, role: user.role });
  await ActivationAuditModel.create({ action: "login", licenseId: String(user._id), deviceId: deviceId || "web", success: true });

  res.json({
    accessToken,
    refreshToken,
    mustChangePassword: user.mustChangePassword,
    user: {
      id: String(user._id),
      fullName: user.fullName,
      email: user.email,
      role: user.role,
      status: user.status,
      emailVerified: user.emailVerified,
      createdAt: user.createdAt
    }
  });
});

authRouter.post("/refresh", async (req, res: Response) => {
  const { refreshToken } = req.body || {};
  if (!refreshToken) {
    res.status(400).json({ message: "refreshToken is required." });
    return;
  }

  const session = await SessionModel.findOne({ refreshTokenHash: hashOpaqueToken(String(refreshToken)), revokedAtUtc: null });
  if (!session || session.expiresAtUtc <= new Date()) {
    res.status(401).json({ message: "Invalid or expired session." });
    return;
  }

  const user = await UserModel.findById(session.userId);
  if (!user || user.status === "suspended") {
    res.status(403).json({ message: "Account inactive." });
    return;
  }

  // Rotate refresh token
  const nextRefresh = crypto.randomBytes(32).toString("hex");
  session.refreshTokenHash = hashOpaqueToken(nextRefresh);
  await session.save();

  const accessToken = signAccessToken({ userId: String(user._id), email: user.email, role: user.role });
  res.json({ accessToken, refreshToken: nextRefresh });
});

authRouter.post("/logout", async (req, res: Response) => {
  const { refreshToken } = req.body || {};
  if (refreshToken) {
    await SessionModel.updateOne({ refreshTokenHash: hashOpaqueToken(String(refreshToken)) }, { $set: { revokedAtUtc: new Date() } });
  }
  res.json({ message: "Logged out." });
});

authRouter.post("/forgot-password", async (req, res: Response) => {
  const { email } = req.body || {};
  if (email) {
    const user = await UserModel.findOne({ email: String(email).trim().toLowerCase() });
    if (user) {
      const resetToken = crypto.randomBytes(24).toString("hex");
      user.resetTokenHash = hashOpaqueToken(resetToken);
      user.resetTokenExpiresAtUtc = new Date(Date.now() + 3600 * 1000);
      await user.save();
    }
  }
  res.json({ message: "If an account exists for that email, password reset instructions have been issued." });
});

authRouter.post("/reset-password", async (req, res: Response) => {
  const { email, token, newPassword } = req.body || {};
  if (!email || !token || !newPassword || String(newPassword).length < 8) {
    res.status(400).json({ message: "Email, valid reset token, and 8+ char password are required." });
    return;
  }

  const user = await UserModel.findOne({ email: String(email).trim().toLowerCase() });
  if (!user || user.resetTokenHash !== hashOpaqueToken(String(token)) || !user.resetTokenExpiresAtUtc || user.resetTokenExpiresAtUtc <= new Date()) {
    res.status(400).json({ message: "Invalid or expired reset token." });
    return;
  }

  user.passwordHash = hashPassword(newPassword);
  user.resetTokenHash = null;
  user.resetTokenExpiresAtUtc = null;
  user.mustChangePassword = false;
  await user.save();
  await SessionModel.updateMany({ userId: String(user._id), revokedAtUtc: null }, { $set: { revokedAtUtc: new Date() } });

  res.json({ message: "Password reset complete. All active sessions have been revoked." });
});

authRouter.post("/change-password", requireAuth, async (req: AuthenticatedRequest, res: Response) => {
  const { currentPassword, newPassword } = req.body || {};
  if (!currentPassword || !newPassword || String(newPassword).length < 8) {
    res.status(400).json({ message: "Current password and 8+ char new password are required." });
    return;
  }

  const user = await UserModel.findById(req.authUser!.userId);
  if (!user || !verifyPassword(currentPassword, user.passwordHash)) {
    res.status(401).json({ message: "Current password is incorrect." });
    return;
  }

  user.passwordHash = hashPassword(newPassword);
  user.mustChangePassword = false;
  await user.save();
  await SessionModel.updateMany({ userId: String(user._id), revokedAtUtc: null }, { $set: { revokedAtUtc: new Date() } });
  res.json({ message: "Password updated successfully." });
});

authRouter.get("/me", requireAuth, async (req: AuthenticatedRequest, res: Response) => {
  const user = await UserModel.findById(req.authUser!.userId).lean();
  const sub = await SubscriptionModel.findOne({ userId: req.authUser!.userId, status: "active" }).lean();
  const licenses = await LicenseModel.find({ userId: req.authUser!.userId }).lean();

  res.json({
    user: {
      id: req.authUser!.userId,
      fullName: user?.fullName,
      email: user?.email,
      role: user?.role,
      status: user?.status,
      emailVerified: user?.emailVerified,
      createdAt: user?.createdAt
    },
    subscription: sub || { planCode: "free", status: "active" },
    licenseCount: licenses.length
  });
});
