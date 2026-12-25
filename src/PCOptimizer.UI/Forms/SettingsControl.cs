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
        private ModernButton _btnCheckUpdates;
        private ModernButton _btnDownloadInstall;
        private ProgressBarEx _prgDownload;
        private UpdateReleaseInfo _pendingRelease;

        public SettingsControl(IAppLogger logger, IUpdateService updateService)
        {
            if (logger == null) throw new ArgumentNullException("logger");
            if (updateService == null) throw new ArgumentNullException("updateService");

            _logger = logger;
            _updateService = updateService;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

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
            card.Height = 224;
            card.Margin = new Padding(0, 0, 0, 16);

            Label lblTitle = new Label();
            lblTitle.Text = "Application Settings & Privacy";
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 18);

            Label lblVersion = new Label();
            lblVersion.Text = string.Format(
                "Version: v{0}  •  Process: {1}  •  Offline-First (No cloud account or background tracking)",
                _updateService.CurrentVersion,
                Environment.Is64BitProcess ? "64-bit (x64)" : "32-bit (x86)");
            lblVersion.UseMnemonic = false;
            lblVersion.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            lblVersion.ForeColor = ThemePalette.TextSecondary;
            lblVersion.AutoSize = true;
            lblVersion.Location = new Point(20, 52);

            Label lblLogTitle = new Label();
            lblLogTitle.Text = "Local Log Directory";
            lblLogTitle.UseMnemonic = false;
            lblLogTitle.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblLogTitle.ForeColor = ThemePalette.TextPrimary;
            lblLogTitle.AutoSize = true;
            lblLogTitle.Location = new Point(20, 92);

            Label lblLogPath = new Label();
            lblLogPath.Text = _logger.LogDirectory;
            lblLogPath.UseMnemonic = false;
            lblLogPath.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            lblLogPath.ForeColor = ThemePalette.TextSecondary;
            lblLogPath.AutoSize = true;
            lblLogPath.Location = new Point(20, 116);

            ModernButton btnOpenLogs = new ModernButton();
            btnOpenLogs.Text = "Open Log Folder";
            btnOpenLogs.Variant = ModernButtonVariant.Primary;
            btnOpenLogs.Size = new Size(148, 36);
            btnOpenLogs.Location = new Point(20, 154);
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
            card.Height = 296;

            Label lblTitle = new Label();
            lblTitle.Text = "Software Update Center";
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 18);

            _lblUpdateStatus = new Label();
            _lblUpdateStatus.Text = "Updates are user-initiated over HTTPS with SHA-256 and Authenticode verification.";
            _lblUpdateStatus.UseMnemonic = false;
            _lblUpdateStatus.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _lblUpdateStatus.ForeColor = ThemePalette.TextSecondary;
            _lblUpdateStatus.AutoSize = true;
            _lblUpdateStatus.Location = new Point(20, 50);

            _btnCheckUpdates = new ModernButton();
            _btnCheckUpdates.Text = "Check for Updates";
            _btnCheckUpdates.Variant = ModernButtonVariant.Primary;
            _btnCheckUpdates.Size = new Size(156, 36);
            _btnCheckUpdates.Location = new Point(20, 86);
            _btnCheckUpdates.Click += delegate { CheckForUpdatesAsync(); };

            _btnDownloadInstall = new ModernButton();
            _btnDownloadInstall.Text = "Download & Verify";
            _btnDownloadInstall.Variant = ModernButtonVariant.Secondary;
            _btnDownloadInstall.Size = new Size(156, 36);
            _btnDownloadInstall.Location = new Point(186, 86);
            _btnDownloadInstall.Enabled = false;
            _btnDownloadInstall.Click += delegate { DownloadAndInstallAsync(); };

            _prgDownload = new ProgressBarEx();
            _prgDownload.Location = new Point(20, 134);
            _prgDownload.Size = new Size(card.Width - 44, 8);
            _prgDownload.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _prgDownload.Visible = false;

            _txtReleaseNotes = new TextBox();
            _txtReleaseNotes.Multiline = true;
            _txtReleaseNotes.ReadOnly = true;
            _txtReleaseNotes.ScrollBars = ScrollBars.Vertical;
            _txtReleaseNotes.BorderStyle = BorderStyle.FixedSingle;
            _txtReleaseNotes.BackColor = ThemePalette.SubtleSurface;
            _txtReleaseNotes.ForeColor = ThemePalette.TextPrimary;
            _txtReleaseNotes.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _txtReleaseNotes.Location = new Point(20, 154);
            _txtReleaseNotes.Size = new Size(card.Width - 44, 114);
            _txtReleaseNotes.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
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
