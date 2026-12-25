using System.Drawing;
using System.Windows.Forms;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class PlaceholderModuleControl : UserControl
    {
        public PlaceholderModuleControl(
            AppIconKind iconKind,
            string title,
            string phaseLabel,
            string description,
            string[] plannedCapabilities)
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

            TableLayoutPanel stack = new TableLayoutPanel();
            stack.Dock = DockStyle.Top;
            stack.AutoSize = true;
            stack.ColumnCount = 1;
            stack.RowCount = 2;
            stack.BackColor = Color.Transparent;

            RoundedCardPanel heroCard = new RoundedCardPanel();
            heroCard.Dock = DockStyle.Top;
            heroCard.Height = 164;
            heroCard.Margin = new Padding(0, 0, 0, 16);

            PictureBox iconBox = new PictureBox();
            iconBox.Size = new Size(44, 44);
            iconBox.Location = new Point(22, 22);
            iconBox.BackColor = ThemePalette.LightBlue;
            iconBox.Paint += delegate(object s, PaintEventArgs e)
            {
                VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle(11, 11, 22, 22), ThemePalette.PrimaryBlue, 1.8f);
            };

            Label lblPhase = new Label();
            lblPhase.Text = phaseLabel + "  •  COMING SOON";
            lblPhase.UseMnemonic = false;
            lblPhase.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            lblPhase.ForeColor = ThemePalette.PrimaryBlue;
            lblPhase.BackColor = ThemePalette.LightBlue;
            lblPhase.AutoSize = true;
            lblPhase.Padding = new Padding(8, 4, 8, 4);
            lblPhase.Location = new Point(80, 22);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(78, 52);

            Label lblDesc = new Label();
            lblDesc.Text = description;
            lblDesc.UseMnemonic = false;
            lblDesc.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            lblDesc.ForeColor = ThemePalette.TextSecondary;
            lblDesc.Location = new Point(22, 92);
            lblDesc.Size = new Size(760, 52);
            lblDesc.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            heroCard.Controls.Add(iconBox);
            heroCard.Controls.Add(lblPhase);
            heroCard.Controls.Add(lblTitle);
            heroCard.Controls.Add(lblDesc);
            stack.Controls.Add(heroCard);

            if (plannedCapabilities != null && plannedCapabilities.Length > 0)
            {
                RoundedCardPanel scopeCard = new RoundedCardPanel();
                scopeCard.Dock = DockStyle.Top;
                scopeCard.Height = 60 + plannedCapabilities.Length * 32;

                Label lblScopeTitle = new Label();
                lblScopeTitle.Text = "Planned Capabilities";
                lblScopeTitle.UseMnemonic = false;
                lblScopeTitle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                lblScopeTitle.ForeColor = ThemePalette.TextPrimary;
                lblScopeTitle.Dock = DockStyle.Top;
                lblScopeTitle.Height = 32;

                TableLayoutPanel list = new TableLayoutPanel();
                list.Dock = DockStyle.Fill;
                list.ColumnCount = 1;
                list.RowCount = plannedCapabilities.Length;

                for (int i = 0; i < plannedCapabilities.Length; i++)
                {
                    Label item = new Label();
                    item.Text = "•  " + plannedCapabilities[i];
                    item.UseMnemonic = false;
                    item.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
                    item.ForeColor = ThemePalette.TextSecondary;
                    item.Dock = DockStyle.Fill;
                    item.TextAlign = ContentAlignment.MiddleLeft;
                    list.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
                    list.Controls.Add(item, 0, i);
                }

                scopeCard.Controls.Add(list);
                scopeCard.Controls.Add(lblScopeTitle);
                stack.Controls.Add(scopeCard);
            }

            Controls.Add(stack);
        }
    }
}
