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

        private Label _lblSubtitle;
        private Button _btnRefresh;

        // CPU card
        private Label _lblCpuValue;
        private ProgressBarEx _prgCpu;
        private Label _lblCpuDetail;

        // RAM card
        private Label _lblRamValue;
        private ProgressBarEx _prgRam;
        private Label _lblRamDetail;

        // Disk card
        private Label _lblDiskValue;
        private ProgressBarEx _prgDisk;
        private Label _lblDiskDetail;

        // System & Architecture card
        private Label _lblOsValue;
        private Label _lblBuildValue;
        private Label _lblOsArchValue;
        private Label _lblProcArchValue;
        private Label _lblUptimeValue;
        private Label _lblHardwareValue;

        // Last cleanup card
        private Label _lblCleanupTimeValue;
        private Label _lblCleanupRecoveredValue;
        private Label _lblCleanupFilesValue;

        // Drive list
        private ListView _lvDrives;

        public DashboardForm(IDashboardService dashboardService, IAppLogger logger)
        {
            if (dashboardService == null) throw new ArgumentNullException("dashboardService");
            if (logger == null) throw new ArgumentNullException("logger");

            _dashboardService = dashboardService;
            _logger = logger;

            BackColor = ThemePalette.Surface;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24);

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
            root.RowCount = 4;
            root.BackColor = Color.Transparent;

            // Header row
            Panel headerPanel = new Panel();
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 56;
            headerPanel.Margin = new Padding(0, 0, 0, 12);

            Label lblTitle = new Label();
            lblTitle.Text = "System Dashboard";
            lblTitle.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 0);

            _lblSubtitle = new Label();
            _lblSubtitle.Text = "Reading real-time system metrics...";
            _lblSubtitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            _lblSubtitle.ForeColor = ThemePalette.TextSecondary;
            _lblSubtitle.AutoSize = true;
            _lblSubtitle.Location = new Point(2, 33);

            _btnRefresh = new Button();
            _btnRefresh.Text = "Refresh Now";
            _btnRefresh.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnRefresh.ForeColor = ThemePalette.White;
            _btnRefresh.BackColor = ThemePalette.PrimaryBlue;
            _btnRefresh.FlatStyle = FlatStyle.Flat;
            _btnRefresh.FlatAppearance.BorderSize = 0;
            _btnRefresh.Size = new Size(118, 34);
            _btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRefresh.Location = new Point(headerPanel.Width - _btnRefresh.Width, 8);
            _btnRefresh.Cursor = Cursors.Hand;
            _btnRefresh.Click += delegate { RefreshDashboardAsync(); };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(_lblSubtitle);
            headerPanel.Controls.Add(_btnRefresh);
            root.Controls.Add(headerPanel);

            // Row 1: 3 metric cards (CPU, RAM, Storage)
            TableLayoutPanel topMetrics = new TableLayoutPanel();
            topMetrics.Dock = DockStyle.Top;
            topMetrics.Height = 184;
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

            // Row 2: 2 detail cards (System Info & Last Cleanup)
            TableLayoutPanel middleRow = new TableLayoutPanel();
            middleRow.Dock = DockStyle.Top;
            middleRow.Height = 226;
            middleRow.ColumnCount = 2;
            middleRow.RowCount = 1;
            middleRow.Margin = new Padding(0, 0, 0, 16);
            middleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            middleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

            middleRow.Controls.Add(BuildSystemInfoCard(), 0, 0);
            middleRow.Controls.Add(BuildCleanupCard(), 1, 0);
            root.Controls.Add(middleRow);

            // Row 3: Drive breakdown card
            root.Controls.Add(BuildDrivesCard());

            Controls.Add(root);
        }

        private RoundedCardPanel BuildCpuCard()
        {
            RoundedCardPanel card = CreateMetricCard("CPU Usage", new Padding(0, 0, 10, 0));
            _lblCpuValue = CreateBigValueLabel();
            _prgCpu = new ProgressBarEx { Dock = DockStyle.Top, Height = 10, Margin = new Padding(0, 8, 0, 8) };
            _lblCpuDetail = CreateDetailLabel();

            card.Controls.Add(_lblCpuDetail);
            card.Controls.Add(_prgCpu);
            card.Controls.Add(_lblCpuValue);
            return card;
        }

        private RoundedCardPanel BuildRamCard()
        {
            RoundedCardPanel card = CreateMetricCard("RAM Usage", new Padding(5, 0, 5, 0));
            _lblRamValue = CreateBigValueLabel();
            _prgRam = new ProgressBarEx { Dock = DockStyle.Top, Height = 10, Margin = new Padding(0, 8, 0, 8) };
            _lblRamDetail = CreateDetailLabel();

            card.Controls.Add(_lblRamDetail);
            card.Controls.Add(_prgRam);
            card.Controls.Add(_lblRamValue);
            return card;
        }

        private RoundedCardPanel BuildDiskCard()
        {
            RoundedCardPanel card = CreateMetricCard("Storage Usage", new Padding(10, 0, 0, 0));
            _lblDiskValue = CreateBigValueLabel();
            _prgDisk = new ProgressBarEx { Dock = DockStyle.Top, Height = 10, Margin = new Padding(0, 8, 0, 8) };
            _lblDiskDetail = CreateDetailLabel();

            card.Controls.Add(_lblDiskDetail);
            card.Controls.Add(_prgDisk);
            card.Controls.Add(_lblDiskValue);
            return card;
        }

        private RoundedCardPanel BuildSystemInfoCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);

            Label header = CreateCardHeader("System & Architecture");
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 6;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblOsValue = AddKeyValueRow(grid, 0, "Operating System");
            _lblBuildValue = AddKeyValueRow(grid, 1, "Version / Build");
            _lblOsArchValue = AddKeyValueRow(grid, 2, "OS Architecture");
            _lblProcArchValue = AddKeyValueRow(grid, 3, "App Process");
            _lblUptimeValue = AddKeyValueRow(grid, 4, "System Uptime");
            _lblHardwareValue = AddKeyValueRow(grid, 5, "Device / Battery");

            card.Controls.Add(grid);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildCleanupCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 0);

            Label header = CreateCardHeader("Last Cleanup Report");
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 3;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblCleanupTimeValue = AddKeyValueRow(grid, 0, "Last Run");
            _lblCleanupRecoveredValue = AddKeyValueRow(grid, 1, "Recovered");
            _lblCleanupFilesValue = AddKeyValueRow(grid, 2, "Files Processed");

            Label note = new Label();
            note.Text = "Junk Cleaner will be enabled in Phase 2 with scan-first preview.";
            note.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            note.ForeColor = ThemePalette.TextSecondary;
            note.Dock = DockStyle.Bottom;
            note.Height = 24;

            card.Controls.Add(grid);
            card.Controls.Add(note);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildDrivesCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 210;

            Label header = CreateCardHeader("Fixed Drives");

            _lvDrives = new ListView();
            _lvDrives.Dock = DockStyle.Fill;
            _lvDrives.View = View.Details;
            _lvDrives.FullRowSelect = true;
            _lvDrives.GridLines = false;
            _lvDrives.BorderStyle = BorderStyle.None;
            _lvDrives.BackColor = ThemePalette.White;
            _lvDrives.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _lvDrives.HeaderStyle = ColumnHeaderStyle.Nonclickable;

            _lvDrives.Columns.Add("Drive", 80);
            _lvDrives.Columns.Add("Label", 140);
            _lvDrives.Columns.Add("File System", 90);
            _lvDrives.Columns.Add("Used", 110);
            _lvDrives.Columns.Add("Available", 110);
            _lvDrives.Columns.Add("Total", 110);
            _lvDrives.Columns.Add("Usage", 80);

            card.Controls.Add(_lvDrives);
            card.Controls.Add(header);
            return card;
        }

        private static RoundedCardPanel CreateMetricCard(string title, Padding margin)
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = margin;

            Label lblTitle = CreateCardHeader(title);
            card.Controls.Add(lblTitle);
            return card;
        }

        private static Label CreateCardHeader(string text)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lbl.ForeColor = ThemePalette.TextSecondary;
            lbl.Dock = DockStyle.Top;
            lbl.Height = 26;
            return lbl;
        }

        private static Label CreateBigValueLabel()
        {
            Label lbl = new Label();
            lbl.Text = "--";
            lbl.Font = new Font("Segoe UI", 24f, FontStyle.Bold);
            lbl.ForeColor = ThemePalette.TextPrimary;
            lbl.Dock = DockStyle.Top;
            lbl.Height = 46;
            return lbl;
        }

        private static Label CreateDetailLabel()
        {
            Label lbl = new Label();
            lbl.Text = "Loading...";
            lbl.UseMnemonic = false;
            lbl.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            lbl.ForeColor = ThemePalette.TextSecondary;
            lbl.Dock = DockStyle.Fill;
            return lbl;
        }

        private static Label AddKeyValueRow(TableLayoutPanel grid, int rowIndex, string keyText)
        {
            Label key = new Label();
            key.Text = keyText;
            key.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            key.ForeColor = ThemePalette.TextSecondary;
            key.Dock = DockStyle.Fill;
            key.TextAlign = ContentAlignment.MiddleLeft;

            Label val = new Label();
            val.Text = "--";
            val.UseMnemonic = false;
            val.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            val.ForeColor = ThemePalette.TextPrimary;
            val.Dock = DockStyle.Fill;
            val.TextAlign = ContentAlignment.MiddleLeft;

            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            grid.Controls.Add(key, 0, rowIndex);
            grid.Controls.Add(val, 1, rowIndex);
            return val;
        }

        private void RefreshDashboardAsync()
        {
            if (_isRefreshing || IsDisposed)
            {
                return;
            }

            _isRefreshing = true;
            _btnRefresh.Enabled = false;

            Task.Factory.StartNew(delegate
            {
                return _dashboardService.CaptureSnapshot();
            }).ContinueWith(delegate(Task<SystemSnapshot> task)
            {
                if (IsDisposed)
                {
                    return;
                }

                try
                {
                    if (task.IsFaulted)
                    {
                        _logger.Error("DashboardForm", "Snapshot capture failed.", task.Exception);
                        _lblSubtitle.Text = "Unable to refresh some metrics. Check logs for details.";
                    }
                    else if (task.Result != null)
                    {
                        ApplySnapshot(task.Result);
                    }
                }
                finally
                {
                    _isRefreshing = false;
                    _btnRefresh.Enabled = true;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ApplySnapshot(SystemSnapshot snapshot)
        {
            string machine = snapshot.OsInfo != null && !string.IsNullOrEmpty(snapshot.OsInfo.MachineName)
                ? snapshot.OsInfo.MachineName
                : Environment.MachineName;

            _lblSubtitle.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Host: {0}  •  Last updated {1:HH:mm:ss}",
                machine,
                DateTime.Now);

            // CPU
            if (snapshot.Cpu != null)
            {
                _lblCpuValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.Cpu.UsagePercent);
                _prgCpu.Value = snapshot.Cpu.UsagePercent;
                _prgCpu.FillColor = snapshot.Cpu.UsagePercent >= 85.0 ? ThemePalette.WarningAmber : ThemePalette.PrimaryBlue;
                _lblCpuDetail.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} ({1} logical cores)",
                    snapshot.Cpu.ProcessorName ?? "CPU",
                    snapshot.Cpu.LogicalProcessorCount);
            }

            // RAM
            if (snapshot.Memory != null)
            {
                _lblRamValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.Memory.UsagePercent);
                _prgRam.Value = snapshot.Memory.UsagePercent;
                _prgRam.FillColor = snapshot.Memory.UsagePercent >= 85.0 ? ThemePalette.WarningAmber : ThemePalette.PrimaryBlue;
                _lblRamDetail.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Used {0} / {1}  •  {2} available",
                    ByteFormatter.FormatBytes(snapshot.Memory.UsedPhysicalBytes),
                    ByteFormatter.FormatBytes(snapshot.Memory.TotalPhysicalBytes),
                    ByteFormatter.FormatBytes(snapshot.Memory.AvailablePhysicalBytes));
            }

            // Storage
            _lblDiskValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", snapshot.TotalDiskUsagePercent);
            _prgDisk.Value = snapshot.TotalDiskUsagePercent;
            _prgDisk.FillColor = snapshot.TotalDiskUsagePercent >= 90.0 ? ThemePalette.WarningAmber : ThemePalette.PrimaryBlue;
            _lblDiskDetail.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Available {0} of {1}",
                ByteFormatter.FormatBytes(snapshot.TotalDiskAvailableBytes),
                ByteFormatter.FormatBytes(snapshot.TotalDiskBytes));

            // OS & Architecture
            if (snapshot.OsInfo != null)
            {
                _lblOsValue.Text = snapshot.OsInfo.WindowsProductName;
                _lblBuildValue.Text = string.IsNullOrEmpty(snapshot.OsInfo.DisplayVersion)
                    ? string.Format(CultureInfo.InvariantCulture, "{0} (Build {1})", snapshot.OsInfo.WindowsVersion, snapshot.OsInfo.BuildNumber)
                    : string.Format(CultureInfo.InvariantCulture, "{0} ({1}, Build {2})", snapshot.OsInfo.DisplayVersion, snapshot.OsInfo.WindowsVersion, snapshot.OsInfo.BuildNumber);
                _lblOsArchValue.Text = snapshot.OsInfo.OsArchitectureLabel;
                _lblProcArchValue.Text = snapshot.OsInfo.ProcessArchitectureLabel;
                _lblUptimeValue.Text = ByteFormatter.FormatUptime(snapshot.OsInfo.SystemUptime);
                _lblHardwareValue.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}  •  {1}",
                    snapshot.OsInfo.FormFactor ?? "Desktop",
                    snapshot.OsInfo.BatterySummary ?? "N/A");
            }

            // Last Cleanup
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

            // Drives
            UpdateDriveList(snapshot.Disks);
        }

        private void UpdateDriveList(IList<DiskInfo> disks)
        {
            _lvDrives.BeginUpdate();
            try
            {
                _lvDrives.Items.Clear();
                if (disks == null) return;

                for (int i = 0; i < disks.Count; i++)
                {
                    DiskInfo d = disks[i];
                    ListViewItem item = new ListViewItem(d.Name);
                    item.SubItems.Add(d.VolumeLabel);
                    item.SubItems.Add(d.DriveFormat);
                    item.SubItems.Add(ByteFormatter.FormatBytes(d.UsedSpaceBytes));
                    item.SubItems.Add(ByteFormatter.FormatBytes(d.AvailableFreeSpaceBytes));
                    item.SubItems.Add(ByteFormatter.FormatBytes(d.TotalSizeBytes));
                    item.SubItems.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", d.UsagePercent));
                    _lvDrives.Items.Add(item);
                }
            }
            finally
            {
                _lvDrives.EndUpdate();
            }
        }
    }
}
