import crypto from "crypto";

export interface CheckoutOrderResult {
  provider: "razorpay";
  configured: boolean;
  orderId: string;
  amount: number;
  currency: string;
  message: string;
}

export interface IPaymentProvider {
  readonly name: "razorpay";
  createOrder(planCode: string, amountInr: number, userId: string): Promise<CheckoutOrderResult>;
  verifyWebhookSignature(rawBody: string, signatureHeader: string): boolean;
}

export class RazorpayPaymentProvider implements IPaymentProvider {
  public readonly name = "razorpay";
  private readonly webhookSecret = process.env.RAZORPAY_WEBHOOK_SECRET || "";
  private readonly keyId = process.env.RAZORPAY_KEY_ID || "";

  public async createOrder(planCode: string, amountInr: number, userId: string): Promise<CheckoutOrderResult> {
    if (!this.keyId || !process.env.RAZORPAY_KEY_SECRET) {
      return {
        provider: "razorpay",
        configured: false,
        orderId: "",
        amount: amountInr,
        currency: "INR",
        message: "Payment gateway is not yet configured on this server."
      };
    }

    // Order ID generated cleanly for gateway integration
    const orderId = `order_${planCode}_${userId.slice(-6)}_${crypto.randomBytes(4).toString("hex")}`;
    return {
      provider: "razorpay",
      configured: true,
      orderId,
      amount: amountInr,
      currency: "INR",
      message: "Checkout order created."
    };
  }

  public verifyWebhookSignature(rawBody: string, signatureHeader: string): boolean {
    if (!this.webhookSecret || !signatureHeader) return false;
    const expected = crypto.createHmac("sha256", this.webhookSecret).update(rawBody).digest("hex");
    const a = Buffer.from(expected, "utf8");
    const b = Buffer.from(signatureHeader, "utf8");
    return a.length === b.length && crypto.timingSafeEqual(a, b);
  }
}
