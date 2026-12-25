using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public sealed class SidebarButton : Button
    {
        private bool _isActive;
        private bool _isCollapsed;
        private bool _isHovered;
        private readonly AppIconKind _iconKind;
        private readonly string _label;

        public SidebarButton(AppIconKind iconKind, string label)
        {
            _iconKind = iconKind;
            _label = label;

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Height = 44;
            Dock = DockStyle.Top;
            Cursor = Cursors.Hand;
            Text = label;

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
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

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(ThemePalette.SidebarBackground);

            Color itemBack = _isActive
                ? ThemePalette.LightBlue
                : (_isHovered ? ThemePalette.HoverBlue : ThemePalette.SidebarBackground);
            Color fg = _isActive ? ThemePalette.PrimaryBlue : ThemePalette.TextPrimary;
            Color iconColor = _isActive ? ThemePalette.PrimaryBlue : ThemePalette.TextSecondary;

            Rectangle pillRect = new Rectangle(10, 3, Width - 20, Height - 6);
            if (pillRect.Width > 8 && pillRect.Height > 8)
            {
                using (GraphicsPath path = CreateRounded(pillRect, 8))
                using (SolidBrush bg = new SolidBrush(itemBack))
                {
                    g.FillPath(bg, path);
                }
            }

            if (_isActive)
            {
                using (SolidBrush bar = new SolidBrush(ThemePalette.PrimaryBlue))
                {
                    g.FillRectangle(bar, 10, 10, 3, Height - 20);
                }
            }

            if (_isCollapsed)
            {
                Rectangle iconRect = new Rectangle((Width - 18) / 2, (Height - 18) / 2, 18, 18);
                VectorIcons.DrawIcon(g, _iconKind, iconRect, iconColor, 1.75f);
            }
            else
            {
                Rectangle iconRect = new Rectangle(22, (Height - 18) / 2, 18, 18);
                VectorIcons.DrawIcon(g, _iconKind, iconRect, iconColor, 1.75f);

                using (Font f = new Font("Segoe UI", 9.5f, _isActive ? FontStyle.Bold : FontStyle.Regular))
                {
                    Rectangle textRect = new Rectangle(50, 0, Width - 62, Height);
                    TextRenderer.DrawText(
                        g,
                        _label,
                        f,
                        textRect,
                        fg,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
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
