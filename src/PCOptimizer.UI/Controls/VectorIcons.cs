using System.Drawing;
using System.Drawing.Drawing2D;

namespace PCOptimizer.UI.Controls
{
    public enum AppIconKind
    {
        Dashboard,
        Cleaner,
        Ram,
        Startup,
        Disk,
        Tools,
        License,
        Settings,
        Cpu,
        ShieldCheck
    }

    /// <summary>
    /// Crisp GDI+ vector icon renderer with uniform stroke weight and no text/emoji placeholders.
    /// </summary>
    public static class VectorIcons
    {
        public static void DrawIcon(Graphics g, AppIconKind kind, Rectangle bounds, Color color, float strokeWidth)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = bounds.X;
            float y = bounds.Y;
            float w = bounds.Width;
            float h = bounds.Height;

            using (Pen pen = new Pen(color, strokeWidth))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (kind)
                {
                    case AppIconKind.Dashboard:
                        float box = w * 0.36f;
                        float gap = w * 0.28f;
                        g.DrawRectangle(pen, x + w * 0.08f, y + h * 0.08f, box, box);
                        g.DrawRectangle(pen, x + w * 0.08f + box + gap * 0.5f, y + h * 0.08f, box, box);
                        g.DrawRectangle(pen, x + w * 0.08f, y + h * 0.08f + box + gap * 0.5f, box, box);
                        g.DrawRectangle(pen, x + w * 0.08f + box + gap * 0.5f, y + h * 0.08f + box + gap * 0.5f, box, box);
                        break;

                    case AppIconKind.Cleaner:
                        g.DrawLine(pen, x + w * 0.25f, y + h * 0.78f, x + w * 0.72f, y + h * 0.22f);
                        g.DrawArc(pen, x + w * 0.12f, y + h * 0.52f, w * 0.44f, h * 0.38f, 20, 160);
                        g.DrawLine(pen, x + w * 0.76f, y + h * 0.62f, x + w * 0.76f, y + h * 0.80f);
                        g.DrawLine(pen, x + w * 0.67f, y + h * 0.71f, x + w * 0.85f, y + h * 0.71f);
                        break;

                    case AppIconKind.Ram:
                    case AppIconKind.Cpu:
                        g.DrawRectangle(pen, x + w * 0.22f, y + h * 0.22f, w * 0.56f, h * 0.56f);
                        g.DrawRectangle(pen, x + w * 0.38f, y + h * 0.38f, w * 0.24f, h * 0.24f);
                        g.DrawLine(pen, x + w * 0.36f, y + h * 0.08f, x + w * 0.36f, y + h * 0.22f);
                        g.DrawLine(pen, x + w * 0.64f, y + h * 0.08f, x + w * 0.64f, y + h * 0.22f);
                        g.DrawLine(pen, x + w * 0.36f, y + h * 0.78f, x + w * 0.36f, y + h * 0.92f);
                        g.DrawLine(pen, x + w * 0.64f, y + h * 0.78f, x + w * 0.64f, y + h * 0.92f);
                        g.DrawLine(pen, x + w * 0.08f, y + h * 0.38f, x + w * 0.22f, y + h * 0.38f);
                        g.DrawLine(pen, x + w * 0.08f, y + h * 0.62f, x + w * 0.22f, y + h * 0.62f);
                        g.DrawLine(pen, x + w * 0.78f, y + h * 0.38f, x + w * 0.92f, y + h * 0.38f);
                        g.DrawLine(pen, x + w * 0.78f, y + h * 0.62f, x + w * 0.92f, y + h * 0.62f);
                        break;

                    case AppIconKind.Startup:
                        g.DrawArc(pen, x + w * 0.12f, y + h * 0.14f, w * 0.76f, h * 0.76f, 140, 260);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.54f, x + w * 0.74f, y + h * 0.30f);
                        break;

                    case AppIconKind.Disk:
                        g.DrawEllipse(pen, x + w * 0.10f, y + h * 0.10f, w * 0.80f, h * 0.80f);
                        g.DrawEllipse(pen, x + w * 0.38f, y + h * 0.38f, w * 0.24f, h * 0.24f);
                        g.DrawLine(pen, x + w * 0.50f, y + h * 0.10f, x + w * 0.50f, y + h * 0.38f);
                        break;

                    case AppIconKind.Tools:
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.30f, x + w * 0.86f, y + h * 0.30f);
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.70f, x + w * 0.86f, y + h * 0.70f);
                        g.DrawEllipse(pen, x + w * 0.26f, y + h * 0.20f, w * 0.20f, h * 0.20f);
                        g.DrawEllipse(pen, x + w * 0.54f, y + h * 0.60f, w * 0.20f, h * 0.20f);
                        break;

                    case AppIconKind.License:
                        g.DrawEllipse(pen, x + w * 0.12f, y + h * 0.26f, w * 0.40f, h * 0.40f);
                        g.DrawLine(pen, x + w * 0.52f, y + h * 0.46f, x + w * 0.88f, y + h * 0.46f);
                        g.DrawLine(pen, x + w * 0.74f, y + h * 0.46f, x + w * 0.74f, y + h * 0.64f);
                        g.DrawLine(pen, x + w * 0.88f, y + h * 0.46f, x + w * 0.88f, y + h * 0.60f);
                        break;

                    case AppIconKind.Settings:
                        g.DrawEllipse(pen, x + w * 0.32f, y + h * 0.32f, w * 0.36f, h * 0.36f);
                        g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                        break;

                    case AppIconKind.ShieldCheck:
                        PointF[] shield = new[]
                        {
                            new PointF(x + w * 0.50f, y + h * 0.08f),
                            new PointF(x + w * 0.86f, y + h * 0.22f),
                            new PointF(x + w * 0.80f, y + h * 0.64f),
                            new PointF(x + w * 0.50f, y + h * 0.90f),
                            new PointF(x + w * 0.20f, y + h * 0.64f),
                            new PointF(x + w * 0.14f, y + h * 0.22f)
                        };
                        g.DrawPolygon(pen, shield);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.50f, x + w * 0.46f, y + h * 0.62f);
                        g.DrawLine(pen, x + w * 0.46f, y + h * 0.62f, x + w * 0.68f, y + h * 0.38f);
                        break;
                }
            }
        }
    }
}
