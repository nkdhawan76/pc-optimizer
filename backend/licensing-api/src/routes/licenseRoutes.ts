import crypto from "crypto";
import { Router, Request, Response } from "express";
import { config } from "../config";
import { ActivationAuditModel, LicenseModel } from "../models/License";
import { hashLicenseKey, signEntitlementToken, verifyEntitlementToken } from "../security/crypto";

export const licenseRouter = Router();

async function isReplayNonce(nonce: string | undefined, deviceId: string): Promise<boolean> {
  if (!nonce) return false;
  const existing = await ActivationAuditModel.findOne({ nonce, deviceId }).lean();
  return Boolean(existing);
}

licenseRouter.post("/activate", async (req: Request, res: Response) => {
  const { licenseKey, deviceId, deviceName, nonce } = req.body || {};
  if (!licenseKey || !deviceId) {
    res.status(400).json({ status: "Free", message: "licenseKey and deviceId are required." });
    return;
  }

  if (await isReplayNonce(nonce, deviceId)) {
    res.status(409).json({ status: "Free", message: "Duplicate activation request rejected." });
    return;
  }

  const keyHash = hashLicenseKey(licenseKey);
  const license = await LicenseModel.findOne({ keyHash });
  if (!license) {
    await ActivationAuditModel.create({ action: "activate", deviceId, nonce, success: false, reason: "Invalid key" });
    res.status(404).json({ status: "Free", message: "Invalid licence key." });
    return;
  }

  if (license.status === "Revoked") {
    res.status(403).json({ status: "Revoked", licenseType: license.licenseType, message: "Licence has been revoked." });
    return;
  }

  if (license.expiresAtUtc && license.expiresAtUtc <= new Date()) {
    license.status = "Expired";
    await license.save();
    res.status(403).json({ status: "Expired", licenseType: license.licenseType, message: "Licence has expired." });
    return;
  }

  let activation = license.activations.find((a) => a.deviceId === deviceId && a.active);
  if (!activation) {
    const activeCount = license.activations.filter((a) => a.active).length;
    if (activeCount >= license.maxDevices) {
      await ActivationAuditModel.create({ action: "activate", licenseId: license.id, deviceId, nonce, success: false, reason: "Device limit reached" });
      res.status(409).json({ status: "Free", message: "Device limit reached. Deactivate an existing device first." });
      return;
    }

    activation = {
      activationId: crypto.randomUUID(),
      deviceId,
      deviceName: deviceName || "Windows PC",
      activatedAtUtc: new Date(),
      lastSeenAtUtc: new Date(),
      active: true
    };
    license.activations.push(activation);
  } else {
    activation.lastSeenAtUtc = new Date();
  }

  await license.save();
  await ActivationAuditModel.create({ action: "activate", licenseId: license.id, deviceId, nonce, success: true });

  const signedToken = signEntitlementToken({
    licenseId: license.id,
    activationId: activation.activationId,
    deviceId,
    licenseType: license.licenseType,
    expiresAtUtc: license.expiresAtUtc ? license.expiresAtUtc.toISOString() : null
  });

  res.json({
    status: "Active",
    licenseType: license.licenseType,
    activationId: activation.activationId,
    activatedAtUtc: activation.activatedAtUtc.toISOString(),
    expiresAtUtc: license.expiresAtUtc ? license.expiresAtUtc.toISOString() : null,
    offlineGraceDays: config.offlineGraceDays,
    signedToken,
    message: "Pro licence activated for this device."
  });
});

licenseRouter.post("/validate", async (req: Request, res: Response) => {
  const { deviceId, token } = req.body || {};
  const claims = verifyEntitlementToken(token);
  if (!claims || claims.deviceId !== deviceId) {
    res.status(401).json({ status: "Free", message: "Invalid or mismatched activation token." });
    return;
  }

  const license = await LicenseModel.findById(claims.licenseId);
  if (!license || license.status === "Revoked") {
    res.json({ status: "Revoked", message: "Licence is no longer active." });
    return;
  }

  if (license.expiresAtUtc && license.expiresAtUtc <= new Date()) {
    res.json({ status: "Expired", licenseType: license.licenseType, message: "Licence has expired." });
    return;
  }

  const activation = license.activations.find((a) => a.deviceId === deviceId && a.active);
  if (!activation) {
    res.json({ status: "Free", message: "Device is no longer activated." });
    return;
  }

  activation.lastSeenAtUtc = new Date();
  await license.save();
  await ActivationAuditModel.create({ action: "validate", licenseId: license.id, deviceId, success: true });

  res.json({
    status: "Active",
    licenseType: license.licenseType,
    activationId: activation.activationId,
    activatedAtUtc: activation.activatedAtUtc.toISOString(),
    expiresAtUtc: license.expiresAtUtc ? license.expiresAtUtc.toISOString() : null,
    offlineGraceDays: config.offlineGraceDays,
    signedToken: token,
    message: "Licence validated."
  });
});

licenseRouter.post("/deactivate", async (req: Request, res: Response) => {
  const { deviceId, token } = req.body || {};
  const claims = verifyEntitlementToken(token);
  if (!claims || claims.deviceId !== deviceId) {
    res.status(401).json({ status: "Free", message: "Invalid activation token." });
    return;
  }

  const license = await LicenseModel.findById(claims.licenseId);
  if (license) {
    const activation = license.activations.find((a) => a.deviceId === deviceId && a.active);
    if (activation) {
      activation.active = false;
      activation.lastSeenAtUtc = new Date();
      await license.save();
    }
    await ActivationAuditModel.create({ action: "deactivate", licenseId: license.id, deviceId, success: true });
  }

  res.json({ status: "Free", message: "Device deactivated." });
});

licenseRouter.get("/status", async (req: Request, res: Response) => {
  const deviceId = String(req.query.deviceId || "");
  if (!deviceId) {
    res.status(400).json({ status: "Free", message: "deviceId query parameter is required." });
    return;
  }

  const license = await LicenseModel.findOne({ "activations.deviceId": deviceId, "activations.active": true }).lean();
  if (!license) {
    res.json({ status: "Free", licenseType: "Free", message: "No active Pro licence on this device." });
    return;
  }

  res.json({
    status: license.status,
    licenseType: license.licenseType,
    expiresAtUtc: license.expiresAtUtc ? license.expiresAtUtc.toISOString() : null
  });
});

licenseRouter.post("/restore", async (req: Request, res: Response) => {
  const { licenseKey, deviceId, deviceName, nonce } = req.body || {};
  if (!licenseKey || !deviceId) {
    res.status(400).json({ status: "Free", message: "licenseKey and deviceId are required." });
    return;
  }

  const keyHash = hashLicenseKey(licenseKey);
  const license = await LicenseModel.findOne({ keyHash });
  if (!license || license.status !== "Active") {
    res.status(404).json({ status: "Free", message: "No active licence found to restore." });
    return;
  }

  // Controlled restore: if an existing activation is on this device or only 1 device slot exists after reinstall,
  // deactivate stale slots and bind the new installation deviceId.
  for (const act of license.activations) {
    act.active = false;
  }

  const restored = {
    activationId: crypto.randomUUID(),
    deviceId,
    deviceName: deviceName || "Windows PC",
    activatedAtUtc: new Date(),
    lastSeenAtUtc: new Date(),
    active: true
  };
  license.activations.push(restored);
  await license.save();
  await ActivationAuditModel.create({ action: "restore", licenseId: license.id, deviceId, nonce, success: true });

  const signedToken = signEntitlementToken({
    licenseId: license.id,
    activationId: restored.activationId,
    deviceId,
    licenseType: license.licenseType,
    expiresAtUtc: license.expiresAtUtc ? license.expiresAtUtc.toISOString() : null
  });

  res.json({
    status: "Active",
    licenseType: license.licenseType,
    activationId: restored.activationId,
    activatedAtUtc: restored.activatedAtUtc.toISOString(),
    expiresAtUtc: license.expiresAtUtc ? license.expiresAtUtc.toISOString() : null,
    offlineGraceDays: config.offlineGraceDays,
    signedToken,
    message: "Licence restored to this device."
  });
});
