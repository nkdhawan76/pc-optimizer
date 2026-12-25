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
        private readonly Panel _contentHost;
        private readonly Button _btnToggleSidebar;
        private readonly PictureBox _picLogo;
        private readonly Label _lblBrand;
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

            Text = "PC Optimizer";
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Ignore if executable icon cannot be extracted.
            }
            MinimumSize = new Size(960, 620);
            Size = new Size(1160, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ThemePalette.White;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = 224;
            _sidebar.BackColor = ThemePalette.SidebarBackground;

            Panel sidebarBorder = new Panel();
            sidebarBorder.Dock = DockStyle.Right;
            sidebarBorder.Width = 1;
            sidebarBorder.BackColor = ThemePalette.Border;
            _sidebar.Controls.Add(sidebarBorder);

            Panel brandHeader = new Panel();
            brandHeader.Dock = DockStyle.Top;
            brandHeader.Height = 60;
            brandHeader.Padding = new Padding(12, 12, 12, 8);

            _picLogo = new PictureBox();
            _picLogo.Size = new Size(26, 26);
            _picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            _picLogo.Location = new Point(14, 17);
            _picLogo.Image = LoadEmbeddedLogo();

            _lblBrand = new Label();
            _lblBrand.Text = "PC Optimizer";
            _lblBrand.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _lblBrand.ForeColor = ThemePalette.PrimaryBlue;
            _lblBrand.AutoSize = true;
            _lblBrand.Location = new Point(46, 18);

            _btnToggleSidebar = new Button();
            _btnToggleSidebar.Text = "≡";
            _btnToggleSidebar.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _btnToggleSidebar.ForeColor = ThemePalette.TextSecondary;
            _btnToggleSidebar.BackColor = ThemePalette.SidebarBackground;
            _btnToggleSidebar.FlatStyle = FlatStyle.Flat;
            _btnToggleSidebar.FlatAppearance.BorderSize = 0;
            _btnToggleSidebar.Size = new Size(34, 34);
            _btnToggleSidebar.Location = new Point(176, 13);
            _btnToggleSidebar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnToggleSidebar.Cursor = Cursors.Hand;
            _btnToggleSidebar.Click += delegate { ToggleSidebar(); };

            brandHeader.Controls.Add(_picLogo);
            brandHeader.Controls.Add(_lblBrand);
            brandHeader.Controls.Add(_btnToggleSidebar);

            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = ThemePalette.Surface;

            Controls.Add(_contentHost);
            Controls.Add(_sidebar);

            // Build navigation items (added in reverse order because DockStyle.Top stacks bottom-up)
            Control settingsView = new SettingsControl(_logger, updateService);
            Control licenseView = new LicenseControl(licenseService, _logger);
            Control toolsView = new PlaceholderModuleControl("System Tools", "PHASE 4", "Installed applications, running processes, network adapters, and OS diagnostics will be implemented in Phase 4.");
            Control diskView = new PlaceholderModuleControl("Disk Analyzer", "PHASE 4", "Drive storage breakdown, folder size analysis, large file finder, and hash-based duplicate detection will be implemented in Phase 4.");
            Control startupView = new PlaceholderModuleControl("Startup Manager", "PHASE 4", "Reversible startup application and registry entry management will be implemented in Phase 4.");
            Control ramView = new PlaceholderModuleControl("RAM Optimizer", "PHASE 3", "Detailed process memory monitoring, memory history, and optional standby-list purge will be implemented in Phase 3.");
            Control cleanerView = new PlaceholderModuleControl("Junk Cleaner", "PHASE 2", "Safe scan-first, preview-before-delete cleanup for User Temp, Windows Temp, Recycle Bin, and caches will be implemented in Phase 2.");

            SidebarButton btnSettings = AddNavItem("ST", "Settings", settingsView);
            SidebarButton btnLicense = AddNavItem("LC", "Licence", licenseView);
            SidebarButton btnTools = AddNavItem("TL", "System Tools", toolsView);
            SidebarButton btnDisk = AddNavItem("DA", "Disk Analyzer", diskView);
            SidebarButton btnStartup = AddNavItem("SM", "Startup Manager", startupView);
            SidebarButton btnRam = AddNavItem("RM", "RAM Optimizer", ramView);
            SidebarButton btnCleaner = AddNavItem("JC", "Junk Cleaner", cleanerView);
            SidebarButton btnDashboard = AddNavItem("DB", "Dashboard", _dashboardView);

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

        private SidebarButton AddNavItem(string glyph, string label, Control view)
        {
            SidebarButton btn = new SidebarButton(glyph, label);
            btn.Click += delegate { ActivateNavItem(btn); };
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

            Control nextView = _views[selected];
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

            if (nextView == _dashboardView)
            {
                _dashboardView.StartMonitoring();
            }
            else
            {
                _dashboardView.StopMonitoring();
            }

            _logger.Info("Navigation", "Switched view to " + selected.Text.Trim());
        }

        private void ToggleSidebar()
        {
            _isSidebarCollapsed = !_isSidebarCollapsed;
            _sidebar.Width = _isSidebarCollapsed ? 64 : 224;
            _picLogo.Visible = !_isSidebarCollapsed;
            _lblBrand.Visible = !_isSidebarCollapsed;
            _btnToggleSidebar.Location = _isSidebarCollapsed ? new Point(15, 13) : new Point(176, 13);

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
