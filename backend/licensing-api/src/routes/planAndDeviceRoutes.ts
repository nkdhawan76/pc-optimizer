import { Router, Request, Response } from "express";
import { ActivationAuditModel, LicenseModel } from "../models/License";
import { PaymentTransactionModel, PlanModel, SubscriptionModel } from "../models/Plan";
import { RazorpayPaymentProvider } from "../payments/PaymentProvider";
import { AuthenticatedRequest, requireAuth } from "../security/auth";

export const plansAndDevicesRouter = Router();
const paymentProvider = new RazorpayPaymentProvider();

plansAndDevicesRouter.get("/plans", async (_req: Request, res: Response) => {
  const plans = await PlanModel.find({ isActive: true }).sort({ priceUsd: 1 }).lean();
  res.json({ plans });
});

plansAndDevicesRouter.get("/devices", requireAuth, async (req: AuthenticatedRequest, res: Response) => {
  const licenses = await LicenseModel.find({ userId: req.authUser!.userId }).lean();
  const devices: Array<Record<string, unknown>> = [];

  for (const lic of licenses) {
    for (const act of lic.activations) {
      if (act.active) {
        devices.push({
          activationId: act.activationId,
          deviceId: act.deviceId,
          deviceName: act.deviceName,
          licenseId: String(lic._id),
          licenseType: lic.licenseType,
          activatedAtUtc: act.activatedAtUtc,
          lastSeenAtUtc: act.lastSeenAtUtc
        });
      }
    }
  }

  res.json({ devices });
});

plansAndDevicesRouter.delete("/devices/:id", requireAuth, async (req: AuthenticatedRequest, res: Response) => {
  const targetId = String(req.params.id || "");
  const licenses = await LicenseModel.find({ userId: req.authUser!.userId });
  let removed = false;

  for (const lic of licenses) {
    for (const act of lic.activations) {
      if (act.active && (act.activationId === targetId || act.deviceId === targetId)) {
        act.active = false;
        act.lastSeenAtUtc = new Date();
        removed = true;
      }
    }
    if (removed) {
      await lic.save();
      await ActivationAuditModel.create({ action: "deactivate", licenseId: lic.id, deviceId: targetId, success: true });
      break;
    }
  }

  if (!removed) {
    res.status(404).json({ message: "Active device not found for this account." });
    return;
  }

  res.json({ message: "Device deactivated." });
});

plansAndDevicesRouter.post("/payments/checkout", requireAuth, async (req: AuthenticatedRequest, res: Response) => {
  const { planCode } = req.body || {};
  const plan = await PlanModel.findOne({ code: String(planCode || ""), isActive: true }).lean();
  if (!plan || plan.code === "free") {
    res.status(400).json({ message: "Valid paid planCode is required." });
    return;
  }

  const order = await paymentProvider.createOrder(plan.code, plan.priceInr, req.authUser!.userId);
  if (!order.configured) {
    res.status(503).json(order);
    return;
  }

  await PaymentTransactionModel.create({
    provider: order.provider,
    providerOrderId: order.orderId,
    userId: req.authUser!.userId,
    planCode: plan.code,
    amount: plan.priceInr,
    currency: order.currency,
    status: "created",
    webhookVerified: false
  });

  res.json(order);
});

plansAndDevicesRouter.post("/payments/webhook/:provider", async (req: Request, res: Response) => {
  const sig = String(req.headers["x-razorpay-signature"] || "");
  const rawBody = JSON.stringify(req.body || {});
  if (!paymentProvider.verifyWebhookSignature(rawBody, sig)) {
    res.status(401).json({ message: "Invalid webhook signature." });
    return;
  }

  const { event, orderId, paymentId } = req.body || {};
  const tx = await PaymentTransactionModel.findOne({ providerOrderId: String(orderId || "") });
  if (!tx) {
    res.status(404).json({ message: "Transaction not found." });
    return;
  }

  if (event === "payment.captured" && tx.status !== "paid") {
    tx.status = "paid";
    tx.providerPaymentId = paymentId || null;
    tx.webhookVerified = true;
    await tx.save();

    const plan = await PlanModel.findOne({ code: tx.planCode }).lean();
    const expiresAt = plan?.durationDays ? new Date(Date.now() + plan.durationDays * 86400 * 1000) : null;
    await SubscriptionModel.create({
      userId: tx.userId,
      planCode: tx.planCode,
      status: "active",
      startedAtUtc: new Date(),
      expiresAtUtc: expiresAt,
      autoRenew: false
    });
    await ActivationAuditModel.create({ action: "payment", licenseId: tx.id, deviceId: "webhook", success: true });
  } else if (event === "refund.processed") {
    tx.status = "refunded";
    await tx.save();
    await SubscriptionModel.updateMany({ userId: tx.userId, planCode: tx.planCode, status: "active" }, { $set: { status: "refunded" } });
  }

  res.json({ received: true });
});
