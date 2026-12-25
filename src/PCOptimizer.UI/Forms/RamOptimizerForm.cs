using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class RamOptimizerForm : UserControl
    {
        private readonly IRamOptimizerService _ramService;
        private readonly IAppLogger _logger;
        private readonly global::System.Windows.Forms.Timer _pollTimer;
        private bool _isRefreshing;

        private Label _lblUsedRam;
        private Label _lblAvailRam;
        private Label _lblPagefile;
        private Label _lblStatus;
        private ProgressBarEx _prgRam;
        private AreaLineChartControl _ramChart;
        private ModernButton _btnRefresh;
        private ModernButton _btnTrim;
        private ListView _lvProcesses;

        public RamOptimizerForm(IRamOptimizerService ramService, IAppLogger logger)
        {
            if (ramService == null) throw new ArgumentNullException("ramService");
            if (logger == null) throw new ArgumentNullException("logger");

            _ramService = ramService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            Padding = new Padding(22, 18, 22, 18);

            BuildLayout();

            _pollTimer = new global::System.Windows.Forms.Timer();
            _pollTimer.Interval = 3500;
            _pollTimer.Tick += delegate { RefreshAsync(); };
        }

        public void StartMonitoring()
        {
            RefreshAsync();
            if (!_pollTimer.Enabled) _pollTimer.Start();
        }

        public void StopMonitoring()
        {
            if (_pollTimer.Enabled) _pollTimer.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private void BuildLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.BackColor = Color.Transparent;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 142f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 170f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            root.Controls.Add(BuildSummaryCard(), 0, 0);
            root.Controls.Add(BuildChartCard(), 0, 1);
            root.Controls.Add(BuildProcessesCard(), 0, 2);
            Controls.Add(root);
        }

        private RoundedCardPanel BuildSummaryCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 12);

            Label lblTitle = new Label { Text = "RAM Optimizer & Process Memory", UseMnemonic = false, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(20, 14) };
            _lblStatus = new Label { Text = "Windows manages standby memory automatically. Use optional trim only when needed.", UseMnemonic = false, Font = new Font("Segoe UI", 8.8f), ForeColor = ThemePalette.TextSecondary, AutoSize = true, Location = new Point(20, 40) };

            _lblUsedRam = new Label { Text = "Used: --", UseMnemonic = false, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(20, 68) };
            _lblAvailRam = new Label { Text = "Available: --", UseMnemonic = false, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ThemePalette.SuccessGreen, AutoSize = true, Location = new Point(220, 68) };
            _lblPagefile = new Label { Text = "Commit / Pagefile: --", UseMnemonic = false, Font = new Font("Segoe UI", 9f), ForeColor = ThemePalette.TextSecondary, AutoSize = true, Location = new Point(420, 68) };

            _prgRam = new ProgressBarEx { Location = new Point(20, 96), Size = new Size(460, 8) };

            _btnRefresh = new ModernButton { Text = "Refresh", Variant = ModernButtonVariant.Secondary, Size = new Size(96, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(card.Width - 280, 18) };
            _btnRefresh.Click += delegate { RefreshAsync(); };

            _btnTrim = new ModernButton { Text = "Optional Memory Trim", Variant = ModernButtonVariant.Primary, Size = new Size(164, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(card.Width - 176, 18) };
            _btnTrim.Click += delegate { ConfirmAndTrim(); };

            card.Controls.Add(lblTitle);
            card.Controls.Add(_lblStatus);
            card.Controls.Add(_lblUsedRam);
            card.Controls.Add(_lblAvailRam);
            card.Controls.Add(_lblPagefile);
            card.Controls.Add(_prgRam);
            card.Controls.Add(_btnRefresh);
            card.Controls.Add(_btnTrim);
            return card;
        }

        private RoundedCardPanel BuildChartCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 12);

            Label header = new Label { Text = "Live Memory Usage History", UseMnemonic = false, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, Dock = DockStyle.Top, Height = 26 };
            _ramChart = new AreaLineChartControl { Dock = DockStyle.Fill, LineColor = Color.FromArgb(0x6D, 0x5A, 0xE6) };

            card.Controls.Add(_ramChart);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildProcessesCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;

            Label header = new Label { Text = "Top Memory-Consuming Processes", UseMnemonic = false, Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, Dock = DockStyle.Top, Height = 26 };
            _lvProcesses = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.None,
                BackColor = ThemePalette.Surface,
                Font = new Font("Segoe UI", 9f)
            };
            _lvProcesses.Columns.Add("Process Name", 260);
            _lvProcesses.Columns.Add("PID", 90);
            _lvProcesses.Columns.Add("Working Set", 140);
            _lvProcesses.Columns.Add("Private Memory", 140);
            _lvProcesses.Columns.Add("Category", 160);

            card.Controls.Add(_lvProcesses);
            card.Controls.Add(header);
            return card;
        }

        private void RefreshAsync()
        {
            if (_isRefreshing || IsDisposed) return;
            _isRefreshing = true;

            Task.Factory.StartNew(delegate
            {
                return _ramService.CaptureRamSnapshot(50);
            }).ContinueWith(delegate(Task<RamSnapshot> t)
            {
                if (IsDisposed) return;
                _isRefreshing = false;

                if (t.IsFaulted || t.Result == null) return;
                RamSnapshot snap = t.Result;
                if (snap.Memory != null)
                {
                    _lblUsedRam.Text = string.Format(CultureInfo.InvariantCulture, "Used: {0} / {1} ({2:0.0}%)", ByteFormatter.FormatBytes(snap.Memory.UsedPhysicalBytes), ByteFormatter.FormatBytes(snap.Memory.TotalPhysicalBytes), snap.Memory.UsagePercent);
                    _lblAvailRam.Text = "Available: " + ByteFormatter.FormatBytes(snap.Memory.AvailablePhysicalBytes);
                    _lblPagefile.Text = "Pagefile Free: " + ByteFormatter.FormatBytes(snap.Memory.AvailablePageFileBytes);
                    _prgRam.Value = snap.Memory.UsagePercent;
                    _ramChart.AddSample(snap.Memory.UsagePercent);
                }

                _lvProcesses.BeginUpdate();
                try
                {
                    _lvProcesses.Items.Clear();
                    if (snap.TopProcesses != null)
                    {
                        for (int i = 0; i < snap.TopProcesses.Count; i++)
                        {
                            ProcessMemoryItem p = snap.TopProcesses[i];
                            ListViewItem row = new ListViewItem(p.ProcessName);
                            row.SubItems.Add(p.ProcessId.ToString(CultureInfo.InvariantCulture));
                            row.SubItems.Add(ByteFormatter.FormatBytes(p.WorkingSetBytes));
                            row.SubItems.Add(ByteFormatter.FormatBytes(p.PrivateMemoryBytes));
                            row.SubItems.Add(p.IsProtectedSystemProcess ? "Protected System" : "User / App");
                            _lvProcesses.Items.Add(row);
                        }
                    }
                }
                finally
                {
                    _lvProcesses.EndUpdate();
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ConfirmAndTrim()
        {
            DialogResult confirm = MessageBox.Show(
                "Trim working sets of non-system user processes?\r\n\r\nNote: This does not create physical RAM and may cause brief page-ins when switching back to background apps.",
                "Confirm Optional Memory Trim",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            _btnTrim.Enabled = false;
            _lblStatus.Text = "Trimming non-system process working sets...";
            _ramService.TrimWorkingSetsAsync(CancellationToken.None).ContinueWith(delegate(Task<RamTrimResult> t)
            {
                if (IsDisposed) return;
                _btnTrim.Enabled = true;
                if (!t.IsFaulted && t.Result != null)
                {
                    _lblStatus.Text = t.Result.SummaryMessage;
                    RefreshAsync();
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
