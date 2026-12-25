import crypto from "crypto";
import mongoose from "mongoose";
import { config } from "./config";
import { UserModel } from "./models/User";
import { hashPassword } from "./security/auth";

async function bootstrapAdmin(): Promise<void> {
  const email = process.env.BOOTSTRAP_ADMIN_EMAIL;
  const password = process.env.BOOTSTRAP_ADMIN_PASSWORD;
  if (!email || !password) {
    throw new Error("BOOTSTRAP_ADMIN_EMAIL and BOOTSTRAP_ADMIN_PASSWORD must be set in environment.");
  }

  await mongoose.connect(config.mongoUri);

  const existingAdmin = await UserModel.findOne({ role: "admin" }).lean();
  if (existingAdmin) {
    console.log("Bootstrap disabled: an administrator account already exists.");
    await mongoose.disconnect();
    return;
  }

  const mfaSecret = crypto.randomBytes(20).toString("hex");
  await UserModel.create({
    fullName: "System Administrator",
    email: email.trim().toLowerCase(),
    passwordHash: hashPassword(password),
    role: "admin",
    status: "active",
    emailVerified: true,
    mfaEnabled: true,
    mfaSecret,
    mustChangePassword: true,
    termsAcceptedAtUtc: new Date()
  });

  console.log("Initial administrator created. Must change password on first login. MFA enabled.");
  await mongoose.disconnect();
}

bootstrapAdmin().catch((err) => {
  console.error("Bootstrap error:", err);
  process.exit(1);
});
