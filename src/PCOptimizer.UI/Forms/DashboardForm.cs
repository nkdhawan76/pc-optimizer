using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class DashboardForm : UserControl
    {
        private readonly IDashboardService _dashboardService;
        private readonly IAppLogger _logger;
        private readonly Timer _refreshTimer;
        private bool _isRefreshing;

        // Overview Banner
        private Label _lblOverviewHost;
        private Label _lblHealthBadge;

        // Top Metric Cards
        private Label _lblCpuValue;
        private ProgressBarEx _prgCpu;
        private Label _lblCpuDetail;
        private AreaLineChartControl _cpuSparkline;

        private Label _lblRamValue;
        private ProgressBarEx _prgRam;
        private Label _lblRamDetail;
        private AreaLineChartControl _ramSparkline;

        private Label _lblDiskValue;
        private ProgressBarEx _prgDisk;
        private Label _lblDiskDetail;

        // History Charts
        private AreaLineChartControl _cpuHistoryChart;
        private AreaLineChartControl _ramHistoryChart;
        private Label _lblCpuChartBadge;
        private Label _lblRamChartBadge;

        // System Info Card
        private Label _lblOsValue;
        private Label _lblBuildValue;
        private Label _lblOsArchValue;
        private Label _lblProcArchValue;
        private Label _lblProcessorValue;
        private Label _lblInstalledRamValue;
        private Label _lblUptimeValue;
        private Label _lblDeviceTypeValue;
        private Label _lblBatteryValue;

        // Cleanup Summary Card
        private Label _lblCleanupTimeValue;
        private Label _lblCleanupRecoveredValue;
        private Label _lblCleanupFilesValue;

        // Drive Cards
        private FlowLayoutPanel _drivesFlow;

        public DashboardForm(IDashboardService dashboardService, IAppLogger logger)
        {
            if (dashboardService == null) throw new ArgumentNullException("dashboardService");
            if (logger == null) throw new ArgumentNullException("logger");

            _dashboardService = dashboardService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

            InitializeLayout();

            _refreshTimer = new Timer();
            _refreshTimer.Interval = 2500;
            _refreshTimer.Tick += delegate { RefreshDashboardAsync(); };
        }

        public void StartMonitoring()
        {
            RefreshDashboardAsync();
            if (!_refreshTimer.Enabled)
            {
                _refreshTimer.Start();
            }
        }

        public void StopMonitoring()
        {
            if (_refreshTimer.Enabled)
            {
                _refreshTimer.Stop();
            }
        }

        public void TriggerManualRefresh()
        {
            RefreshDashboardAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _refreshTimer != null)
            {
                _refreshTimer.Stop();
                _refreshTimer.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Top;
            root.AutoSize = true;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.BackColor = Color.Transparent;

            // 1. Welcome / Overview Banner
            root.Controls.Add(BuildOverviewBanner());

            // 2. Top 3 Performance Cards (CPU, RAM, Storage)
            TableLayoutPanel topMetrics = new TableLayoutPanel();
            topMetrics.Dock = DockStyle.Top;
            topMetrics.Height = 196;
            topMetrics.ColumnCount = 3;
            topMetrics.RowCount = 1;
            topMetrics.Margin = new Padding(0, 0, 0, 16);
            topMetrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            topMetrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            topMetrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));

            topMetrics.Controls.Add(BuildCpuCard(), 0, 0);
            topMetrics.Controls.Add(BuildRamCard(), 1, 0);
            topMetrics.Controls.Add(BuildDiskCard(), 2, 0);
            root.Controls.Add(topMetrics);

            // 3. Performance History Charts (CPU + RAM)
            TableLayoutPanel chartsRow = new TableLayoutPanel();
            chartsRow.Dock = DockStyle.Top;
            chartsRow.Height = 220;
            chartsRow.ColumnCount = 2;
            chartsRow.RowCount = 1;
            chartsRow.Margin = new Padding(0, 0, 0, 16);
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            chartsRow.Controls.Add(BuildChartCard("CPU Usage History", ThemePalette.PrimaryBlue, out _cpuHistoryChart, out _lblCpuChartBadge, new Padding(0, 0, 8, 0)), 0, 0);
            chartsRow.Controls.Add(BuildChartCard("RAM Usage History", ThemePalette.SecondaryBlue, out _ramHistoryChart, out _lblRamChartBadge, new Padding(8, 0, 0, 0)), 1, 0);
            root.Controls.Add(chartsRow);

            // 4. System Information + Cleanup Summary
            TableLayoutPanel detailsRow = new TableLayoutPanel();
            detailsRow.Dock = DockStyle.Top;
            detailsRow.Height = 296;
            detailsRow.ColumnCount = 2;
            detailsRow.RowCount = 1;
            detailsRow.Margin = new Padding(0, 0, 0, 16);
            detailsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
            detailsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));

            detailsRow.Controls.Add(BuildSystemInfoCard(), 0, 0);
            detailsRow.Controls.Add(BuildCleanupCard(), 1, 0);
            root.Controls.Add(detailsRow);

            // 5. Storage Overview (Drive Cards)
            root.Controls.Add(BuildStorageOverviewCard());

            Controls.Add(root);
        }

        private RoundedCardPanel BuildOverviewBanner()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 76;
            card.Margin = new Padding(0, 0, 0, 16);
            card.Padding = new Padding(20, 14, 20, 14);

            Label lblWelcome = new Label();
            lblWelcome.Text = "System Overview";
            lblWelcome.UseMnemonic = false;
            lblWelcome.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            lblWelcome.ForeColor = ThemePalette.TextPrimary;
            lblWelcome.AutoSize = true;
            lblWelcome.Location = new Point(20, 14);

            _lblOverviewHost = new Label();
            _lblOverviewHost.Text = "Reading system metrics...";
            _lblOverviewHost.UseMnemonic = false;
            _lblOverviewHost.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _lblOverviewHost.ForeColor = ThemePalette.TextSecondary;
            _lblOverviewHost.AutoSize = true;
            _lblOverviewHost.Location = new Point(20, 40);

            _lblHealthBadge = new Label();
            _lblHealthBadge.Text = "Checking Health...";
            _lblHealthBadge.UseMnemonic = false;
            _lblHealthBadge.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblHealthBadge.ForeColor = ThemePalette.PrimaryBlue;
            _lblHealthBadge.BackColor = ThemePalette.LightBlue;
            _lblHealthBadge.AutoSize = true;
            _lblHealthBadge.Padding = new Padding(10, 5, 10, 5);
            _lblHealthBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblHealthBadge.Location = new Point(card.Width - 180, 22);

            card.Controls.Add(lblWelcome);
            card.Controls.Add(_lblOverviewHost);
            card.Controls.Add(_lblHealthBadge);
            return card;
        }

        private RoundedCardPanel BuildCpuCard()
        {
            RoundedCardPanel card = CreateMetricCard("CPU Usage", AppIconKind.Cpu, new Padding(0, 0, 8, 0));
            _lblCpuValue = CreateBigValueLabel();
            _prgCpu = new ProgressBarEx { Dock = DockStyle.Top, Height = 8, Margin = new Padding(0, 4, 0, 8) };
            _cpuSparkline = new AreaLineChartControl { Dock = DockStyle.Top, Height = 36, CompactSparkline = true, LineColor = ThemePalette.PrimaryBlue };
            _lblCpuDetail = CreateDetailLabel();

            card.Controls.Add(_lblCpuDetail);
            card.Controls.Add(_cpuSparkline);
            card.Controls.Add(_prgCpu);
            card.Controls.Add(_lblCpuValue);
            return card;
        }

        private RoundedCardPanel BuildRamCard()
        {
            RoundedCardPanel card = CreateMetricCard("RAM Usage", AppIconKind.Ram, new Padding(4, 0, 4, 0));
            _lblRamValue = CreateBigValueLabel();
            _prgRam = new ProgressBarEx { Dock = DockStyle.Top, Height = 8, Margin = new Padding(0, 4, 0, 8) };
            _ramSparkline = new AreaLineChartControl { Dock = DockStyle.Top, Height = 36, CompactSparkline = true, LineColor = ThemePalette.SecondaryBlue };
            _lblRamDetail = CreateDetailLabel();

            card.Controls.Add(_lblRamDetail);
            card.Controls.Add(_ramSparkline);
            card.Controls.Add(_prgRam);
            card.Controls.Add(_lblRamValue);
            return card;
        }

        private RoundedCardPanel BuildDiskCard()
        {
            RoundedCardPanel card = CreateMetricCard("Storage Usage", AppIconKind.Disk, new Padding(8, 0, 0, 0));
            _lblDiskValue = CreateBigValueLabel();
            _prgDisk = new ProgressBarEx { Dock = DockStyle.Top, Height = 8, Margin = new Padding(0, 4, 0, 12) };
            _lblDiskDetail = CreateDetailLabel();

            card.Controls.Add(_lblDiskDetail);
            card.Controls.Add(_prgDisk);
            card.Controls.Add(_lblDiskValue);
            return card;
        }

        private static RoundedCardPanel BuildChartCard(
            string title,
            Color lineColor,
            out AreaLineChartControl chart,
            out Label badgeLabel,
            Padding margin)
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = margin;

            Panel headerRow = new Panel();
            headerRow.Dock = DockStyle.Top;
            headerRow.Height = 28;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 2);

            badgeLabel = new Label();
            badgeLabel.Text = "--";
            badgeLabel.UseMnemonic = false;
            badgeLabel.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            badgeLabel.ForeColor = lineColor;
            badgeLabel.AutoSize = true;
            badgeLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            badgeLabel.Location = new Point(headerRow.Width - 60, 4);

            headerRow.Controls.Add(lblTitle);
            headerRow.Controls.Add(badgeLabel);

            chart = new AreaLineChartControl();
            chart.Dock = DockStyle.Fill;
            chart.LineColor = lineColor;

            card.Controls.Add(chart);
            card.Controls.Add(headerRow);
            return card;
        }

        private RoundedCardPanel BuildSystemInfoCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);

            Label header = CreateCardTitle("System & Hardware Information");
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 9;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblOsValue = AddKeyValueRow(grid, 0, "Operating System");
            _lblBuildValue = AddKeyValueRow(grid, 1, "Windows Version");
            _lblOsArchValue = AddKeyValueRow(grid, 2, "OS Architecture");
            _lblProcArchValue = AddKeyValueRow(grid, 3, "App Architecture");
            _lblProcessorValue = AddKeyValueRow(grid, 4, "Processor");
            _lblInstalledRamValue = AddKeyValueRow(grid, 5, "Installed RAM");
            _lblUptimeValue = AddKeyValueRow(grid, 6, "System Uptime");
            _lblDeviceTypeValue = AddKeyValueRow(grid, 7, "Device Type");
            _lblBatteryValue = AddKeyValueRow(grid, 8, "Battery Status");

            card.Controls.Add(grid);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildCleanupCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 0);

            Label header = CreateCardTitle("Cleanup Summary");
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Top;
            grid.Height = 90;
            grid.ColumnCount = 2;
            grid.RowCount = 3;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblCleanupTimeValue = AddKeyValueRow(grid, 0, "Last Cleanup");
            _lblCleanupRecoveredValue = AddKeyValueRow(grid, 1, "Space Recovered");
            _lblCleanupFilesValue = AddKeyValueRow(grid, 2, "Files Processed");

            Panel noticePanel = new Panel();
            noticePanel.Dock = DockStyle.Bottom;
            noticePanel.Height = 82;
            noticePanel.BackColor = ThemePalette.SubtleSurface;
            noticePanel.Padding = new Padding(12);

            Label noteTitle = new Label();
            noteTitle.Text = "Smart Junk Cleaner — Phase 2";
            noteTitle.UseMnemonic = false;
            noteTitle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            noteTitle.ForeColor = ThemePalette.PrimaryBlue;
            noteTitle.Dock = DockStyle.Top;
            noteTitle.Height = 20;

            Label note = new Label();
            note.Text = "Scan-first cleanup with file preview and protected-path exclusions will record real cleanup history here.";
            note.UseMnemonic = false;
            note.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            note.ForeColor = ThemePalette.TextSecondary;
            note.Dock = DockStyle.Fill;

            noticePanel.Controls.Add(note);
            noticePanel.Controls.Add(noteTitle);

            card.Controls.Add(noticePanel);
            card.Controls.Add(grid);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildStorageOverviewCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.AutoSize = true;
            card.MinimumSize = new Size(0, 170);

            Label header = CreateCardTitle("Storage Overview");

            _drivesFlow = new FlowLayoutPanel();
            _drivesFlow.Dock = DockStyle.Top;
            _drivesFlow.AutoSize = true;
            _drivesFlow.WrapContents = true;
            _drivesFlow.BackColor = Color.Transparent;

            card.Controls.Add(_drivesFlow);
            card.Controls.Add(header);
            return card;
        }

        private static RoundedCardPanel CreateMetricCard(string title, AppIconKind iconKind, Padding margin)
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = margin;

            Panel headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 26;

            PictureBox iconBox = new PictureBox();
            iconBox.Size = new Size(20, 20);
            iconBox.Location = new Point(0, 2);
            iconBox.Paint += delegate(object s, PaintEventArgs e)
            {
                VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle(1, 1, 18, 18), ThemePalette.PrimaryBlue, 1.75f);
            };

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextSecondary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(26, 2);

            headerPanel.Controls.Add(iconBox);
            headerPanel.Controls.Add(lblTitle);
            card.Controls.Add(headerPanel);
            return card;
        }

        private static Label CreateCardTitle(string text)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lbl.ForeColor = ThemePalette.TextPrimary;
            lbl.Dock = DockStyle.Top;
            lbl.Height = 28;
            return lbl;
        }

        private static Label CreateBigValueLabel()
        {
            Label lbl = new Label();
            lbl.Text = "--";
            lbl.UseMnemonic = false;
            lbl.Font = new Font("Segoe UI", 22f, FontStyle.Bold);
            lbl.ForeColor = ThemePalette.TextPrimary;
            lbl.Dock = DockStyle.Top;
            lbl.Height = 42;
            return lbl;
        }

        private static Label CreateDetailLabel()
        {
            Label lbl = new Label();
            lbl.Text = "Loading...";
            lbl.UseMnemonic = false;
            lbl.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            lbl.ForeColor = ThemePalette.TextSecondary;
            lbl.Dock = DockStyle.Fill;
            return lbl;
        }

        private static Label AddKeyValueRow(TableLayoutPanel grid, int rowIndex, string keyText)
        {
            Label key = new Label();
            key.Text = keyText;
            key.UseMnemonic = false;
            key.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            key.ForeColor = ThemePalette.TextSecondary;
            key.Dock = DockStyle.Fill;
            key.TextAlign = ContentAlignment.MiddleLeft;

            Label val = new Label();
            val.Text = "--";
            val.UseMnemonic = false;
            val.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            val.ForeColor = ThemePalette.TextPrimary;
            val.Dock = DockStyle.Fill;
            val.TextAlign = ContentAlignment.MiddleLeft;

            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 25f));
            grid.Controls.Add(key, 0, rowIndex);
            grid.Controls.Add(val, 1, rowIndex);
            return val;
        }

        private void RefreshDashboardAsync()
        {
            if (_isRefreshing || IsDisposed) return;
            _isRefreshing = true;

            Task.Factory.StartNew(delegate
            {
                return _dashboardService.CaptureSnapshot();
            }).ContinueWith(delegate(Task<SystemSnapshot> task)
            {
                if (IsDisposed) return;

                try
                {
                    if (task.IsFaulted)
                    {
                        _logger.Error("DashboardForm", "Snapshot capture failed.", task.Exception);
                        _lblOverviewHost.Text = "Unable to refresh some metrics. Check local logs for details.";
                    }
                    else if (task.Result != null)
                    {
                        ApplySnapshot(task.Result);
                    }
                }
                finally
                {
                    _isRefreshing = false;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ApplySnapshot(SystemSnapshot snapshot)
        {
            string machine = snapshot.OsInfo != null && !string.IsNullOrEmpty(snapshot.OsInfo.MachineName)
                ? snapshot.OsInfo.MachineName
                : Environment.MachineName;
            string osName = snapshot.OsInfo != null && !string.IsNullOrEmpty(snapshot.OsInfo.WindowsProductName)
                ? snapshot.OsInfo.WindowsProductName
                : "Windows";

            _lblOverviewHost.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0}  •  {1}  •  Last refreshed {2:HH:mm:ss}",
                machine,
                osName,
                DateTime.Now);

            UpdateHealthBadge(snapshot);

            if (snapshot.Cpu != null)
            {
                _lblCpuValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.Cpu.UsagePercent);
                _prgCpu.Value = snapshot.Cpu.UsagePercent;
                _prgCpu.FillColor = GetStatusColor(snapshot.Cpu.UsagePercent, 75, 90);
                _lblCpuDetail.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} ({1} logical cores)",
                    snapshot.Cpu.ProcessorName ?? "CPU",
                    snapshot.Cpu.LogicalProcessorCount);

                _cpuSparkline.AddSample(snapshot.Cpu.UsagePercent);
                _cpuHistoryChart.AddSample(snapshot.Cpu.UsagePercent);
                _lblCpuChartBadge.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.Cpu.UsagePercent);
                _lblProcessorValue.Text = snapshot.Cpu.ProcessorName ?? "CPU";
            }

            if (snapshot.Memory != null)
            {
                _lblRamValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.Memory.UsagePercent);
                _prgRam.Value = snapshot.Memory.UsagePercent;
                _prgRam.FillColor = GetStatusColor(snapshot.Memory.UsagePercent, 75, 90);
                _lblRamDetail.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Used {0} / {1}  •  {2} free",
                    ByteFormatter.FormatBytes(snapshot.Memory.UsedPhysicalBytes),
                    ByteFormatter.FormatBytes(snapshot.Memory.TotalPhysicalBytes),
                    ByteFormatter.FormatBytes(snapshot.Memory.AvailablePhysicalBytes));

                _ramSparkline.AddSample(snapshot.Memory.UsagePercent);
                _ramHistoryChart.AddSample(snapshot.Memory.UsagePercent);
                _lblRamChartBadge.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.Memory.UsagePercent);
                _lblInstalledRamValue.Text = ByteFormatter.FormatBytes(snapshot.Memory.TotalPhysicalBytes);
            }

            _lblDiskValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.TotalDiskUsagePercent);
            _prgDisk.Value = snapshot.TotalDiskUsagePercent;
            _prgDisk.FillColor = GetStatusColor(snapshot.TotalDiskUsagePercent, 80, 92);
            _lblDiskDetail.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0} available of {1} total",
                ByteFormatter.FormatBytes(snapshot.TotalDiskAvailableBytes),
                ByteFormatter.FormatBytes(snapshot.TotalDiskBytes));

            if (snapshot.OsInfo != null)
            {
                _lblOsValue.Text = snapshot.OsInfo.WindowsProductName;
                _lblBuildValue.Text = string.IsNullOrEmpty(snapshot.OsInfo.DisplayVersion)
                    ? string.Format(CultureInfo.InvariantCulture, "{0} (Build {1})", snapshot.OsInfo.WindowsVersion, snapshot.OsInfo.BuildNumber)
                    : string.Format(CultureInfo.InvariantCulture, "{0} ({1}, Build {2})", snapshot.OsInfo.DisplayVersion, snapshot.OsInfo.WindowsVersion, snapshot.OsInfo.BuildNumber);
                _lblOsArchValue.Text = snapshot.OsInfo.OsArchitectureLabel;
                _lblProcArchValue.Text = snapshot.OsInfo.ProcessArchitectureLabel;
                _lblUptimeValue.Text = ByteFormatter.FormatUptime(snapshot.OsInfo.SystemUptime);
                _lblDeviceTypeValue.Text = snapshot.OsInfo.FormFactor ?? "Desktop";
                _lblBatteryValue.Text = snapshot.OsInfo.BatterySummary ?? "N/A";
            }

            if (snapshot.LastCleanup != null && snapshot.LastCleanup.HasRun && snapshot.LastCleanup.LastCleanupUtc.HasValue)
            {
                _lblCleanupTimeValue.Text = snapshot.LastCleanup.LastCleanupUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                _lblCleanupRecoveredValue.Text = ByteFormatter.FormatBytes(snapshot.LastCleanup.RecoveredBytes);
                _lblCleanupFilesValue.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} deleted, {1} skipped",
                    snapshot.LastCleanup.DeletedFilesCount,
                    snapshot.LastCleanup.SkippedFilesCount);
            }
            else
            {
                _lblCleanupTimeValue.Text = "Never run";
                _lblCleanupRecoveredValue.Text = "0 B";
                _lblCleanupFilesValue.Text = "No cleanup history yet";
            }

            UpdateDriveCards(snapshot.Disks);
        }

        private void UpdateHealthBadge(SystemSnapshot snapshot)
        {
            double cpu = snapshot.Cpu != null ? snapshot.Cpu.UsagePercent : 0;
            double ram = snapshot.Memory != null ? snapshot.Memory.UsagePercent : 0;
            double disk = snapshot.TotalDiskUsagePercent;

            if (cpu >= 90 || ram >= 90 || disk >= 92)
            {
                _lblHealthBadge.Text = "Attention Needed";
                _lblHealthBadge.ForeColor = ThemePalette.DangerRed;
                _lblHealthBadge.BackColor = ThemePalette.DangerLight;
            }
            else if (cpu >= 75 || ram >= 80 || disk >= 85)
            {
                _lblHealthBadge.Text = "Moderate Load";
                _lblHealthBadge.ForeColor = ThemePalette.WarningAmber;
                _lblHealthBadge.BackColor = ThemePalette.WarningLight;
            }
            else
            {
                _lblHealthBadge.Text = "System Healthy";
                _lblHealthBadge.ForeColor = ThemePalette.SuccessGreen;
                _lblHealthBadge.BackColor = ThemePalette.SuccessLight;
            }
        }

        private static Color GetStatusColor(double value, double warnThreshold, double dangerThreshold)
        {
            if (value >= dangerThreshold) return ThemePalette.DangerRed;
            if (value >= warnThreshold) return ThemePalette.WarningAmber;
            return ThemePalette.PrimaryBlue;
        }

        private void UpdateDriveCards(IList<DiskInfo> disks)
        {
            _drivesFlow.SuspendLayout();
            try
            {
                _drivesFlow.Controls.Clear();
                if (disks == null || disks.Count == 0)
                {
                    Label empty = new Label();
                    empty.Text = "No fixed drives detected.";
                    empty.ForeColor = ThemePalette.TextSecondary;
                    empty.AutoSize = true;
                    _drivesFlow.Controls.Add(empty);
                    return;
                }

                for (int i = 0; i < disks.Count; i++)
                {
                    _drivesFlow.Controls.Add(CreateDriveCard(disks[i]));
                }
            }
            finally
            {
                _drivesFlow.ResumeLayout(true);
            }
        }

        private static Panel CreateDriveCard(DiskInfo d)
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Size = new Size(280, 114);
            card.Margin = new Padding(0, 4, 12, 8);
            card.Padding = new Padding(14, 12, 14, 12);
            card.CardBackColor = ThemePalette.SubtleSurface;

            Label lblTitle = new Label();
            lblTitle.Text = string.Format(CultureInfo.InvariantCulture, "{0}  {1} ({2})", d.Name, d.VolumeLabel, d.DriveFormat);
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(14, 12);

            Label lblPct = new Label();
            lblPct.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", d.UsagePercent);
            lblPct.UseMnemonic = false;
            lblPct.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblPct.ForeColor = GetStatusColor(d.UsagePercent, 80, 92);
            lblPct.AutoSize = true;
            lblPct.Location = new Point(220, 12);

            ProgressBarEx bar = new ProgressBarEx();
            bar.Location = new Point(14, 42);
            bar.Size = new Size(250, 8);
            bar.Value = d.UsagePercent;
            bar.FillColor = GetStatusColor(d.UsagePercent, 80, 92);

            Label lblSpace = new Label();
            lblSpace.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0} free of {1}  •  {2} used",
                ByteFormatter.FormatBytes(d.AvailableFreeSpaceBytes),
                ByteFormatter.FormatBytes(d.TotalSizeBytes),
                ByteFormatter.FormatBytes(d.UsedSpaceBytes));
            lblSpace.UseMnemonic = false;
            lblSpace.Font = new Font("Segoe UI", 8.3f, FontStyle.Regular);
            lblSpace.ForeColor = ThemePalette.TextSecondary;
            lblSpace.Location = new Point(14, 62);
            lblSpace.Size = new Size(252, 34);

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblPct);
            card.Controls.Add(bar);
            card.Controls.Add(lblSpace);
            return card;
        }
    }
}
