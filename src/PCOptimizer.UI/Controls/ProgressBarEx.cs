using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public class ProgressBarEx : Control
    {
        private double _value;
        private double _displayValue;
        private double _maximum = 100.0;
        private Color _fillColor = ThemePalette.PrimaryBlue;
        private Color _trackColor = ThemePalette.LightBlue;
        private readonly Timer _animTimer;

        public ProgressBarEx()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            Height = 10;

            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += OnAnimTick;
        }

        public double Value
        {
            get { return _value; }
            set
            {
                double clamped = Math.Max(0.0, Math.Min(_maximum, value));
                if (Math.Abs(_value - clamped) > 0.05)
                {
                    _value = clamped;
                    if (!_animTimer.Enabled) _animTimer.Start();
                }
            }
        }

        public double Maximum
        {
            get { return _maximum; }
            set { _maximum = value > 0 ? value : 100.0; Invalidate(); }
        }

        public Color FillColor
        {
            get { return _fillColor; }
            set { _fillColor = value; Invalidate(); }
        }

        public Color TrackColor
        {
            get { return _trackColor; }
            set { _trackColor = value; Invalidate(); }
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
            double diff = _value - _displayValue;
            if (Math.Abs(diff) < 0.25)
            {
                _displayValue = _value;
                _animTimer.Stop();
            }
            else
            {
                _displayValue += diff * 0.22;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            int radius = Math.Max(2, Height / 2);
            Rectangle trackRect = new Rectangle(0, 0, Width - 1, Height - 1);
            if (trackRect.Width <= 0 || trackRect.Height <= 0)
            {
                return;
            }

            using (GraphicsPath trackPath = CreateCapsule(trackRect, radius))
            using (SolidBrush trackBrush = new SolidBrush(_trackColor))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
            }

            double ratio = _maximum > 0 ? _displayValue / _maximum : 0.0;
            int fillWidth = (int)Math.Round(trackRect.Width * ratio);
            if (fillWidth > 2)
            {
                Rectangle fillRect = new Rectangle(0, 0, fillWidth, trackRect.Height);
                using (GraphicsPath fillPath = CreateCapsule(fillRect, Math.Min(radius, fillWidth / 2)))
                using (SolidBrush fillBrush = new SolidBrush(_fillColor))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }
            }
        }

        private static GraphicsPath CreateCapsule(Rectangle rect, int radius)
        {
            int d = Math.Max(1, radius * 2);
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
