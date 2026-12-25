using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public class RoundedCardPanel : Panel
    {
        private int _cornerRadius = 12;
        private Color _cardBackColor = ThemePalette.Surface;
        private Color _borderColor = ThemePalette.Border;

        public RoundedCardPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Color.Transparent;
            Padding = new Padding(20);
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; Invalidate(); }
        }

        public Color CardBackColor
        {
            get { return _cardBackColor; }
            set { _cardBackColor = value; Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            if (Width <= 6 || Height <= 6)
            {
                return;
            }

            Rectangle shadowRect = new Rectangle(1, 2, Width - 3, Height - 4);
            Rectangle cardRect = new Rectangle(0, 0, Width - 3, Height - 4);

            using (GraphicsPath shadowPath = CreateRoundedPath(shadowRect, _cornerRadius))
            using (SolidBrush shadowBrush = new SolidBrush(ThemePalette.CardShadow))
            {
                e.Graphics.FillPath(shadowBrush, shadowPath);
            }

            using (GraphicsPath path = CreateRoundedPath(cardRect, _cornerRadius))
            using (SolidBrush fill = new SolidBrush(_cardBackColor))
            using (Pen border = new Pen(_borderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }
        }

        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
