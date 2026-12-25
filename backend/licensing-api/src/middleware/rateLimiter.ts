import { Request, Response, NextFunction } from "express";
import { config } from "../config";

const buckets = new Map<string, { count: number; resetAt: number }>();

export function rateLimiter(req: Request, res: Response, next: NextFunction): void {
  const key = req.ip || "unknown";
  const now = Date.now();
  const current = buckets.get(key);

  if (!current || now > current.resetAt) {
    buckets.set(key, { count: 1, resetAt: now + config.rateLimitWindowMs });
    next();
    return;
  }

  if (current.count >= config.rateLimitMaxRequests) {
    res.status(429).json({ status: "Error", message: "Too many licensing requests. Please try again shortly." });
    return;
  }

  current.count += 1;
  next();
}
