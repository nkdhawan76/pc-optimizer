using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public sealed class HealthGaugeControl : Control
    {
        private int _score = 100;
        private Color _arcColor = ThemePalette.SuccessGreen;

        public HealthGaugeControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = ThemePalette.Surface;
            Size = new Size(136, 136);
        }

        public int Score
        {
            get { return _score; }
            set
            {
                _score = Math.Max(0, Math.Min(100, value));
                _arcColor = _score >= 85
                    ? ThemePalette.SuccessGreen
                    : (_score >= 65 ? ThemePalette.WarningAmber : ThemePalette.DangerRed);
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int size = Math.Min(Width, Height) - 18;
            if (size <= 20) return;

            int x = (Width - size) / 2;
            int y = (Height - size) / 2;
            Rectangle arcRect = new Rectangle(x, y, size, size);

            using (Pen trackPen = new Pen(ThemePalette.Border, 10f))
            {
                trackPen.StartCap = LineCap.Round;
                trackPen.EndCap = LineCap.Round;
                g.DrawArc(trackPen, arcRect, 135, 270);
            }

            float sweep = (float)(_score / 100.0 * 270.0);
            if (sweep > 1f)
            {
                using (Pen fillPen = new Pen(_arcColor, 10f))
                {
                    fillPen.StartCap = LineCap.Round;
                    fillPen.EndCap = LineCap.Round;
                    g.DrawArc(fillPen, arcRect, 135, sweep);
                }
            }

            using (Font scoreFont = new Font("Segoe UI", 20f, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 8.2f, FontStyle.Regular))
            {
                Rectangle topRect = new Rectangle(x, y + size / 2 - 22, size, 30);
                Rectangle subRect = new Rectangle(x, y + size / 2 + 8, size, 18);

                TextRenderer.DrawText(
                    g,
                    _score.ToString(CultureInfo.InvariantCulture) + "%",
                    scoreFont,
                    topRect,
                    ThemePalette.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                TextRenderer.DrawText(
                    g,
                    "System Health",
                    subFont,
                    subRect,
                    ThemePalette.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
