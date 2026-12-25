import mongoose, { Schema, Document } from "mongoose";

export interface ISessionDocument extends Document {
  userId: string;
  refreshTokenHash: string;
  deviceId: string;
  ipAddress: string;
  userAgent: string;
  revokedAtUtc?: Date | null;
  expiresAtUtc: Date;
}

const SessionSchema = new Schema<ISessionDocument>(
  {
    userId: { type: String, required: true, index: true },
    refreshTokenHash: { type: String, required: true, index: true },
    deviceId: { type: String, default: "web" },
    ipAddress: { type: String, default: "" },
    userAgent: { type: String, default: "" },
    revokedAtUtc: { type: Date, default: null },
    expiresAtUtc: { type: Date, required: true, index: { expireAfterSeconds: 0 } }
  },
  { timestamps: true }
);

export const SessionModel = mongoose.model<ISessionDocument>("Session", SessionSchema);
