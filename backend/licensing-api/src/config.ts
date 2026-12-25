export interface PlanConfig {
  licenseType: "Free" | "ProMonthly" | "ProYearly" | "ProLifetime";
  enabled: boolean;
  priceUsd: number;
  maxDevices: number;
  durationDays: number | null;
}

export const config = {
  port: Number(process.env.PORT || 8443),
  mongoUri: process.env.MONGODB_URI || "mongodb://127.0.0.1:27017/pcoptimizer_licensing",
  tokenSigningSecret: process.env.TOKEN_SIGNING_SECRET || "",
  licensePepper: process.env.LICENSE_PEPPER || "",
  offlineGraceDays: Number(process.env.OFFLINE_GRACE_DAYS || 7),
  rateLimitWindowMs: Number(process.env.RATE_LIMIT_WINDOW_MS || 60000),
  rateLimitMaxRequests: Number(process.env.RATE_LIMIT_MAX_REQUESTS || 30),
  plans: {
    Free: { licenseType: "Free", enabled: true, priceUsd: 0, maxDevices: 0, durationDays: null },
    ProMonthly: { licenseType: "ProMonthly", enabled: true, priceUsd: 4.99, maxDevices: 1, durationDays: 30 },
    ProYearly: { licenseType: "ProYearly", enabled: true, priceUsd: 29.99, maxDevices: 1, durationDays: 365 },
    ProLifetime: { licenseType: "ProLifetime", enabled: true, priceUsd: 59.99, maxDevices: 1, durationDays: null }
  } as Record<string, PlanConfig>
};
