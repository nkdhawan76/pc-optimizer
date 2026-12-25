import mongoose, { Schema, Document } from "mongoose";

export interface IDeviceActivation {
  activationId: string;
  deviceId: string;
  deviceName: string;
  activatedAtUtc: Date;
  lastSeenAtUtc: Date;
  active: boolean;
}

export interface ILicenseDocument extends Document {
  keyHash: string;
  licenseType: "ProMonthly" | "ProYearly" | "ProLifetime";
  status: "Active" | "Expired" | "Revoked";
  maxDevices: number;
  expiresAtUtc: Date | null;
  activations: IDeviceActivation[];
}

const DeviceActivationSchema = new Schema<IDeviceActivation>(
  {
    activationId: { type: String, required: true },
    deviceId: { type: String, required: true },
    deviceName: { type: String, required: true },
    activatedAtUtc: { type: Date, required: true },
    lastSeenAtUtc: { type: Date, required: true },
    active: { type: Boolean, default: true }
  },
  { _id: false }
);

const LicenseSchema = new Schema<ILicenseDocument>(
  {
    keyHash: { type: String, required: true, unique: true, index: true },
    licenseType: { type: String, enum: ["ProMonthly", "ProYearly", "ProLifetime"], required: true },
    status: { type: String, enum: ["Active", "Expired", "Revoked"], default: "Active" },
    maxDevices: { type: Number, default: 1 },
    expiresAtUtc: { type: Date, default: null },
    activations: { type: [DeviceActivationSchema], default: [] }
  },
  { timestamps: true }
);

export const LicenseModel = mongoose.model<ILicenseDocument>("License", LicenseSchema);

export interface IActivationAuditLog extends Document {
  action: "activate" | "validate" | "deactivate" | "restore";
  licenseId?: string;
  deviceId: string;
  nonce?: string;
  success: boolean;
  reason?: string;
  createdAt: Date;
}

const AuditSchema = new Schema<IActivationAuditLog>(
  {
    action: { type: String, required: true },
    licenseId: { type: String },
    deviceId: { type: String, required: true },
    nonce: { type: String, index: true },
    success: { type: Boolean, required: true },
    reason: { type: String }
  },
  { timestamps: true }
);

export const ActivationAuditModel = mongoose.model<IActivationAuditLog>("ActivationAuditLog", AuditSchema);
