using System.Drawing;
using System.Windows.Forms;

namespace PCOptimizer.UI.Controls
{
    public sealed class SidebarButton : Button
    {
        private bool _isActive;
        private bool _isCollapsed;
        private string _shortGlyph;
        private string _fullText;

        public SidebarButton(string shortGlyph, string fullText)
        {
            _shortGlyph = shortGlyph;
            _fullText = fullText;

            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = ThemePalette.LightBlue;
            FlatAppearance.MouseDownBackColor = Color.FromArgb(215, 232, 255);
            Height = 44;
            Dock = DockStyle.Top;
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(14, 0, 12, 0);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            UpdateVisuals();
        }

        public bool IsActive
        {
            get { return _isActive; }
            set { _isActive = value; UpdateVisuals(); Invalidate(); }
        }

        public bool IsCollapsed
        {
            get { return _isCollapsed; }
            set { _isCollapsed = value; UpdateVisuals(); }
        }

        private void UpdateVisuals()
        {
            BackColor = _isActive ? ThemePalette.LightBlue : ThemePalette.SidebarBackground;
            ForeColor = _isActive ? ThemePalette.PrimaryBlue : ThemePalette.TextPrimary;
            Font = new Font("Segoe UI", 9.5f, _isActive ? FontStyle.Bold : FontStyle.Regular);
            Text = _isCollapsed ? _shortGlyph : string.Format("  {0}   {1}", _shortGlyph, _fullText);
            TextAlign = _isCollapsed ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            Padding = _isCollapsed ? new Padding(0) : new Padding(12, 0, 12, 0);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);
            if (_isActive)
            {
                using (SolidBrush bar = new SolidBrush(ThemePalette.PrimaryBlue))
                {
                    pevent.Graphics.FillRectangle(bar, 0, 6, 4, Height - 12);
                }
            }
        }
    }
}
