using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class SettingsControl : UserControl
    {
        private readonly IAppLogger _logger;
        private readonly IUpdateService _updateService;

        private Label _lblUpdateStatus;
        private TextBox _txtReleaseNotes;
        private Button _btnCheckUpdates;
        private Button _btnDownloadInstall;
        private ProgressBarEx _prgDownload;
        private UpdateReleaseInfo _pendingRelease;

        public SettingsControl(IAppLogger logger, IUpdateService updateService)
        {
            if (logger == null) throw new ArgumentNullException("logger");
            if (updateService == null) throw new ArgumentNullException("updateService");

            _logger = logger;
            _updateService = updateService;

            BackColor = ThemePalette.Surface;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24);

            BuildLayout();
        }

        private void BuildLayout()
        {
            TableLayoutPanel stack = new TableLayoutPanel();
            stack.Dock = DockStyle.Top;
            stack.AutoSize = true;
            stack.ColumnCount = 1;
            stack.RowCount = 2;
            stack.BackColor = Color.Transparent;

            stack.Controls.Add(BuildDiagnosticsCard());
            stack.Controls.Add(BuildUpdateCenterCard());

            Controls.Add(stack);
        }

        private RoundedCardPanel BuildDiagnosticsCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 230;
            card.Margin = new Padding(0, 0, 0, 16);

            Label lblTitle = new Label();
            lblTitle.Text = "Application Settings & Privacy";
            lblTitle.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(22, 20);

            Label lblVersion = new Label();
            lblVersion.Text = string.Format(
                "Version: v{0}  |  Process: {1}  |  Offline-First (No cloud account or background tracking)",
                _updateService.CurrentVersion,
                Environment.Is64BitProcess ? "64-bit (x64)" : "32-bit (x86)");
            lblVersion.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            lblVersion.ForeColor = ThemePalette.TextSecondary;
            lblVersion.AutoSize = true;
            lblVersion.Location = new Point(22, 56);

            Label lblLogTitle = new Label();
            lblLogTitle.Text = "Local Log Directory:";
            lblLogTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblLogTitle.ForeColor = ThemePalette.TextPrimary;
            lblLogTitle.AutoSize = true;
            lblLogTitle.Location = new Point(22, 96);

            Label lblLogPath = new Label();
            lblLogPath.Text = _logger.LogDirectory;
            lblLogPath.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            lblLogPath.ForeColor = ThemePalette.TextSecondary;
            lblLogPath.AutoSize = true;
            lblLogPath.Location = new Point(22, 120);

            Button btnOpenLogs = new Button();
            btnOpenLogs.Text = "Open Log Folder";
            btnOpenLogs.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btnOpenLogs.ForeColor = ThemePalette.White;
            btnOpenLogs.BackColor = ThemePalette.PrimaryBlue;
            btnOpenLogs.FlatStyle = FlatStyle.Flat;
            btnOpenLogs.FlatAppearance.BorderSize = 0;
            btnOpenLogs.Size = new Size(140, 34);
            btnOpenLogs.Location = new Point(22, 158);
            btnOpenLogs.Cursor = Cursors.Hand;
            btnOpenLogs.Click += delegate { OpenLogFolder(); };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblVersion);
            card.Controls.Add(lblLogTitle);
            card.Controls.Add(lblLogPath);
            card.Controls.Add(btnOpenLogs);
            return card;
        }

        private RoundedCardPanel BuildUpdateCenterCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 290;

            Label lblTitle = new Label();
            lblTitle.Text = "Software Update Center";
            lblTitle.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(22, 20);

            _lblUpdateStatus = new Label();
            _lblUpdateStatus.Text = "Updates are user-initiated over HTTPS with SHA-256 and Authenticode verification.";
            _lblUpdateStatus.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _lblUpdateStatus.ForeColor = ThemePalette.TextSecondary;
            _lblUpdateStatus.AutoSize = true;
            _lblUpdateStatus.Location = new Point(22, 54);

            _btnCheckUpdates = new Button();
            _btnCheckUpdates.Text = "Check for Updates";
            _btnCheckUpdates.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnCheckUpdates.ForeColor = ThemePalette.White;
            _btnCheckUpdates.BackColor = ThemePalette.PrimaryBlue;
            _btnCheckUpdates.FlatStyle = FlatStyle.Flat;
            _btnCheckUpdates.FlatAppearance.BorderSize = 0;
            _btnCheckUpdates.Size = new Size(150, 34);
            _btnCheckUpdates.Location = new Point(22, 88);
            _btnCheckUpdates.Cursor = Cursors.Hand;
            _btnCheckUpdates.Click += delegate { CheckForUpdatesAsync(); };

            _btnDownloadInstall = new Button();
            _btnDownloadInstall.Text = "Download & Verify";
            _btnDownloadInstall.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnDownloadInstall.ForeColor = ThemePalette.PrimaryBlue;
            _btnDownloadInstall.BackColor = ThemePalette.LightBlue;
            _btnDownloadInstall.FlatStyle = FlatStyle.Flat;
            _btnDownloadInstall.FlatAppearance.BorderSize = 0;
            _btnDownloadInstall.Size = new Size(150, 34);
            _btnDownloadInstall.Location = new Point(184, 88);
            _btnDownloadInstall.Cursor = Cursors.Hand;
            _btnDownloadInstall.Enabled = false;
            _btnDownloadInstall.Click += delegate { DownloadAndInstallAsync(); };

            _prgDownload = new ProgressBarEx();
            _prgDownload.Location = new Point(22, 134);
            _prgDownload.Size = new Size(620, 10);
            _prgDownload.Visible = false;

            _txtReleaseNotes = new TextBox();
            _txtReleaseNotes.Multiline = true;
            _txtReleaseNotes.ReadOnly = true;
            _txtReleaseNotes.ScrollBars = ScrollBars.Vertical;
            _txtReleaseNotes.BorderStyle = BorderStyle.FixedSingle;
            _txtReleaseNotes.BackColor = ThemePalette.Surface;
            _txtReleaseNotes.ForeColor = ThemePalette.TextPrimary;
            _txtReleaseNotes.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _txtReleaseNotes.Location = new Point(22, 156);
            _txtReleaseNotes.Size = new Size(620, 106);
            _txtReleaseNotes.Text = "Click 'Check for Updates' to query GitHub Releases.";

            card.Controls.Add(lblTitle);
            card.Controls.Add(_lblUpdateStatus);
            card.Controls.Add(_btnCheckUpdates);
            card.Controls.Add(_btnDownloadInstall);
            card.Controls.Add(_prgDownload);
            card.Controls.Add(_txtReleaseNotes);
            return card;
        }

        private void OpenLogFolder()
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
        }

        private void CheckForUpdatesAsync()
        {
            _btnCheckUpdates.Enabled = false;
            _btnDownloadInstall.Enabled = false;
            _pendingRelease = null;
            _lblUpdateStatus.Text = "Checking GitHub Releases...";

            _updateService.CheckForUpdatesAsync(CancellationToken.None).ContinueWith(delegate(Task<UpdateCheckResult> task)
            {
                if (IsDisposed) return;

                _btnCheckUpdates.Enabled = true;
                if (task.IsFaulted)
                {
                    Exception ex = task.Exception != null ? task.Exception.GetBaseException() : new Exception("Update check failed.");
                    _logger.Error("UpdateCenter", "Update check failed.", ex);
                    _lblUpdateStatus.Text = "Update check failed: " + ex.Message;
                    return;
                }

                UpdateCheckResult result = task.Result;
                _lblUpdateStatus.Text = result.Message;
                if (result.LatestRelease != null && !string.IsNullOrEmpty(result.LatestRelease.ReleaseNotes))
                {
                    _txtReleaseNotes.Text = result.LatestRelease.ReleaseNotes;
                }

                if (result.IsUpdateAvailable && result.LatestRelease != null && !string.IsNullOrEmpty(result.LatestRelease.InstallerDownloadUrl))
                {
                    _pendingRelease = result.LatestRelease;
                    _btnDownloadInstall.Enabled = true;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void DownloadAndInstallAsync()
        {
            if (_pendingRelease == null) return;

            _btnCheckUpdates.Enabled = false;
            _btnDownloadInstall.Enabled = false;
            _prgDownload.Value = 0;
            _prgDownload.Visible = true;
            _lblUpdateStatus.Text = "Downloading and verifying update package...";

            string downloadDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PCOptimizer",
                "updates");

            IProgress<int> progress = new Progress<int>(delegate(int pct)
            {
                if (!IsDisposed) _prgDownload.Value = pct;
            });

            _updateService.DownloadAndVerifyUpdateAsync(_pendingRelease, downloadDir, string.Empty, progress, CancellationToken.None)
                .ContinueWith(delegate(Task<string> task)
                {
                    if (IsDisposed) return;

                    _btnCheckUpdates.Enabled = true;
                    _prgDownload.Visible = false;

                    if (task.IsFaulted)
                    {
                        Exception ex = task.Exception != null ? task.Exception.GetBaseException() : new Exception("Update verification failed.");
                        _logger.Error("UpdateCenter", "Update download/verification failed.", ex);
                        _lblUpdateStatus.Text = "Update rejected: " + ex.Message;
                        MessageBox.Show("Update verification failed:\r\n" + ex.Message, "PC Optimizer Update", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    string verifiedInstallerPath = task.Result;
                    _lblUpdateStatus.Text = "Update verified (SHA-256 + Authenticode). Ready to install.";

                    DialogResult confirm = MessageBox.Show(
                        "Update v" + _pendingRelease.Version + " has been downloaded and verified.\r\n\r\nClose PC Optimizer and launch the installer now?",
                        "Install Verified Update",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (confirm == DialogResult.Yes)
                    {
                        _logger.Info("UpdateCenter", "Launching verified installer: " + verifiedInstallerPath);
                        Process.Start(verifiedInstallerPath);
                        Application.Exit();
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
