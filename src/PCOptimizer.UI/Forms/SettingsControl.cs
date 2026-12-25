using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class SettingsControl : UserControl
    {
        private readonly IAppLogger _logger;

        public SettingsControl(IAppLogger logger)
        {
            _logger = logger;
            BackColor = ThemePalette.Surface;
            Dock = DockStyle.Fill;
            Padding = new Padding(24);

            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 250;

            Label lblTitle = new Label();
            lblTitle.Text = "Application Settings & Diagnostics";
            lblTitle.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(22, 20);

            Label lblVersion = new Label();
            lblVersion.Text = string.Format(
                "Version: v0.1.0 (Phase 1 Core)  |  Process: {0}  |  Elevation: Standard User (Least-Privilege)",
                Environment.Is64BitProcess ? "64-bit (x64)" : "32-bit (x86)");
            lblVersion.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            lblVersion.ForeColor = ThemePalette.TextSecondary;
            lblVersion.AutoSize = true;
            lblVersion.Location = new Point(22, 60);

            Label lblLogTitle = new Label();
            lblLogTitle.Text = "Local Log Directory:";
            lblLogTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblLogTitle.ForeColor = ThemePalette.TextPrimary;
            lblLogTitle.AutoSize = true;
            lblLogTitle.Location = new Point(22, 102);

            Label lblLogPath = new Label();
            lblLogPath.Text = _logger.LogDirectory;
            lblLogPath.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            lblLogPath.ForeColor = ThemePalette.TextSecondary;
            lblLogPath.AutoSize = true;
            lblLogPath.Location = new Point(22, 126);

            Button btnOpenLogs = new Button();
            btnOpenLogs.Text = "Open Log Folder";
            btnOpenLogs.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnOpenLogs.ForeColor = ThemePalette.White;
            btnOpenLogs.BackColor = ThemePalette.PrimaryBlue;
            btnOpenLogs.FlatStyle = FlatStyle.Flat;
            btnOpenLogs.FlatAppearance.BorderSize = 0;
            btnOpenLogs.Size = new Size(140, 34);
            btnOpenLogs.Location = new Point(22, 166);
            btnOpenLogs.Cursor = Cursors.Hand;
            btnOpenLogs.Click += delegate
            {
                try
                {
                    if (!Directory.Exists(_logger.LogDirectory))
                    {
                        Directory.CreateDirectory(_logger.LogDirectory);
                    }
                    Process.Start("explorer.exe", _logger.LogDirectory);
                }
                catch (Exception ex)
                {
                    _logger.Error("SettingsControl", "Failed to open log directory.", ex);
                    MessageBox.Show("Unable to open log folder: " + ex.Message, "PC Optimizer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblVersion);
            card.Controls.Add(lblLogTitle);
            card.Controls.Add(lblLogPath);
            card.Controls.Add(btnOpenLogs);

            Controls.Add(card);
        }
    }
}
