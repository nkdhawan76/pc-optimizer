using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public sealed class MultiSeriesChartControl : Control
    {
        private readonly List<double> _cpuSamples = new List<double>();
        private readonly List<double> _ramSamples = new List<double>();
        private readonly List<double> _diskSamples = new List<double>();
        private const int MaxSamples = 60;

        public static readonly Color CpuColor = ThemePalette.PrimaryBlue;
        public static readonly Color RamColor = ThemePalette.SuccessGreen;
        public static readonly Color DiskColor = Color.FromArgb(0x8B, 0x5C, 0xF6);

        public MultiSeriesChartControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = ThemePalette.Surface;
        }

        public void AddSample(double cpuPercent, double ramPercent, double diskPercent)
        {
            Push(_cpuSamples, cpuPercent);
            Push(_ramSamples, ramPercent);
            Push(_diskSamples, diskPercent);
            Invalidate();
        }

        private static void Push(List<double> list, double value)
        {
            list.Add(Math.Max(0.0, Math.Min(100.0, value)));
            while (list.Count > MaxSamples)
            {
                list.RemoveAt(0);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Width <= 40 || Height <= 30) return;

            if (_cpuSamples.Count < 2)
            {
                using (Font f = new Font("Segoe UI", 9.2f, FontStyle.Regular))
                {
                    TextRenderer.DrawText(
                        g,
                        "Collecting live performance samples...",
                        f,
                        ClientRectangle,
                        ThemePalette.TextSecondary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                return;
            }

            int padLeft = 40;
            int padRight = 14;
            int padTop = 10;
            int padBottom = 22;

            Rectangle plot = new Rectangle(padLeft, padTop, Width - padLeft - padRight, Height - padTop - padBottom);
            if (plot.Width <= 10 || plot.Height <= 10) return;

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
                        new Rectangle(0, y - 8, padLeft - 6, 16),
                        ThemePalette.TextSecondary,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                }
            }

            DrawSeries(g, plot, _diskSamples, DiskColor, false);
            DrawSeries(g, plot, _cpuSamples, CpuColor, true);
            DrawSeries(g, plot, _ramSamples, RamColor, true);
        }

        private static void DrawSeries(Graphics g, Rectangle plot, List<double> samples, Color color, bool fillArea)
        {
            if (samples.Count < 2) return;

            PointF[] pts = new PointF[samples.Count];
            for (int i = 0; i < samples.Count; i++)
            {
                float x = plot.Left + (float)i / (samples.Count - 1) * plot.Width;
                float y = plot.Bottom - (float)(samples[i] / 100.0 * plot.Height);
                pts[i] = new PointF(x, y);
            }

            if (fillArea)
            {
                using (GraphicsPath fillPath = new GraphicsPath())
                {
                    fillPath.AddLines(pts);
                    fillPath.AddLine(pts[pts.Length - 1].X, plot.Bottom, pts[0].X, plot.Bottom);
                    fillPath.CloseFigure();

                    using (LinearGradientBrush fillBrush = new LinearGradientBrush(
                        plot,
                        Color.FromArgb(40, color),
                        Color.FromArgb(4, color),
                        90f))
                    {
                        g.FillPath(fillBrush, fillPath);
                    }
                }
            }

            using (Pen pen = new Pen(color, 2.1f))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, pts);
            }
        }
    }
}
