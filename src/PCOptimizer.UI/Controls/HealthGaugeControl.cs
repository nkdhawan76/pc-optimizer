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
        private double _displayScore = 100.0;
        private Color _arcColor = ThemePalette.SuccessGreen;
        private readonly Timer _animTimer;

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

            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += OnAnimTick;
        }

        public int Score
        {
            get { return _score; }
            set
            {
                int clamped = Math.Max(0, Math.Min(100, value));
                _score = clamped;
                _arcColor = _score >= 85
                    ? ThemePalette.SuccessGreen
                    : (_score >= 65 ? ThemePalette.WarningAmber : ThemePalette.DangerRed);
                if (Math.Abs(_displayScore - _score) > 0.2)
                {
                    if (!_animTimer.Enabled) _animTimer.Start();
                }
                else
                {
                    Invalidate();
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double diff = _score - _displayScore;
            if (Math.Abs(diff) < 0.3)
            {
                _displayScore = _score;
                _animTimer.Stop();
            }
            else
            {
                _displayScore += diff * 0.2;
            }
            Invalidate();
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

            float sweep = (float)(_displayScore / 100.0 * 270.0);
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
                    ((int)Math.Round(_displayScore)).ToString(CultureInfo.InvariantCulture) + "%",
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
