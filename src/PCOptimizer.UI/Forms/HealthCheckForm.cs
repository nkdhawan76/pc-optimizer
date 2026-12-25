using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class HealthCheckForm : UserControl
    {
        private readonly IHealthCheckService _healthCheckService;
        private readonly IAppLogger _logger;
        private CancellationTokenSource _cts;

        private ModernButton _btnScan;
        private Label _lblScoreValue;
        private Label _lblScoreBadge;
        private Label _lblStatus;
        private Label _lblCriteria;
        private ListView _lvFindings;

        public HealthCheckForm(IHealthCheckService healthCheckService, IAppLogger logger)
        {
            if (healthCheckService == null) throw new ArgumentNullException("healthCheckService");
            if (logger == null) throw new ArgumentNullException("logger");

            _healthCheckService = healthCheckService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

            BuildLayout();
        }

        private void BuildLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.BackColor = Color.Transparent;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 168f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            root.Controls.Add(BuildHeroCard(), 0, 0);
            root.Controls.Add(BuildFindingsCard(), 0, 1);
            Controls.Add(root);
        }

        private RoundedCardPanel BuildHeroCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 14);

            Label lblTitle = new Label();
            lblTitle.Text = "One-Click PC Health Check";
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 16);

            _lblStatus = new Label();
            _lblStatus.Text = "Non-destructive check across CPU load, memory pressure, fixed drive capacity, and temporary files.";
            _lblStatus.UseMnemonic = false;
            _lblStatus.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _lblStatus.ForeColor = ThemePalette.TextSecondary;
            _lblStatus.AutoSize = true;
            _lblStatus.Location = new Point(20, 44);

            _btnScan = new ModernButton { Text = "Scan My PC", Variant = ModernButtonVariant.Primary, Location = new Point(20, 74), Size = new Size(140, 36) };
            _btnScan.Click += delegate { RunScan(); };

            _lblScoreValue = new Label();
            _lblScoreValue.Text = "-- / 100";
            _lblScoreValue.UseMnemonic = false;
            _lblScoreValue.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            _lblScoreValue.ForeColor = ThemePalette.TextPrimary;
            _lblScoreValue.AutoSize = true;
            _lblScoreValue.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblScoreValue.Location = new Point(card.Width - 140, 20);

            _lblScoreBadge = new Label();
            _lblScoreBadge.Text = "Not Scanned";
            _lblScoreBadge.UseMnemonic = false;
            _lblScoreBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblScoreBadge.ForeColor = ThemePalette.PrimaryBlue;
            _lblScoreBadge.BackColor = ThemePalette.LightBlue;
            _lblScoreBadge.AutoSize = true;
            _lblScoreBadge.Padding = new Padding(8, 4, 8, 4);
            _lblScoreBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblScoreBadge.Location = new Point(card.Width - 140, 58);

            _lblCriteria = new Label();
            _lblCriteria.Text = "Transparent scoring: no files are deleted or settings changed during Health Check.";
            _lblCriteria.UseMnemonic = false;
            _lblCriteria.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _lblCriteria.ForeColor = ThemePalette.TextSecondary;
            _lblCriteria.Location = new Point(20, 122);
            _lblCriteria.Size = new Size(760, 26);
            _lblCriteria.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            card.Controls.Add(lblTitle);
            card.Controls.Add(_lblStatus);
            card.Controls.Add(_btnScan);
            card.Controls.Add(_lblScoreValue);
            card.Controls.Add(_lblScoreBadge);
            card.Controls.Add(_lblCriteria);
            return card;
        }

        private RoundedCardPanel BuildFindingsCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;

            Label header = new Label();
            header.Text = "Diagnostic Findings";
            header.UseMnemonic = false;
            header.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            header.ForeColor = ThemePalette.TextPrimary;
            header.Dock = DockStyle.Top;
            header.Height = 28;

            _lvFindings = new ListView();
            _lvFindings.Dock = DockStyle.Fill;
            _lvFindings.View = View.Details;
            _lvFindings.FullRowSelect = true;
            _lvFindings.BorderStyle = BorderStyle.None;
            _lvFindings.BackColor = ThemePalette.Surface;
            _lvFindings.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _lvFindings.Columns.Add("Severity", 110);
            _lvFindings.Columns.Add("Category", 100);
            _lvFindings.Columns.Add("Finding", 210);
            _lvFindings.Columns.Add("Details", 280);
            _lvFindings.Columns.Add("Recommended Action", 260);

            card.Controls.Add(_lvFindings);
            card.Controls.Add(header);
            return card;
        }

        private void RunScan()
        {
            _btnScan.Enabled = false;
            _lvFindings.Items.Clear();
            _cts = new CancellationTokenSource();

            IProgress<string> progress = new Progress<string>(delegate(string msg)
            {
                if (!IsDisposed) _lblStatus.Text = msg;
            });

            _healthCheckService.RunHealthCheckAsync(progress, _cts.Token).ContinueWith(delegate(Task<HealthCheckReport> t)
            {
                if (IsDisposed) return;
                _btnScan.Enabled = true;

                if (t.IsFaulted)
                {
                    _logger.Error("HealthCheckForm", "PC Health Check failed.", t.Exception);
                    _lblStatus.Text = "Health Check failed. Check local logs.";
                    return;
                }

                ApplyReport(t.Result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ApplyReport(HealthCheckReport report)
        {
            if (report == null) return;

            _lblScoreValue.Text = string.Format(CultureInfo.InvariantCulture, "{0} / 100", report.Score);
            _lblScoreBadge.Text = report.ScoreLabel;
            _lblCriteria.Text = report.ScoringCriteriaNote;
            _lblStatus.Text = string.Format(CultureInfo.InvariantCulture, "Health Check completed at {0:HH:mm:ss}.", report.ScannedAtUtc.ToLocalTime());

            if (report.Score >= 85)
            {
                _lblScoreBadge.ForeColor = ThemePalette.SuccessGreen;
                _lblScoreBadge.BackColor = ThemePalette.SuccessLight;
            }
            else if (report.Score >= 65)
            {
                _lblScoreBadge.ForeColor = ThemePalette.WarningAmber;
                _lblScoreBadge.BackColor = ThemePalette.WarningLight;
            }
            else
            {
                _lblScoreBadge.ForeColor = ThemePalette.DangerRed;
                _lblScoreBadge.BackColor = ThemePalette.DangerLight;
            }

            _lvFindings.BeginUpdate();
            try
            {
                _lvFindings.Items.Clear();
                for (int i = 0; i < report.Findings.Count; i++)
                {
                    HealthFinding f = report.Findings[i];
                    ListViewItem item = new ListViewItem(f.Severity.ToString());
                    item.SubItems.Add(f.Category);
                    item.SubItems.Add(f.Title);
                    item.SubItems.Add(f.Description);
                    item.SubItems.Add(f.RecommendedAction);
                    _lvFindings.Items.Add(item);
                }
            }
            finally
            {
                _lvFindings.EndUpdate();
            }
        }
    }
}
