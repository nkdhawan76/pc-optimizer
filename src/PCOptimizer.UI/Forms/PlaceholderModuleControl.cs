using System.Drawing;
using System.Windows.Forms;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class PlaceholderModuleControl : UserControl
    {
        public PlaceholderModuleControl(string title, string phaseLabel, string description)
        {
            BackColor = ThemePalette.Surface;
            Dock = DockStyle.Fill;
            Padding = new Padding(24);

            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 200;

            Label lblPhase = new Label();
            lblPhase.Text = phaseLabel;
            lblPhase.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblPhase.ForeColor = ThemePalette.PrimaryBlue;
            lblPhase.BackColor = ThemePalette.LightBlue;
            lblPhase.AutoSize = true;
            lblPhase.Padding = new Padding(8, 4, 8, 4);
            lblPhase.Location = new Point(22, 22);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 60);

            Label lblDesc = new Label();
            lblDesc.Text = description;
            lblDesc.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            lblDesc.ForeColor = ThemePalette.TextSecondary;
            lblDesc.Location = new Point(22, 98);
            lblDesc.Size = new Size(640, 70);

            card.Controls.Add(lblPhase);
            card.Controls.Add(lblTitle);
            card.Controls.Add(lblDesc);
            Controls.Add(card);
        }
    }
}
