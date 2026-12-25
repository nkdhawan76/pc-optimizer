import crypto from "crypto";
import { Router, Response } from "express";
import { ActivationAuditModel, LicenseModel } from "../models/License";
import { PaymentTransactionModel, PlanModel, SubscriptionModel } from "../models/Plan";
import { UserModel } from "../models/User";
import { AuthenticatedRequest, requireAuth, requireRole } from "../security/auth";
import { hashLicenseKey } from "../security/crypto";

export const adminRouter = Router();
adminRouter.use(requireAuth, requireRole(["admin", "developer"]));

adminRouter.get("/dashboard", async (_req: AuthenticatedRequest, res: Response) => {
  const [totalUsers, activeUsers, developerUsers, totalLicenses, activeLicenses, activeSubs, expiredSubs, paidTx] =
    await Promise.all([
      UserModel.countDocuments({}),
      UserModel.countDocuments({ status: "active" }),
      UserModel.countDocuments({ role: "developer" }),
      LicenseModel.countDocuments({}),
      LicenseModel.countDocuments({ status: "Active" }),
      SubscriptionModel.countDocuments({ status: "active" }),
      SubscriptionModel.countDocuments({ status: "expired" }),
      PaymentTransactionModel.find({ status: "paid" }).lean()
    ]);

  let activeDevices = 0;
  const allLicenses = await LicenseModel.find({ status: "Active" }).lean();
  for (const lic of allLicenses) {
    activeDevices += lic.activations.filter((a) => a.active).length;
  }

  const totalRevenue = paidTx.reduce((acc, tx) => acc + (tx.amount || 0), 0);

  res.json({
    totalUsers,
    activeUsers,
    proUsers: activeSubs,
    freeUsers: Math.max(0, totalUsers - activeSubs),
    developerUsers,
    totalLicenses,
    activeLicenses,
    activeSubscriptions: activeSubs,
    expiredSubscriptions: expiredSubs,
    activeDevices,
    totalRevenueInr: totalRevenue
  });
});

adminRouter.get("/users", async (req: AuthenticatedRequest, res: Response) => {
  const q = String(req.query.q || "").trim();
  const filter = q
    ? { $or: [{ email: { $regex: q, $options: "i" } }, { fullName: { $regex: q, $options: "i" } }] }
    : {};

  const users = await UserModel.find(filter)
    .select("fullName email role status emailVerified createdAt")
    .sort({ createdAt: -1 })
    .limit(100)
    .lean();

  res.json({ users });
});

adminRouter.patch("/users/:id", requireRole(["admin"]), async (req: AuthenticatedRequest, res: Response) => {
  const { status, role } = req.body || {};
  const user = await UserModel.findById(req.params.id);
  if (!user) {
    res.status(404).json({ message: "User not found." });
    return;
  }

  if (status && ["active", "suspended"].includes(status)) user.status = status;
  if (role && ["user", "developer", "admin"].includes(role)) user.role = role;
  await user.save();

  await ActivationAuditModel.create({
    action: "admin_action",
    licenseId: String(user._id),
    deviceId: "admin-panel",
    success: true,
    reason: `Updated user status=${user.status}, role=${user.role} by ${req.authUser!.email}`
  });

  res.json({ message: "User updated.", user: { id: user.id, status: user.status, role: user.role } });
});

adminRouter.get("/licenses", async (_req: AuthenticatedRequest, res: Response) => {
  const licenses = await LicenseModel.find({}).select("-keyHash").sort({ createdAt: -1 }).limit(100).lean();
  res.json({ licenses });
});

adminRouter.post("/licenses", requireRole(["admin"]), async (req: AuthenticatedRequest, res: Response) => {
  const { licenseType, maxDevices, durationDays, userId } = req.body || {};
  const validTypes = ["ProMonthly", "ProYearly", "ProLifetime"];
  if (!validTypes.includes(licenseType)) {
    res.status(400).json({ message: "Invalid licenseType." });
    return;
  }

  const rawKey = `PCO-${crypto.randomBytes(3).toString("hex").toUpperCase()}-${crypto.randomBytes(3).toString("hex").toUpperCase()}-${crypto.randomBytes(3).toString("hex").toUpperCase()}`;
  const expiresAtUtc = durationDays ? new Date(Date.now() + Number(durationDays) * 86400 * 1000) : null;

  const created = await LicenseModel.create({
    keyHash: hashLicenseKey(rawKey),
    userId: userId || null,
    licenseType,
    status: "Active",
    maxDevices: Number(maxDevices || 1),
    expiresAtUtc,
    assignedByAdminId: req.authUser!.userId
  });

  await ActivationAuditModel.create({
    action: "admin_action",
    licenseId: created.id,
    deviceId: "admin-panel",
    success: true,
    reason: `Generated ${licenseType} license by ${req.authUser!.email}`
  });

  res.status(201).json({
    id: created.id,
    licenseKeyOnce: rawKey,
    licenseType: created.licenseType,
    maxDevices: created.maxDevices,
    expiresAtUtc: created.expiresAtUtc
  });
});

adminRouter.patch("/licenses/:id", requireRole(["admin"]), async (req: AuthenticatedRequest, res: Response) => {
  const { status, maxDevices, extendDays } = req.body || {};
  const lic = await LicenseModel.findById(req.params.id);
  if (!lic) {
    res.status(404).json({ message: "License not found." });
    return;
  }

  if (status && ["Active", "Suspended", "Revoked", "Expired"].includes(status)) lic.status = status;
  if (maxDevices && Number(maxDevices) >= 1) lic.maxDevices = Number(maxDevices);
  if (extendDays && Number(extendDays) > 0) {
    const base = lic.expiresAtUtc && lic.expiresAtUtc > new Date() ? lic.expiresAtUtc.getTime() : Date.now();
    lic.expiresAtUtc = new Date(base + Number(extendDays) * 86400 * 1000);
  }
  await lic.save();

  await ActivationAuditModel.create({
    action: "admin_action",
    licenseId: lic.id,
    deviceId: "admin-panel",
    success: true,
    reason: `Patched license status=${lic.status} by ${req.authUser!.email}`
  });

  res.json({ message: "License updated." });
});

adminRouter.put("/plans/:code", requireRole(["admin"]), async (req: AuthenticatedRequest, res: Response) => {
  const { priceUsd, priceInr, durationDays, maxDevices, isActive } = req.body || {};
  const plan = await PlanModel.findOne({ code: req.params.code });
  if (!plan) {
    res.status(404).json({ message: "Plan not found." });
    return;
  }

  if (priceUsd !== undefined) plan.priceUsd = Number(priceUsd);
  if (priceInr !== undefined) plan.priceInr = Number(priceInr);
  if (durationDays !== undefined) plan.durationDays = durationDays === null ? null : Number(durationDays);
  if (maxDevices !== undefined) plan.maxDevices = Number(maxDevices);
  if (isActive !== undefined) plan.isActive = Boolean(isActive);
  await plan.save();

  res.json({ message: "Plan updated.", plan });
});

adminRouter.get("/audit-logs", async (_req: AuthenticatedRequest, res: Response) => {
  const logs = await ActivationAuditModel.find({}).sort({ createdAt: -1 }).limit(150).lean();
  res.json({ logs });
});
