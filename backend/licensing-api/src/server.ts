import path from "path";
import express from "express";
import helmet from "helmet";
import mongoose from "mongoose";
import { config } from "./config";
import { rateLimiter } from "./middleware/rateLimiter";
import { ensureDefaultPlans } from "./models/Plan";
import { adminRouter } from "./routes/adminRoutes";
import { authRouter } from "./routes/authRoutes";
import { licenseRouter } from "./routes/licenseRoutes";
import { plansAndDevicesRouter } from "./routes/planAndDeviceRoutes";

async function start(): Promise<void> {
  await mongoose.connect(config.mongoUri);
  await ensureDefaultPlans();

  const app = express();
  app.use(helmet());
  app.use(express.json({ limit: "64kb" }));

  app.use("/api/v1/auth", rateLimiter, authRouter);
  app.use("/api/v1/license", rateLimiter, licenseRouter);
  app.use("/api/v1", rateLimiter, plansAndDevicesRouter);
  app.use("/api/v1/admin", rateLimiter, adminRouter);

  const adminPanelDir = path.resolve(__dirname, "../../admin-panel");
  app.use("/admin", express.static(adminPanelDir));

  app.listen(config.port, () => {
    console.log(`PC Optimizer Licensing & Account API listening on port ${config.port}`);
  });
}

start().catch((err) => {
  console.error("Failed to start server:", err);
  process.exit(1);
});
