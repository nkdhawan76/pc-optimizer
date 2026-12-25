import mongoose, { Schema, Document } from "mongoose";

export interface IPlanDocument extends Document {
  code: "free" | "pro_monthly" | "pro_yearly" | "pro_lifetime";
  name: string;
  licenseType: "Free" | "ProMonthly" | "ProYearly" | "ProLifetime";
  priceUsd: number;
  priceInr: number;
  durationDays: number | null;
  maxDevices: number;
  includedFeatures: string[];
  isActive: boolean;
}

const PlanSchema = new Schema<IPlanDocument>(
  {
    code: { type: String, required: true, unique: true, index: true },
    name: { type: String, required: true },
    licenseType: { type: String, enum: ["Free", "ProMonthly", "ProYearly", "ProLifetime"], required: true },
    priceUsd: { type: Number, required: true, default: 0 },
    priceInr: { type: Number, required: true, default: 0 },
    durationDays: { type: Number, default: null },
    maxDevices: { type: Number, required: true, default: 1 },
    includedFeatures: { type: [String], default: [] },
    isActive: { type: Boolean, default: true }
  },
  { timestamps: true }
);

export const PlanModel = mongoose.model<IPlanDocument>("Plan", PlanSchema);

export interface ISubscriptionDocument extends Document {
  userId: string;
  planCode: string;
  licenseId?: string | null;
  status: "active" | "expired" | "cancelled" | "refunded";
  startedAtUtc: Date;
  expiresAtUtc?: Date | null;
  autoRenew: boolean;
}

const SubscriptionSchema = new Schema<ISubscriptionDocument>(
  {
    userId: { type: String, required: true, index: true },
    planCode: { type: String, required: true },
    licenseId: { type: String, default: null },
    status: { type: String, enum: ["active", "expired", "cancelled", "refunded"], default: "active", index: true },
    startedAtUtc: { type: Date, required: true },
    expiresAtUtc: { type: Date, default: null },
    autoRenew: { type: Boolean, default: false }
  },
  { timestamps: true }
);

export const SubscriptionModel = mongoose.model<ISubscriptionDocument>("Subscription", SubscriptionSchema);

export interface IPaymentTransactionDocument extends Document {
  provider: "razorpay" | "manual";
  providerOrderId: string;
  providerPaymentId?: string | null;
  userId: string;
  planCode: string;
  amount: number;
  currency: string;
  status: "created" | "paid" | "failed" | "refunded";
  webhookVerified: boolean;
}

const PaymentTransactionSchema = new Schema<IPaymentTransactionDocument>(
  {
    provider: { type: String, enum: ["razorpay", "manual"], required: true },
    providerOrderId: { type: String, required: true, unique: true, index: true },
    providerPaymentId: { type: String, default: null },
    userId: { type: String, required: true, index: true },
    planCode: { type: String, required: true },
    amount: { type: Number, required: true },
    currency: { type: String, required: true, default: "INR" },
    status: { type: String, enum: ["created", "paid", "failed", "refunded"], default: "created" },
    webhookVerified: { type: Boolean, default: false }
  },
  { timestamps: true }
);

export const PaymentTransactionModel = mongoose.model<IPaymentTransactionDocument>("PaymentTransaction", PaymentTransactionSchema);

export async function ensureDefaultPlans(): Promise<void> {
  const defaults = [
    {
      code: "free",
      name: "Free Edition",
      licenseType: "Free",
      priceUsd: 0,
      priceInr: 0,
      durationDays: null,
      maxDevices: 0,
      includedFeatures: ["Dashboard", "HealthCheck", "BasicJunkCleaner", "RamMonitor", "StartupView", "DiskBasic", "SystemTools"],
      isActive: true
    },
    {
      code: "pro_monthly",
      name: "Pro Monthly",
      licenseType: "ProMonthly",
      priceUsd: 4.99,
      priceInr: 399,
      durationDays: 30,
      maxDevices: 1,
      includedFeatures: ["Dashboard", "HealthCheck", "BasicJunkCleaner", "AdvancedJunkCleaner", "RamMonitor", "RamTrim", "StartupView", "StartupManage", "DiskBasic", "DiskDuplicates", "SystemTools"],
      isActive: true
    },
    {
      code: "pro_yearly",
      name: "Pro Yearly",
      licenseType: "ProYearly",
      priceUsd: 29.99,
      priceInr: 2499,
      durationDays: 365,
      maxDevices: 1,
      includedFeatures: ["Dashboard", "HealthCheck", "BasicJunkCleaner", "AdvancedJunkCleaner", "RamMonitor", "RamTrim", "StartupView", "StartupManage", "DiskBasic", "DiskDuplicates", "SystemTools"],
      isActive: true
    },
    {
      code: "pro_lifetime",
      name: "Pro Lifetime",
      licenseType: "ProLifetime",
      priceUsd: 59.99,
      priceInr: 4999,
      durationDays: null,
      maxDevices: 1,
      includedFeatures: ["Dashboard", "HealthCheck", "BasicJunkCleaner", "AdvancedJunkCleaner", "RamMonitor", "RamTrim", "StartupView", "StartupManage", "DiskBasic", "DiskDuplicates", "SystemTools"],
      isActive: true
    }
  ];

  for (const plan of defaults) {
    await PlanModel.updateOne({ code: plan.code }, { $setOnInsert: plan }, { upsert: true });
  }
}
