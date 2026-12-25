using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public enum ModernButtonVariant
    {
        Primary,
        Secondary,
        Subtle
    }

    public sealed class ModernButton : Button
    {
        private ModernButtonVariant _variant = ModernButtonVariant.Primary;
        private bool _isHovered;

        public ModernButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            Height = 36;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
        }

        public ModernButtonVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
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
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(Parent != null ? Parent.BackColor : ThemePalette.Surface);

            Color fill;
            Color fore;
            Color border = Color.Transparent;

            if (!Enabled)
            {
                fill = ThemePalette.Border;
                fore = ThemePalette.TextSecondary;
            }
            else if (_variant == ModernButtonVariant.Primary)
            {
                fill = _isHovered ? ThemePalette.PrimaryHover : ThemePalette.PrimaryBlue;
                fore = ThemePalette.White;
            }
            else if (_variant == ModernButtonVariant.Secondary)
            {
                fill = _isHovered ? Color.FromArgb(220, 234, 255) : ThemePalette.LightBlue;
                fore = ThemePalette.PrimaryBlue;
            }
            else
            {
                fill = _isHovered ? ThemePalette.HoverBlue : ThemePalette.Surface;
                fore = ThemePalette.TextPrimary;
                border = ThemePalette.Border;
            }

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CreateRoundedRect(rect, 8))
            using (SolidBrush bg = new SolidBrush(fill))
            {
                pevent.Graphics.FillPath(bg, path);
                if (border != Color.Transparent)
                {
                    using (Pen bPen = new Pen(border, 1f))
                    {
                        pevent.Graphics.DrawPath(bPen, path);
                    }
                }
            }

            TextRenderer.DrawText(
                pevent.Graphics,
                Text,
                Font,
                rect,
                fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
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
