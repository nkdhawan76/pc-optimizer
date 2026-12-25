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

    /// <summary>
    /// Custom-drawn rounded button with smooth hover/press animations and zero Win32 default border artifacts.
    /// </summary>
    public sealed class ModernButton : Control
    {
        private ModernButtonVariant _variant = ModernButtonVariant.Primary;
        private bool _isHovered;
        private bool _isPressed;
        private float _hoverProgress;
        private readonly Timer _animTimer;

        public ModernButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);

            Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            Height = 36;
            AccessibleRole = AccessibleRole.PushButton;

            _animTimer = new Timer();
            _animTimer.Interval = 15;
            _animTimer.Tick += OnAnimationTick;
        }

        public ModernButtonVariant Variant
        {
            get { return _variant; }
            set { _variant = value; Invalidate(); }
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
            _isPressed = false;
            if (!_animTimer.Enabled) _animTimer.Start();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isPressed)
            {
                _isPressed = false;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
            {
                OnClick(EventArgs.Empty);
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            float target = _isHovered && Enabled ? 1f : 0f;
            float step = 0.16f;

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

            Color surfaceBack = ResolveOpaqueParentColor();
            g.Clear(surfaceBack);

            Color baseFill;
            Color hoverFill;
            Color pressFill;
            Color fore;
            Color border = Color.Transparent;

            if (!Enabled)
            {
                baseFill = Color.FromArgb(0xE8, 0xEE, 0xF6);
                hoverFill = baseFill;
                pressFill = baseFill;
                fore = ThemePalette.TextSecondary;
            }
            else if (_variant == ModernButtonVariant.Primary)
            {
                baseFill = ThemePalette.PrimaryBlue;
                hoverFill = ThemePalette.PrimaryHover;
                pressFill = Color.FromArgb(0x0A, 0x4F, 0xB3);
                fore = ThemePalette.White;
            }
            else if (_variant == ModernButtonVariant.Secondary)
            {
                baseFill = ThemePalette.LightBlue;
                hoverFill = Color.FromArgb(0xD8, 0xE8, 0xFF);
                pressFill = Color.FromArgb(0xC5, 0xDC, 0xFF);
                fore = ThemePalette.PrimaryBlue;
            }
            else
            {
                baseFill = ThemePalette.Surface;
                hoverFill = ThemePalette.HoverBlue;
                pressFill = ThemePalette.LightBlue;
                fore = ThemePalette.TextPrimary;
                border = ThemePalette.Border;
            }

            Color fill = _isPressed ? pressFill : InterpolateColor(baseFill, hoverFill, _hoverProgress);
            int yOffset = _isPressed ? 1 : 0;
            Rectangle rect = new Rectangle(1, 1 + yOffset, Width - 3, Height - 3 - yOffset);
            if (rect.Width <= 4 || rect.Height <= 4) return;

            using (GraphicsPath path = CreateRoundedRect(rect, 8))
            using (SolidBrush bg = new SolidBrush(fill))
            {
                g.FillPath(bg, path);
                if (border != Color.Transparent)
                {
                    using (Pen bPen = new Pen(border, 1f))
                    {
                        g.DrawPath(bPen, path);
                    }
                }
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                rect,
                fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private Color ResolveOpaqueParentColor()
        {
            Control current = Parent;
            while (current != null)
            {
                RoundedCardPanel card = current as RoundedCardPanel;
                if (card != null && card.CardBackColor.A == 255)
                {
                    return card.CardBackColor;
                }
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                {
                    return current.BackColor;
                }
                current = current.Parent;
            }
            return ThemePalette.Surface;
        }

        private static Color InterpolateColor(Color a, Color b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            int r = (int)(a.R + (b.R - a.R) * t);
            int gr = (int)(a.G + (b.G - a.G) * t);
            int bl = (int)(a.B + (b.B - a.B) * t);
            return Color.FromArgb(255, r, gr, bl);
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
