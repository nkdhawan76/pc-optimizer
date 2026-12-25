using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public sealed class SidebarButton : Control
    {
        private bool _isActive;
        private bool _isCollapsed;
        private bool _isHovered;
        private float _hoverProgress;
        private readonly Timer _animTimer;
        private readonly AppIconKind _iconKind;
        private readonly string _label;

        public SidebarButton(AppIconKind iconKind, string label)
        {
            _iconKind = iconKind;
            _label = label;

            Height = 40;
            Dock = DockStyle.Top;
            Cursor = Cursors.Hand;
            Text = label;

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += OnAnimationTick;
        }

        public string LabelText
        {
            get { return _label; }
        }

        public bool IsActive
        {
            get { return _isActive; }
            set { _isActive = value; Invalidate(); }
        }

        public bool IsCollapsed
        {
            get { return _isCollapsed; }
            set { _isCollapsed = value; Invalidate(); }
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

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            if (!_animTimer.Enabled) _animTimer.Start();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            if (!_animTimer.Enabled) _animTimer.Start();
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            float target = _isHovered ? 1f : 0f;
            float step = 0.18f;
            if (Math.Abs(_hoverProgress - target) <= step)
            {
                _hoverProgress = target;
                _animTimer.Stop();
            }
            else
            {
                _hoverProgress += _hoverProgress < target ? step : -step;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(ThemePalette.SidebarBackground);

            Color itemBack = _isActive
                ? ThemePalette.PrimaryBlue
                : Interpolate(ThemePalette.SidebarBackground, ThemePalette.HoverBlue, _hoverProgress);
            Color fg = _isActive ? ThemePalette.White : ThemePalette.TextPrimary;
            Color iconColor = _isActive ? ThemePalette.White : ThemePalette.TextSecondary;

            Rectangle pillRect = new Rectangle(12, 2, Width - 24, Height - 4);
            if (pillRect.Width > 8 && pillRect.Height > 8)
            {
                using (GraphicsPath path = CreateRounded(pillRect, 8))
                using (SolidBrush bg = new SolidBrush(itemBack))
                {
                    g.FillPath(bg, path);
                }
            }

            if (_isCollapsed)
            {
                Rectangle iconRect = new Rectangle((Width - 17) / 2, (Height - 17) / 2, 17, 17);
                VectorIcons.DrawIcon(g, _iconKind, iconRect, iconColor, 1.75f);
            }
            else
            {
                Rectangle iconRect = new Rectangle(24, (Height - 17) / 2, 17, 17);
                VectorIcons.DrawIcon(g, _iconKind, iconRect, iconColor, 1.75f);

                using (Font f = new Font("Segoe UI", 9.3f, _isActive ? FontStyle.Bold : FontStyle.Regular))
                {
                    Rectangle textRect = new Rectangle(50, 0, Width - 78, Height);
                    TextRenderer.DrawText(
                        g,
                        _label,
                        f,
                        textRect,
                        fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                if (_isActive)
                {
                    using (Pen chev = new Pen(ThemePalette.White, 1.8f))
                    {
                        chev.StartCap = LineCap.Round;
                        chev.EndCap = LineCap.Round;
                        int cx = Width - 26;
                        int cy = Height / 2;
                        g.DrawLine(chev, cx - 3, cy - 4, cx + 1, cy);
                        g.DrawLine(chev, cx + 1, cy, cx - 3, cy + 4);
                    }
                }
            }
        }

        private static Color Interpolate(Color a, Color b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return Color.FromArgb(
                255,
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        private static GraphicsPath CreateRounded(Rectangle rect, int radius)
        {
            int d = radius * 2;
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
