using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private readonly Action<string> _navigateAction;
        private readonly Timer _refreshTimer;
        private bool _isRefreshing;

        // Top Welcome Header
        private Label _lblSubtitle;
        private Label _lblTopHealthPill;
        private Label _lblLastUpdatedPill;
        private ModernButton _btnRefresh;

        // Row 1: Health Gauge + CPU + RAM + Storage
        private HealthGaugeControl _healthGauge;
        private Label _lblGaugeBadge;
        private Label _lblGaugeDesc;
        private Label _lblCheckCpu;
        private Label _lblCheckStorage;
        private Label _lblCheckMemory;
        private Label _lblCheckCleanup;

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
        private AreaLineChartControl _diskSparkline;

        // Row 2: Performance Overview + System Information
        private MultiSeriesChartControl _perfChart;
        private Label _lblOsValue;
        private Label _lblVersionValue;
        private Label _lblArchValue;
        private Label _lblProcessorValue;
        private Label _lblInstalledRamValue;
        private Label _lblUptimeValue;
        private Label _lblDeviceTypeValue;

        // Row 3: Drive Overview + Quick Actions + Cleanup Summary
        private TableLayoutPanel _drivesGrid;
        private Label _lblCleanupTimeValue;
        private Label _lblCleanupRecoveredValue;
        private Label _lblCleanupFilesValue;
        private readonly ToolTip _infoTip = new ToolTip();

        public DashboardForm(IDashboardService dashboardService, IAppLogger logger, Action<string> navigateAction)
        {
            if (dashboardService == null) throw new ArgumentNullException("dashboardService");
            if (logger == null) throw new ArgumentNullException("logger");

            _dashboardService = dashboardService;
            _logger = logger;
            _navigateAction = navigateAction;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(22, 16, 22, 18);

            InitializeLayout();

            _refreshTimer = new Timer();
            _refreshTimer.Interval = 1000;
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

            root.Controls.Add(BuildWelcomeBar());

            // Row 1: 4 cards (Health Gauge + CPU + RAM + Storage)
            TableLayoutPanel row1 = new TableLayoutPanel();
            row1.Dock = DockStyle.Top;
            row1.Height = 178;
            row1.ColumnCount = 4;
            row1.RowCount = 1;
            row1.Margin = new Padding(0, 0, 0, 14);
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.6f));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.6f));
            row1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.8f));

            row1.Controls.Add(BuildHealthGaugeCard(), 0, 0);
            row1.Controls.Add(BuildCpuCard(), 1, 0);
            row1.Controls.Add(BuildRamCard(), 2, 0);
            row1.Controls.Add(BuildDiskCard(), 3, 0);
            root.Controls.Add(row1);

            // Row 2: Performance Overview (62%) + System Information (38%)
            TableLayoutPanel row2 = new TableLayoutPanel();
            row2.Dock = DockStyle.Top;
            row2.Height = 248;
            row2.ColumnCount = 2;
            row2.RowCount = 1;
            row2.Margin = new Padding(0, 0, 0, 14);
            row2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
            row2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));

            row2.Controls.Add(BuildPerformanceOverviewCard(), 0, 0);
            row2.Controls.Add(BuildSystemInfoCard(), 1, 0);
            root.Controls.Add(row2);

            // Row 3: Drive Overview (38%) + Quick Actions (34%) + Cleanup Summary (28%)
            TableLayoutPanel row3 = new TableLayoutPanel();
            row3.Dock = DockStyle.Top;
            row3.Height = 178;
            row3.ColumnCount = 3;
            row3.RowCount = 1;
            row3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            row3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
            row3.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));

            row3.Controls.Add(BuildDriveOverviewCard(), 0, 0);
            row3.Controls.Add(BuildQuickActionsCard(), 1, 0);
            row3.Controls.Add(BuildCleanupSummaryCard(), 2, 0);
            root.Controls.Add(row3);

            Controls.Add(root);
        }

        private Panel BuildWelcomeBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 62;
            bar.Margin = new Padding(0, 0, 0, 12);

            string userName = string.IsNullOrWhiteSpace(Environment.UserName) ? "User" : Environment.UserName;
            Label lblWelcome = new Label();
            lblWelcome.Text = "Welcome Back, " + userName + "!";
            lblWelcome.UseMnemonic = false;
            lblWelcome.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            lblWelcome.ForeColor = ThemePalette.TextPrimary;
            lblWelcome.AutoSize = true;
            lblWelcome.Location = new Point(2, 4);

            _lblSubtitle = new Label();
            _lblSubtitle.Text = "Your PC is running smoothly. Keep it optimized for the best performance.";
            _lblSubtitle.UseMnemonic = false;
            _lblSubtitle.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _lblSubtitle.ForeColor = ThemePalette.TextSecondary;
            _lblSubtitle.AutoSize = true;
            _lblSubtitle.Location = new Point(4, 34);

            FlowLayoutPanel rightFlow = new FlowLayoutPanel();
            rightFlow.Dock = DockStyle.Right;
            rightFlow.FlowDirection = FlowDirection.RightToLeft;
            rightFlow.WrapContents = false;
            rightFlow.AutoSize = true;
            rightFlow.Padding = new Padding(0, 12, 0, 0);
            rightFlow.BackColor = Color.Transparent;

            _btnRefresh = new ModernButton();
            _btnRefresh.Text = "Refresh";
            _btnRefresh.Variant = ModernButtonVariant.Primary;
            _btnRefresh.Size = new Size(96, 34);
            _btnRefresh.Margin = new Padding(8, 0, 0, 0);
            _btnRefresh.Click += delegate { RefreshDashboardAsync(); };

            _lblLastUpdatedPill = new Label();
            _lblLastUpdatedPill.Text = "Last Updated: --";
            _lblLastUpdatedPill.UseMnemonic = false;
            _lblLastUpdatedPill.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _lblLastUpdatedPill.ForeColor = ThemePalette.TextSecondary;
            _lblLastUpdatedPill.BackColor = ThemePalette.Surface;
            _lblLastUpdatedPill.AutoSize = true;
            _lblLastUpdatedPill.Padding = new Padding(10, 8, 10, 8);
            _lblLastUpdatedPill.Margin = new Padding(8, 2, 0, 0);

            _lblTopHealthPill = new Label();
            _lblTopHealthPill.Text = "●  System Healthy";
            _lblTopHealthPill.UseMnemonic = false;
            _lblTopHealthPill.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblTopHealthPill.ForeColor = ThemePalette.SuccessGreen;
            _lblTopHealthPill.BackColor = ThemePalette.SuccessLight;
            _lblTopHealthPill.AutoSize = true;
            _lblTopHealthPill.Padding = new Padding(10, 7, 10, 7);
            _lblTopHealthPill.Margin = new Padding(0, 2, 0, 0);

            rightFlow.Controls.Add(_btnRefresh);
            rightFlow.Controls.Add(_lblLastUpdatedPill);
            rightFlow.Controls.Add(_lblTopHealthPill);

            bar.Controls.Add(lblWelcome);
            bar.Controls.Add(_lblSubtitle);
            bar.Controls.Add(rightFlow);
            return bar;
        }

        private RoundedCardPanel BuildHealthGaugeCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);
            card.Padding = new Padding(12);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 136f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _healthGauge = new HealthGaugeControl();
            _healthGauge.Dock = DockStyle.Fill;

            TableLayoutPanel rightStack = new TableLayoutPanel();
            rightStack.Dock = DockStyle.Fill;
            rightStack.ColumnCount = 1;
            rightStack.RowCount = 6;
            rightStack.Padding = new Padding(6, 2, 0, 2);

            _lblGaugeBadge = new Label();
            _lblGaugeBadge.Text = "Healthy";
            _lblGaugeBadge.UseMnemonic = false;
            _lblGaugeBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblGaugeBadge.ForeColor = ThemePalette.SuccessGreen;
            _lblGaugeBadge.BackColor = ThemePalette.SuccessLight;
            _lblGaugeBadge.AutoSize = true;
            _lblGaugeBadge.Padding = new Padding(8, 3, 8, 3);

            _lblGaugeDesc = new Label();
            _lblGaugeDesc.Text = "Base 100 - deductions:";
            _lblGaugeDesc.UseMnemonic = false;
            _lblGaugeDesc.AutoEllipsis = true;
            _lblGaugeDesc.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            _lblGaugeDesc.ForeColor = ThemePalette.TextSecondary;
            _lblGaugeDesc.Dock = DockStyle.Fill;

            _lblCheckCpu = CreateCheckLine("● CPU: --");
            _lblCheckStorage = CreateCheckLine("● Disk: --");
            _lblCheckMemory = CreateCheckLine("● RAM: --");
            _lblCheckCleanup = CreateCheckLine("● Cleanup: --");

            rightStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
            rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

            rightStack.Controls.Add(_lblGaugeBadge, 0, 0);
            rightStack.Controls.Add(_lblGaugeDesc, 0, 1);
            rightStack.Controls.Add(_lblCheckCpu, 0, 2);
            rightStack.Controls.Add(_lblCheckStorage, 0, 3);
            rightStack.Controls.Add(_lblCheckMemory, 0, 4);
            rightStack.Controls.Add(_lblCheckCleanup, 0, 5);

            layout.Controls.Add(_healthGauge, 0, 0);
            layout.Controls.Add(rightStack, 1, 0);
            card.Controls.Add(layout);
            return card;
        }

        private static Label CreateCheckLine(string text)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.UseMnemonic = false;
            lbl.AutoEllipsis = true;
            lbl.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            lbl.ForeColor = ThemePalette.TextPrimary;
            lbl.Dock = DockStyle.Fill;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            return lbl;
        }

        private RoundedCardPanel BuildCpuCard()
        {
            return BuildCompactMetricCard(
                "CPU Usage",
                AppIconKind.Cpu,
                ThemePalette.PrimaryBlue,
                ThemePalette.LightBlue,
                new Padding(4, 0, 4, 0),
                out _lblCpuValue,
                out _prgCpu,
                out _cpuSparkline,
                out _lblCpuDetail);
        }

        private RoundedCardPanel BuildRamCard()
        {
            return BuildCompactMetricCard(
                "RAM Usage",
                AppIconKind.Ram,
                Color.FromArgb(0x6D, 0x5A, 0xE6),
                Color.FromArgb(0xF0, 0xEE, 0xFD),
                new Padding(4, 0, 4, 0),
                out _lblRamValue,
                out _prgRam,
                out _ramSparkline,
                out _lblRamDetail);
        }

        private RoundedCardPanel BuildDiskCard()
        {
            return BuildCompactMetricCard(
                "Storage Usage",
                AppIconKind.Disk,
                Color.FromArgb(0x8B, 0x5C, 0xF6),
                Color.FromArgb(0xF3, 0xEE, 0xFE),
                new Padding(4, 0, 0, 0),
                out _lblDiskValue,
                out _prgDisk,
                out _diskSparkline,
                out _lblDiskDetail);
        }

        private static RoundedCardPanel BuildCompactMetricCard(
            string title,
            AppIconKind iconKind,
            Color accentColor,
            Color iconBackColor,
            Padding margin,
            out Label valueLabel,
            out ProgressBarEx progressBar,
            out AreaLineChartControl sparkline,
            out Label detailLabel)
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = margin;
            card.Padding = new Padding(16, 14, 16, 14);

            Panel topRow = new Panel();
            topRow.Dock = DockStyle.Top;
            topRow.Height = 36;

            PictureBox iconBadge = new PictureBox();
            iconBadge.Size = new Size(32, 32);
            iconBadge.Location = new Point(0, 2);
            iconBadge.BackColor = iconBackColor;
            iconBadge.Paint += delegate(object s, PaintEventArgs e)
            {
                VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle(7, 7, 18, 18), accentColor, 1.75f);
            };

            sparkline = new AreaLineChartControl();
            sparkline.CompactSparkline = true;
            sparkline.LineColor = accentColor;
            sparkline.Size = new Size(88, 30);
            sparkline.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sparkline.Location = new Point(topRow.Width - 90, 2);

            topRow.Controls.Add(iconBadge);
            topRow.Controls.Add(sparkline);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            lblTitle.ForeColor = ThemePalette.TextSecondary;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = 20;

            valueLabel = new Label();
            valueLabel.Text = "--";
            valueLabel.UseMnemonic = false;
            valueLabel.Font = new Font("Segoe UI", 21f, FontStyle.Bold);
            valueLabel.ForeColor = ThemePalette.TextPrimary;
            valueLabel.Dock = DockStyle.Top;
            valueLabel.Height = 38;

            progressBar = new ProgressBarEx();
            progressBar.Dock = DockStyle.Top;
            progressBar.Height = 8;
            progressBar.FillColor = accentColor;
            progressBar.Margin = new Padding(0, 4, 0, 8);

            detailLabel = new Label();
            detailLabel.Text = "Loading...";
            detailLabel.UseMnemonic = false;
            detailLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            detailLabel.ForeColor = ThemePalette.TextSecondary;
            detailLabel.Dock = DockStyle.Fill;
            detailLabel.TextAlign = ContentAlignment.BottomLeft;

            card.Controls.Add(detailLabel);
            card.Controls.Add(progressBar);
            card.Controls.Add(valueLabel);
            card.Controls.Add(lblTitle);
            card.Controls.Add(topRow);
            return card;
        }

        private RoundedCardPanel BuildPerformanceOverviewCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);
            card.Padding = new Padding(18, 14, 18, 14);

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 30;

            Label lblTitle = new Label();
            lblTitle.Text = "Performance Overview";
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 2);

            Panel legendPanel = new Panel();
            legendPanel.Size = new Size(210, 24);
            legendPanel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            legendPanel.Location = new Point(header.Width - 212, 2);
            legendPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Font f = new Font("Segoe UI", 8.4f, FontStyle.Bold))
                {
                    DrawLegendItem(e.Graphics, f, 0, "CPU", MultiSeriesChartControl.CpuColor);
                    DrawLegendItem(e.Graphics, f, 62, "RAM", MultiSeriesChartControl.RamColor);
                    DrawLegendItem(e.Graphics, f, 128, "Storage", MultiSeriesChartControl.DiskColor);
                }
            };

            header.Controls.Add(lblTitle);
            header.Controls.Add(legendPanel);

            _perfChart = new MultiSeriesChartControl();
            _perfChart.Dock = DockStyle.Fill;

            card.Controls.Add(_perfChart);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildSystemInfoCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 0);
            card.Padding = new Padding(18, 14, 18, 14);

            Label header = new Label();
            header.Text = "System Information";
            header.UseMnemonic = false;
            header.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            header.ForeColor = ThemePalette.TextPrimary;
            header.Dock = DockStyle.Top;
            header.Height = 28;

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 7;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblOsValue = AddInfoRow(grid, 0, "Operating System");
            _lblVersionValue = AddInfoRow(grid, 1, "Version");
            _lblArchValue = AddInfoRow(grid, 2, "OS Architecture");
            _lblProcessorValue = AddInfoRow(grid, 3, "Processor");
            _lblInstalledRamValue = AddInfoRow(grid, 4, "Installed RAM");
            _lblUptimeValue = AddInfoRow(grid, 5, "System Uptime");
            _lblDeviceTypeValue = AddInfoRow(grid, 6, "Device Type");

            card.Controls.Add(grid);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildDriveOverviewCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 8, 0);
            card.Padding = new Padding(16, 14, 16, 14);

            Panel header = BuildCardHeaderWithLink("Drive Overview", "View Details ->", delegate
            {
                if (_navigateAction != null) _navigateAction("Disk Analyzer");
            });

            _drivesGrid = new TableLayoutPanel();
            _drivesGrid.Dock = DockStyle.Fill;
            _drivesGrid.ColumnCount = 2;
            _drivesGrid.RowCount = 1;
            _drivesGrid.BackColor = Color.Transparent;
            _drivesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _drivesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            card.Controls.Add(_drivesGrid);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildQuickActionsCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(4, 0, 4, 0);
            card.Padding = new Padding(16, 14, 16, 14);

            Label header = new Label();
            header.Text = "Quick Actions";
            header.UseMnemonic = false;
            header.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            header.ForeColor = ThemePalette.TextPrimary;
            header.Dock = DockStyle.Top;
            header.Height = 28;

            TableLayoutPanel tiles = new TableLayoutPanel();
            tiles.Dock = DockStyle.Fill;
            tiles.ColumnCount = 4;
            tiles.RowCount = 1;
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            tiles.Controls.Add(CreateQuickTile("Run\nCleaner", AppIconKind.Cleaner, ThemePalette.PrimaryBlue, ThemePalette.LightBlue, "Junk Cleaner"), 0, 0);
            tiles.Controls.Add(CreateQuickTile("Health\nCheck", AppIconKind.ShieldCheck, ThemePalette.SuccessGreen, ThemePalette.SuccessLight, "PC Health Check"), 1, 0);
            tiles.Controls.Add(CreateQuickTile("RAM\nManager", AppIconKind.Ram, Color.FromArgb(0x8B, 0x5C, 0xF6), Color.FromArgb(0xF3, 0xEE, 0xFE), "RAM Manager"), 2, 0);
            tiles.Controls.Add(CreateQuickTile("App\nSettings", AppIconKind.Settings, ThemePalette.TextPrimary, ThemePalette.SubtleSurface, "Settings"), 3, 0);

            card.Controls.Add(tiles);
            card.Controls.Add(header);
            return card;
        }

        private Panel CreateQuickTile(string label, AppIconKind iconKind, Color iconColor, Color backColor, string targetModule)
        {
            Panel tile = new Panel();
            tile.Dock = DockStyle.Fill;
            tile.Margin = new Padding(4, 6, 4, 4);
            tile.BackColor = ThemePalette.Surface;
            tile.Cursor = Cursors.Hand;

            bool hovered = false;
            tile.MouseEnter += delegate { hovered = true; tile.Invalidate(); };
            tile.MouseLeave += delegate { hovered = false; tile.Invalidate(); };

            tile.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color bg = hovered
                    ? Color.FromArgb(255, Math.Max(0, backColor.R - 12), Math.Max(0, backColor.G - 10), Math.Max(0, backColor.B - 4))
                    : backColor;

                Rectangle r = new Rectangle(1, hovered ? 0 : 2, tile.Width - 3, tile.Height - 4);
                if (r.Width > 8 && r.Height > 8)
                {
                    using (GraphicsPath path = CreateRoundedRect(r, 10))
                    using (SolidBrush br = new SolidBrush(bg))
                    {
                        e.Graphics.FillPath(br, path);
                    }
                }

                VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle((tile.Width - 24) / 2, hovered ? 14 : 16, 24, 24), iconColor, 1.85f);
                using (Font f = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        label,
                        f,
                        new Rectangle(4, hovered ? 46 : 48, tile.Width - 8, tile.Height - 54),
                        ThemePalette.TextPrimary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
                }
            };

            tile.Click += delegate
            {
                if (_navigateAction != null) _navigateAction(targetModule);
            };
            return tile;
        }

        private static void DrawLegendItem(Graphics g, Font f, int x, string label, Color color)
        {
            using (SolidBrush dot = new SolidBrush(color))
            {
                g.FillEllipse(dot, x, 7, 8, 8);
            }
            TextRenderer.DrawText(g, label, f, new Rectangle(x + 11, 2, 54, 18), ThemePalette.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        private static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private RoundedCardPanel BuildCleanupSummaryCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(8, 0, 0, 0);
            card.Padding = new Padding(16, 14, 16, 14);

            Panel header = BuildCardHeaderWithLink("Cleanup Summary", "Open Cleaner ->", delegate
            {
                if (_navigateAction != null) _navigateAction("Junk Cleaner");
            });

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 3;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblCleanupTimeValue = AddInfoRow(grid, 0, "Last Cleanup");
            _lblCleanupRecoveredValue = AddInfoRow(grid, 1, "Space Recovered");
            _lblCleanupFilesValue = AddInfoRow(grid, 2, "Files Processed");

            card.Controls.Add(grid);
            card.Controls.Add(header);
            return card;
        }

        private static Panel BuildCardHeaderWithLink(string title, string linkText, Action onLinkClick)
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 28;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 2);

            LinkLabel link = new LinkLabel();
            link.Text = linkText;
            link.LinkColor = ThemePalette.PrimaryBlue;
            link.ActiveLinkColor = ThemePalette.PrimaryHover;
            link.LinkBehavior = LinkBehavior.HoverUnderline;
            link.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            link.AutoSize = true;
            link.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            link.Location = new Point(header.Width - 104, 4);
            link.Click += delegate { onLinkClick(); };

            header.Controls.Add(lblTitle);
            header.Controls.Add(link);
            return header;
        }

        private static Label AddInfoRow(TableLayoutPanel grid, int rowIndex, string keyText)
        {
            Label key = new Label();
            key.Text = keyText;
            key.UseMnemonic = false;
            key.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            key.ForeColor = ThemePalette.TextSecondary;
            key.Dock = DockStyle.Fill;
            key.TextAlign = ContentAlignment.MiddleLeft;

            Label val = new Label();
            val.Text = "--";
            val.UseMnemonic = false;
            val.AutoEllipsis = true;
            val.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            val.ForeColor = ThemePalette.TextPrimary;
            val.Dock = DockStyle.Fill;
            val.TextAlign = ContentAlignment.MiddleLeft;

            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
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
            _lblLastUpdatedPill.Text = "Last Updated: " + DateTime.Now.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture);

            double cpu = snapshot.Cpu != null ? snapshot.Cpu.UsagePercent : 0;
            double ram = snapshot.Memory != null ? snapshot.Memory.UsagePercent : 0;
            double disk = snapshot.TotalDiskUsagePercent;

            int cpuDeduct = cpu >= 85 ? 15 : 0;
            int ramDeduct = ram >= 90 ? 20 : (ram >= 78 ? 10 : 0);
            int diskDeduct = disk >= 92 ? 20 : (disk >= 82 ? 10 : 0);
            int score = Math.Max(0, 100 - cpuDeduct - ramDeduct - diskDeduct);

            _healthGauge.Score = score;
            _lblGaugeDesc.Text = (cpuDeduct + ramDeduct + diskDeduct) == 0
                ? "Base 100 • 0 pts deducted"
                : string.Format(CultureInfo.InvariantCulture, "Base 100 • -{0} pts deducted", cpuDeduct + ramDeduct + diskDeduct);

            _lblCheckCpu.Text = cpuDeduct > 0
                ? string.Format(CultureInfo.InvariantCulture, "● CPU {0:0.0}% (-{1} pts)", cpu, cpuDeduct)
                : string.Format(CultureInfo.InvariantCulture, "● CPU {0:0.0}% (0 pts)", cpu);
            _lblCheckCpu.ForeColor = cpuDeduct == 0 ? ThemePalette.SuccessGreen : ThemePalette.WarningAmber;

            _lblCheckMemory.Text = ramDeduct > 0
                ? string.Format(CultureInfo.InvariantCulture, "● RAM {0:0.0}% (-{1} pts)", ram, ramDeduct)
                : string.Format(CultureInfo.InvariantCulture, "● RAM {0:0.0}% (0 pts)", ram);
            _lblCheckMemory.ForeColor = ramDeduct == 0 ? ThemePalette.SuccessGreen : (ram >= 90 ? ThemePalette.DangerRed : ThemePalette.WarningAmber);

            _lblCheckStorage.Text = diskDeduct > 0
                ? string.Format(CultureInfo.InvariantCulture, "● Disk {0:0.0}% (-{1} pts)", disk, diskDeduct)
                : string.Format(CultureInfo.InvariantCulture, "● Disk {0:0.0}% (0 pts)", disk);
            _lblCheckStorage.ForeColor = diskDeduct == 0 ? ThemePalette.SuccessGreen : (disk >= 92 ? ThemePalette.DangerRed : ThemePalette.WarningAmber);

            bool hasCleanup = snapshot.LastCleanup != null && snapshot.LastCleanup.HasRun;
            _lblCheckCleanup.Text = hasCleanup ? "● Cleanup: Completed" : "● Cleanup: Never run";
            _lblCheckCleanup.ForeColor = hasCleanup ? ThemePalette.SuccessGreen : ThemePalette.WarningAmber;
            if (score >= 85)
            {
                _lblGaugeBadge.Text = "Excellent";
                _lblGaugeBadge.ForeColor = ThemePalette.SuccessGreen;
                _lblGaugeBadge.BackColor = ThemePalette.SuccessLight;
                _lblTopHealthPill.Text = "●  System Healthy";
                _lblTopHealthPill.ForeColor = ThemePalette.SuccessGreen;
                _lblTopHealthPill.BackColor = ThemePalette.SuccessLight;
            }
            else if (score >= 65)
            {
                _lblGaugeBadge.Text = "Fair";
                _lblGaugeBadge.ForeColor = ThemePalette.WarningAmber;
                _lblGaugeBadge.BackColor = ThemePalette.WarningLight;
                _lblTopHealthPill.Text = "●  Moderate Load";
                _lblTopHealthPill.ForeColor = ThemePalette.WarningAmber;
                _lblTopHealthPill.BackColor = ThemePalette.WarningLight;
            }
            else
            {
                _lblGaugeBadge.Text = "Attention";
                _lblGaugeBadge.ForeColor = ThemePalette.DangerRed;
                _lblGaugeBadge.BackColor = ThemePalette.DangerLight;
                _lblTopHealthPill.Text = "●  Attention Needed";
                _lblTopHealthPill.ForeColor = ThemePalette.DangerRed;
                _lblTopHealthPill.BackColor = ThemePalette.DangerLight;
            }

            if (snapshot.Cpu != null)
            {
                _lblCpuValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", cpu);
                _prgCpu.Value = cpu;
                _cpuSparkline.AddSample(cpu);
                _lblCpuDetail.Text = string.Format(CultureInfo.InvariantCulture, "{0} Logical Cores", snapshot.Cpu.LogicalProcessorCount);
                _lblProcessorValue.Text = snapshot.Cpu.ProcessorName ?? "CPU";
                _infoTip.SetToolTip(_lblProcessorValue, _lblProcessorValue.Text);
            }

            if (snapshot.Memory != null)
            {
                _lblRamValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", ram);
                _prgRam.Value = ram;
                _ramSparkline.AddSample(ram);
                _lblRamDetail.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} / {1}",
                    ByteFormatter.FormatBytes(snapshot.Memory.UsedPhysicalBytes),
                    ByteFormatter.FormatBytes(snapshot.Memory.TotalPhysicalBytes));
                _lblInstalledRamValue.Text = ByteFormatter.FormatBytes(snapshot.Memory.TotalPhysicalBytes);
            }

            _lblDiskValue.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", disk);
            _prgDisk.Value = disk;
            _diskSparkline.AddSample(disk);
            _lblDiskDetail.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0} / {1}",
                ByteFormatter.FormatBytes(snapshot.TotalDiskUsedBytes),
                ByteFormatter.FormatBytes(snapshot.TotalDiskBytes));

            _perfChart.AddSample(cpu, ram, disk);

            if (snapshot.OsInfo != null)
            {
                _lblOsValue.Text = snapshot.OsInfo.WindowsProductName;
                _lblVersionValue.Text = string.IsNullOrEmpty(snapshot.OsInfo.DisplayVersion)
                    ? string.Format(CultureInfo.InvariantCulture, "Build {0}", snapshot.OsInfo.BuildNumber)
                    : string.Format(CultureInfo.InvariantCulture, "{0} (Build {1})", snapshot.OsInfo.DisplayVersion, snapshot.OsInfo.BuildNumber);
                _lblArchValue.Text = snapshot.OsInfo.OsArchitectureLabel;
                _lblUptimeValue.Text = ByteFormatter.FormatUptime(snapshot.OsInfo.SystemUptime);
                _lblDeviceTypeValue.Text = snapshot.OsInfo.FormFactor ?? "Desktop";
            }

            if (snapshot.LastCleanup != null && snapshot.LastCleanup.HasRun && snapshot.LastCleanup.LastCleanupUtc.HasValue)
            {
                _lblCleanupTimeValue.Text = snapshot.LastCleanup.LastCleanupUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                _lblCleanupRecoveredValue.Text = ByteFormatter.FormatBytes(snapshot.LastCleanup.RecoveredBytes);
                _lblCleanupFilesValue.Text = snapshot.LastCleanup.DeletedFilesCount.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                _lblCleanupTimeValue.Text = "Never run";
                _lblCleanupRecoveredValue.Text = "0 B";
                _lblCleanupFilesValue.Text = "0";
            }

            UpdateDriveCards(snapshot.Disks);
        }

        private void UpdateDriveCards(IList<DiskInfo> disks)
        {
            _drivesGrid.SuspendLayout();
            try
            {
                _drivesGrid.Controls.Clear();
                if (disks == null) return;

                int maxCards = Math.Min(2, disks.Count);
                for (int i = 0; i < maxCards; i++)
                {
                    DiskInfo d = disks[i];
                    Panel card = new Panel();
                    card.Dock = DockStyle.Fill;
                    card.Margin = i == 0 ? new Padding(0, 6, 5, 4) : new Padding(5, 6, 0, 4);
                    card.BackColor = ThemePalette.SubtleSurface;

                    Label lblName = new Label();
                    lblName.Text = string.Format(CultureInfo.InvariantCulture, "{0} ({1})", d.Name.TrimEnd('\\'), d.VolumeLabel);
                    lblName.UseMnemonic = false;
                    lblName.AutoEllipsis = true;
                    lblName.Font = new Font("Segoe UI", 8.6f, FontStyle.Bold);
                    lblName.ForeColor = ThemePalette.TextPrimary;
                    lblName.Location = new Point(10, 10);
                    lblName.Size = new Size(146, 18);
                    _infoTip.SetToolTip(lblName, lblName.Text);

                    Label lblCap = new Label();
                    lblCap.Text = string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} / {1}",
                        ByteFormatter.FormatBytes(d.UsedSpaceBytes),
                        ByteFormatter.FormatBytes(d.TotalSizeBytes));
                    lblCap.UseMnemonic = false;
                    lblCap.Font = new Font("Segoe UI", 7.8f, FontStyle.Regular);
                    lblCap.ForeColor = ThemePalette.TextSecondary;
                    lblCap.Location = new Point(10, 34);
                    lblCap.Size = new Size(146, 16);

                    ProgressBarEx bar = new ProgressBarEx();
                    bar.Location = new Point(10, 58);
                    bar.Size = new Size(140, 7);
                    bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                    bar.Value = d.UsagePercent;
                    bar.FillColor = d.UsagePercent >= 85 ? ThemePalette.WarningAmber : ThemePalette.PrimaryBlue;

                    Label lblPct = new Label();
                    lblPct.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", d.UsagePercent);
                    lblPct.UseMnemonic = false;
                    lblPct.Font = new Font("Segoe UI", 8.4f, FontStyle.Bold);
                    lblPct.ForeColor = ThemePalette.TextPrimary;
                    lblPct.Location = new Point(10, 74);
                    lblPct.AutoSize = true;

                    card.Controls.Add(lblName);
                    card.Controls.Add(lblCap);
                    card.Controls.Add(bar);
                    card.Controls.Add(lblPct);
                    _drivesGrid.Controls.Add(card, i, 0);
                }
            }
            finally
            {
                _drivesGrid.ResumeLayout(true);
            }
        }
    }
}
