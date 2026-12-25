import express from "express";
import helmet from "helmet";
import mongoose from "mongoose";
import { config } from "./config";
import { rateLimiter } from "./middleware/rateLimiter";
import { licenseRouter } from "./routes/licenseRoutes";

async function start(): Promise<void> {
  await mongoose.connect(config.mongoUri);

  const app = express();
  app.use(helmet());
  app.use(express.json({ limit: "32kb" }));
  app.use("/api/v1/license", rateLimiter, licenseRouter);

  app.listen(config.port, () => {
    console.log(`PC Optimizer Licensing API listening on port ${config.port}`);
  });
}

start().catch((err) => {
  console.error("Failed to start licensing server:", err);
  process.exit(1);
});
