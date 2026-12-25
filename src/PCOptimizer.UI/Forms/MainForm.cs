using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class MainForm : Form
    {
        private readonly IAppLogger _logger;
        private readonly DashboardForm _dashboardView;
        private readonly Panel _sidebar;
        private readonly Panel _topHeader;
        private readonly Panel _contentHost;
        private readonly Button _btnToggleSidebar;
        private readonly PictureBox _picLogo;
        private readonly Label _lblBrand;
        private readonly Label _lblVersionFooter;
        private readonly Label _lblPageTitle;
        private readonly Label _lblBreadcrumb;
        private readonly Label _lblStatusPill;
        private readonly ModernButton _btnHeaderRefresh;
        private readonly ToolTip _sidebarToolTip;

        private readonly List<SidebarButton> _navButtons = new List<SidebarButton>();
        private readonly Dictionary<SidebarButton, Control> _views = new Dictionary<SidebarButton, Control>();
        private bool _isSidebarCollapsed;

        public MainForm(
            IDashboardService dashboardService,
            IUpdateService updateService,
            ILicenseService licenseService,
            IAppLogger logger)
        {
            if (dashboardService == null) throw new ArgumentNullException("dashboardService");
            if (updateService == null) throw new ArgumentNullException("updateService");
            if (licenseService == null) throw new ArgumentNullException("licenseService");
            if (logger == null) throw new ArgumentNullException("logger");

            _logger = logger;
            _dashboardView = new DashboardForm(dashboardService, logger);
            _sidebarToolTip = new ToolTip();

            Text = "PC Optimizer";
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Ignore if executable icon cannot be extracted.
            }

            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(1024, 660);
            Size = new Size(1240, 780);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ThemePalette.MainBackground;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            // Sidebar
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = 236;
            _sidebar.BackColor = ThemePalette.SidebarBackground;

            Panel sidebarBorder = new Panel();
            sidebarBorder.Dock = DockStyle.Right;
            sidebarBorder.Width = 1;
            sidebarBorder.BackColor = ThemePalette.Border;
            _sidebar.Controls.Add(sidebarBorder);

            Panel brandHeader = new Panel();
            brandHeader.Dock = DockStyle.Top;
            brandHeader.Height = 64;

            _picLogo = new PictureBox();
            _picLogo.Size = new Size(28, 28);
            _picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            _picLogo.Location = new Point(16, 18);
            _picLogo.Image = LoadEmbeddedLogo();

            _lblBrand = new Label();
            _lblBrand.Text = "PC Optimizer";
            _lblBrand.UseMnemonic = false;
            _lblBrand.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _lblBrand.ForeColor = ThemePalette.TextPrimary;
            _lblBrand.AutoSize = true;
            _lblBrand.Location = new Point(52, 20);

            _btnToggleSidebar = new Button();
            _btnToggleSidebar.Text = "≡";
            _btnToggleSidebar.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            _btnToggleSidebar.ForeColor = ThemePalette.TextSecondary;
            _btnToggleSidebar.BackColor = ThemePalette.SidebarBackground;
            _btnToggleSidebar.FlatStyle = FlatStyle.Flat;
            _btnToggleSidebar.FlatAppearance.BorderSize = 0;
            _btnToggleSidebar.Size = new Size(34, 34);
            _btnToggleSidebar.Location = new Point(190, 15);
            _btnToggleSidebar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnToggleSidebar.Cursor = Cursors.Hand;
            _btnToggleSidebar.Click += delegate { ToggleSidebar(); };

            brandHeader.Controls.Add(_picLogo);
            brandHeader.Controls.Add(_lblBrand);
            brandHeader.Controls.Add(_btnToggleSidebar);

            Panel footerPanel = new Panel();
            footerPanel.Dock = DockStyle.Bottom;
            footerPanel.Height = 44;
            footerPanel.Padding = new Padding(16, 0, 16, 0);

            _lblVersionFooter = new Label();
            _lblVersionFooter.Text = string.Format("v0.1.0 • {0}", Environment.Is64BitProcess ? "x64" : "x86");
            _lblVersionFooter.UseMnemonic = false;
            _lblVersionFooter.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            _lblVersionFooter.ForeColor = ThemePalette.TextSecondary;
            _lblVersionFooter.Dock = DockStyle.Fill;
            _lblVersionFooter.TextAlign = ContentAlignment.MiddleLeft;
            footerPanel.Controls.Add(_lblVersionFooter);

            // Main area (Top header + content host)
            Panel mainContainer = new Panel();
            mainContainer.Dock = DockStyle.Fill;
            mainContainer.BackColor = ThemePalette.MainBackground;

            _topHeader = new Panel();
            _topHeader.Dock = DockStyle.Top;
            _topHeader.Height = 64;
            _topHeader.BackColor = ThemePalette.Surface;

            Panel headerBorder = new Panel();
            headerBorder.Dock = DockStyle.Bottom;
            headerBorder.Height = 1;
            headerBorder.BackColor = ThemePalette.Border;

            _lblBreadcrumb = new Label();
            _lblBreadcrumb.Text = "PC Optimizer  /  Dashboard";
            _lblBreadcrumb.UseMnemonic = false;
            _lblBreadcrumb.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _lblBreadcrumb.ForeColor = ThemePalette.TextSecondary;
            _lblBreadcrumb.AutoSize = true;
            _lblBreadcrumb.Location = new Point(24, 10);

            _lblPageTitle = new Label();
            _lblPageTitle.Text = "Dashboard";
            _lblPageTitle.UseMnemonic = false;
            _lblPageTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            _lblPageTitle.ForeColor = ThemePalette.TextPrimary;
            _lblPageTitle.AutoSize = true;
            _lblPageTitle.Location = new Point(24, 27);

            _btnHeaderRefresh = new ModernButton();
            _btnHeaderRefresh.Text = "Refresh";
            _btnHeaderRefresh.Variant = ModernButtonVariant.Secondary;
            _btnHeaderRefresh.Size = new Size(92, 32);
            _btnHeaderRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnHeaderRefresh.Location = new Point(_topHeader.Width - 116, 16);
            _btnHeaderRefresh.Click += delegate { _dashboardView.TriggerManualRefresh(); };

            _lblStatusPill = new Label();
            _lblStatusPill.Text = "  ● Live Monitoring  ";
            _lblStatusPill.UseMnemonic = false;
            _lblStatusPill.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblStatusPill.ForeColor = ThemePalette.SuccessGreen;
            _lblStatusPill.BackColor = ThemePalette.SuccessLight;
            _lblStatusPill.AutoSize = true;
            _lblStatusPill.Padding = new Padding(6, 4, 6, 4);
            _lblStatusPill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblStatusPill.Location = new Point(_topHeader.Width - 266, 20);

            _topHeader.Controls.Add(headerBorder);
            _topHeader.Controls.Add(_lblBreadcrumb);
            _topHeader.Controls.Add(_lblPageTitle);
            _topHeader.Controls.Add(_lblStatusPill);
            _topHeader.Controls.Add(_btnHeaderRefresh);

            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = ThemePalette.MainBackground;

            mainContainer.Controls.Add(_contentHost);
            mainContainer.Controls.Add(_topHeader);

            Controls.Add(mainContainer);
            Controls.Add(_sidebar);

            // Navigation items (added bottom-up for DockStyle.Top)
            Control settingsView = new SettingsControl(_logger, updateService);
            Control licenseView = new LicenseControl(licenseService, _logger);
            Control toolsView = new PlaceholderModuleControl(
                AppIconKind.Tools,
                "System Tools",
                "PHASE 4",
                "Diagnostics, installed applications, running processes, network adapters, and Windows system integrity utilities.",
                new[] { "Power plan & performance diagnostics", "Network adapter & DNS cache tools", "Installed applications & running processes" });
            Control diskView = new PlaceholderModuleControl(
                AppIconKind.Disk,
                "Disk Analyzer",
                "PHASE 4",
                "Visual storage breakdown, folder-wise space usage, large file finder, and content-hash duplicate detection.",
                new[] { "Folder-wise storage usage breakdown", "Large & old file discovery", "SHA-256 duplicate file finder (no auto-delete)" });
            Control startupView = new PlaceholderModuleControl(
                AppIconKind.Startup,
                "Startup Manager",
                "PHASE 4",
                "Inspect Windows startup entries, scheduled tasks, and publisher info with reversible enable/disable controls.",
                new[] { "Registry & Startup folder discovery", "Publisher & impact inspection", "Reversible enable/disable with confirmation" });
            Control ramView = new PlaceholderModuleControl(
                AppIconKind.Ram,
                "RAM Optimizer",
                "PHASE 3",
                "Monitor physical, cached, and per-process memory usage with optional standby-list purge when justified.",
                new[] { "Top RAM-consuming processes", "Memory history & usage alerts", "Optional standby-list purge with warning" });
            Control cleanerView = new PlaceholderModuleControl(
                AppIconKind.Cleaner,
                "Junk Cleaner",
                "PHASE 2",
                "Safe scan-first, preview-before-delete cleanup for temporary files, caches, and Recycle Bin.",
                new[] { "User Temp, Windows Temp & Recycle Bin", "Browser & Thumbnail caches with preview", "Protected folder exclusions & detailed report" });

            SidebarButton btnSettings = AddNavItem(AppIconKind.Settings, "Settings", settingsView);
            SidebarButton btnLicense = AddNavItem(AppIconKind.License, "License", licenseView);
            SidebarButton btnTools = AddNavItem(AppIconKind.Tools, "System Tools", toolsView);
            SidebarButton btnDisk = AddNavItem(AppIconKind.Disk, "Disk Analyzer", diskView);
            SidebarButton btnStartup = AddNavItem(AppIconKind.Startup, "Startup Manager", startupView);
            SidebarButton btnRam = AddNavItem(AppIconKind.Ram, "RAM Optimizer", ramView);
            SidebarButton btnCleaner = AddNavItem(AppIconKind.Cleaner, "Junk Cleaner", cleanerView);
            SidebarButton btnDashboard = AddNavItem(AppIconKind.Dashboard, "Dashboard", _dashboardView);

            _sidebar.Controls.Add(footerPanel);
            _sidebar.Controls.Add(btnSettings);
            _sidebar.Controls.Add(btnLicense);
            _sidebar.Controls.Add(btnTools);
            _sidebar.Controls.Add(btnDisk);
            _sidebar.Controls.Add(btnStartup);
            _sidebar.Controls.Add(btnRam);
            _sidebar.Controls.Add(btnCleaner);
            _sidebar.Controls.Add(btnDashboard);
            _sidebar.Controls.Add(brandHeader);

            ActivateNavItem(btnDashboard);
        }

        private SidebarButton AddNavItem(AppIconKind icon, string label, Control view)
        {
            SidebarButton btn = new SidebarButton(icon, label);
            btn.Click += delegate { ActivateNavItem(btn); };
            _sidebarToolTip.SetToolTip(btn, label);
            _navButtons.Add(btn);
            _views[btn] = view;
            return btn;
        }

        private void ActivateNavItem(SidebarButton selected)
        {
            for (int i = 0; i < _navButtons.Count; i++)
            {
                _navButtons[i].IsActive = (_navButtons[i] == selected);
            }

            _lblPageTitle.Text = selected.LabelText;
            _lblBreadcrumb.Text = "PC Optimizer  /  " + selected.LabelText;

            Control nextView = _views[selected];
            bool isDashboard = (nextView == _dashboardView);
            _btnHeaderRefresh.Visible = isDashboard;
            _lblStatusPill.Text = isDashboard ? "  ● Live Monitoring  " : "  ● Standard User  ";

            _contentHost.SuspendLayout();
            try
            {
                _contentHost.Controls.Clear();
                nextView.Dock = DockStyle.Fill;
                _contentHost.Controls.Add(nextView);
            }
            finally
            {
                _contentHost.ResumeLayout(true);
            }

            if (isDashboard)
            {
                _dashboardView.StartMonitoring();
            }
            else
            {
                _dashboardView.StopMonitoring();
            }

            _logger.Info("Navigation", "Switched view to " + selected.LabelText);
        }

        private void ToggleSidebar()
        {
            _isSidebarCollapsed = !_isSidebarCollapsed;
            _sidebar.Width = _isSidebarCollapsed ? 68 : 236;
            _picLogo.Visible = !_isSidebarCollapsed;
            _lblBrand.Visible = !_isSidebarCollapsed;
            _lblVersionFooter.Visible = !_isSidebarCollapsed;
            _btnToggleSidebar.Location = _isSidebarCollapsed ? new Point(17, 15) : new Point(190, 15);

            for (int i = 0; i < _navButtons.Count; i++)
            {
                _navButtons[i].IsCollapsed = _isSidebarCollapsed;
            }
        }

        private static Image LoadEmbeddedLogo()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("PCOptimizer.UI.Assets.logo.png"))
                {
                    if (stream != null)
                    {
                        return Image.FromStream(stream);
                    }
                }
            }
            catch
            {
                // Ignore if embedded logo cannot be loaded.
            }
            return null;
        }
    }
}
