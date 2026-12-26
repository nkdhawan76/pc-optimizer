using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public sealed class AreaLineChartControl : Control
    {
        private readonly List<double> _samples = new List<double>();
        private int _maxSamples = 60;
        private Color _lineColor = ThemePalette.PrimaryBlue;
        private bool _compactSparkline;

        public AreaLineChartControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = ThemePalette.Surface;
        }

        public Color LineColor
        {
            get { return _lineColor; }
            set { _lineColor = value; Invalidate(); }
        }

        public bool CompactSparkline
        {
            get { return _compactSparkline; }
            set { _compactSparkline = value; Invalidate(); }
        }

        public void AddSample(double percentValue)
        {
            double clamped = Math.Max(0.0, Math.Min(100.0, percentValue));
            _samples.Add(clamped);
            while (_samples.Count > _maxSamples)
            {
                _samples.RemoveAt(0);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Width <= 20 || Height <= 16) return;

            if (_samples.Count < 2)
            {
                if (!_compactSparkline)
                {
                    using (Font f = new Font("Segoe UI", 9f, FontStyle.Regular))
                    {
                        TextRenderer.DrawText(
                            g,
                            "Collecting live samples...",
                            f,
                            ClientRectangle,
                            ThemePalette.TextSecondary,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                }
                return;
            }

            int padLeft = _compactSparkline ? 2 : 36;
            int padRight = _compactSparkline ? 2 : 10;
            int padTop = _compactSparkline ? 4 : 10;
            int padBottom = _compactSparkline ? 4 : 22;

            Rectangle plot = new Rectangle(padLeft, padTop, Width - padLeft - padRight, Height - padTop - padBottom);
            if (plot.Width <= 10 || plot.Height <= 10) return;

            if (!_compactSparkline)
            {
                using (Pen gridPen = new Pen(ThemePalette.Border, 1f))
                using (Font axisFont = new Font("Segoe UI", 7.8f, FontStyle.Regular))
                {
                    gridPen.DashStyle = DashStyle.Dot;
                    int[] ticks = { 0, 25, 50, 75, 100 };
                    for (int i = 0; i < ticks.Length; i++)
                    {
                        int y = plot.Bottom - (int)Math.Round(plot.Height * (ticks[i] / 100.0));
                        g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                        TextRenderer.DrawText(
                            g,
                            ticks[i].ToString(CultureInfo.InvariantCulture) + "%",
                            axisFont,
                            new Rectangle(0, y - 8, padLeft - 4, 16),
                            ThemePalette.TextSecondary,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                    }
                }
            }

            PointF[] pts = new PointF[_samples.Count];
            for (int i = 0; i < _samples.Count; i++)
            {
                float x = plot.Left + (float)i / (_samples.Count - 1) * plot.Width;
                float y = plot.Bottom - (float)(_samples[i] / 100.0 * plot.Height);
                pts[i] = new PointF(x, y);
            }

            using (GraphicsPath fillPath = new GraphicsPath())
            {
                fillPath.AddLines(pts);
                fillPath.AddLine(pts[pts.Length - 1].X, plot.Bottom, pts[0].X, plot.Bottom);
                fillPath.CloseFigure();

                using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                    plot,
                    Color.FromArgb(65, _lineColor),
                    Color.FromArgb(5, _lineColor),
                    90f))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }

            using (Pen linePen = new Pen(_lineColor, _compactSparkline ? 1.8f : 2.2f))
            {
                linePen.LineJoin = LineJoin.Round;
                g.DrawLines(linePen, pts);
            }

            PointF last = pts[pts.Length - 1];
            using (SolidBrush dotBrush = new SolidBrush(_lineColor))
            {
                g.FillEllipse(dotBrush, last.X - 3f, last.Y - 3f, 6f, 6f);
            }
        }
    }
}
