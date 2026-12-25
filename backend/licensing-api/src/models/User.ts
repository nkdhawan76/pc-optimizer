import mongoose, { Schema, Document } from "mongoose";

export type UserRole = "user" | "developer" | "admin";
export type UserStatus = "active" | "suspended" | "pending_verification";

export interface IUserDocument extends Document {
  fullName: string;
  email: string;
  passwordHash: string;
  role: UserRole;
  status: UserStatus;
  emailVerified: boolean;
  verificationTokenHash?: string | null;
  resetTokenHash?: string | null;
  resetTokenExpiresAtUtc?: Date | null;
  mfaEnabled: boolean;
  mfaSecret?: string | null;
  mustChangePassword: boolean;
  termsAcceptedAtUtc: Date;
  createdAt: Date;
}

const UserSchema = new Schema<IUserDocument>(
  {
    fullName: { type: String, required: true, trim: true },
    email: { type: String, required: true, unique: true, lowercase: true, trim: true, index: true },
    passwordHash: { type: String, required: true },
    role: { type: String, enum: ["user", "developer", "admin"], default: "user", index: true },
    status: { type: String, enum: ["active", "suspended", "pending_verification"], default: "active", index: true },
    emailVerified: { type: Boolean, default: false },
    verificationTokenHash: { type: String, default: null },
    resetTokenHash: { type: String, default: null },
    resetTokenExpiresAtUtc: { type: Date, default: null },
    mfaEnabled: { type: Boolean, default: false },
    mfaSecret: { type: String, default: null },
    mustChangePassword: { type: Boolean, default: false },
    termsAcceptedAtUtc: { type: Date, required: true }
  },
  { timestamps: true }
);

export const UserModel = mongoose.model<IUserDocument>("User", UserSchema);
