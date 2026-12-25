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
        private readonly IFeatureEntitlementService _entitlementService;
        private readonly DashboardForm _dashboardView;
        private readonly RamOptimizerForm _ramView;
        private readonly Panel _sidebar;
        private readonly Panel _contentHost;
        private readonly Button _btnToggleSidebar;
        private readonly PictureBox _picLogo;
        private readonly Label _lblBrand;
        private readonly Label _lblTagline;
        private readonly RoundedCardPanel _proPromoCard;
        private readonly Label _lblBottomStatus;
        private readonly Label _lblBottomVersion;
        private readonly ToolTip _sidebarToolTip;

        private readonly List<SidebarButton> _navButtons = new List<SidebarButton>();
        private readonly Dictionary<SidebarButton, Control> _views = new Dictionary<SidebarButton, Control>();
        private SidebarButton _btnLicense;
        private bool _isSidebarCollapsed;
        private int _targetSidebarWidth = 236;
        private readonly Timer _sidebarAnimTimer;

        public MainForm(
            IDashboardService dashboardService,
            IHealthCheckService healthCheckService,
            IJunkCleanerService junkCleanerService,
            IRamOptimizerService ramOptimizerService,
            IStartupManagerService startupManagerService,
            IDiskAnalyzerService diskAnalyzerService,
            IDiskMonitorService diskMonitorService,
            ISystemToolsService systemToolsService,
            IUpdateService updateService,
            ILicenseService licenseService,
            IAccountService accountService,
            IFeatureEntitlementService entitlementService,
            IAppLogger logger)
        {
            if (dashboardService == null) throw new ArgumentNullException("dashboardService");
            if (healthCheckService == null) throw new ArgumentNullException("healthCheckService");
            if (junkCleanerService == null) throw new ArgumentNullException("junkCleanerService");
            if (ramOptimizerService == null) throw new ArgumentNullException("ramOptimizerService");
            if (startupManagerService == null) throw new ArgumentNullException("startupManagerService");
            if (diskAnalyzerService == null) throw new ArgumentNullException("diskAnalyzerService");
            if (diskMonitorService == null) throw new ArgumentNullException("diskMonitorService");
            if (systemToolsService == null) throw new ArgumentNullException("systemToolsService");
            if (updateService == null) throw new ArgumentNullException("updateService");
            if (licenseService == null) throw new ArgumentNullException("licenseService");
            if (accountService == null) throw new ArgumentNullException("accountService");
            if (entitlementService == null) throw new ArgumentNullException("entitlementService");
            if (logger == null) throw new ArgumentNullException("logger");

            _logger = logger;
            _entitlementService = entitlementService;
            _dashboardView = new DashboardForm(dashboardService, logger, NavigateToModule);
            _ramView = new RamOptimizerForm(ramOptimizerService, logger);
            _sidebarToolTip = new ToolTip();
            _sidebarAnimTimer = new Timer();
            _sidebarAnimTimer.Interval = 15;
            _sidebarAnimTimer.Tick += OnSidebarAnimTick;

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
            MinimumSize = new Size(1080, 680);
            Size = new Size(1280, 800);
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
            brandHeader.Height = 72;

            _picLogo = new PictureBox();
            _picLogo.Size = new Size(34, 34);
            _picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            _picLogo.Location = new Point(16, 18);
            _picLogo.Image = LoadEmbeddedLogo();

            _lblBrand = new Label();
            _lblBrand.Text = "PC Optimizer";
            _lblBrand.UseMnemonic = false;
            _lblBrand.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _lblBrand.ForeColor = ThemePalette.TextPrimary;
            _lblBrand.AutoSize = true;
            _lblBrand.Location = new Point(56, 16);

            _lblTagline = new Label();
            _lblTagline.Text = "Clean • Monitor • Optimize";
            _lblTagline.UseMnemonic = false;
            _lblTagline.Font = new Font("Segoe UI", 7.8f, FontStyle.Regular);
            _lblTagline.ForeColor = ThemePalette.TextSecondary;
            _lblTagline.AutoSize = true;
            _lblTagline.Location = new Point(57, 38);

            _btnToggleSidebar = new Button();
            _btnToggleSidebar.Text = string.Empty;
            _btnToggleSidebar.ForeColor = ThemePalette.TextSecondary;
            _btnToggleSidebar.BackColor = ThemePalette.SubtleSurface;
            _btnToggleSidebar.FlatStyle = FlatStyle.Flat;
            _btnToggleSidebar.FlatAppearance.BorderSize = 0;
            _btnToggleSidebar.Size = new Size(30, 30);
            _btnToggleSidebar.Location = new Point(194, 21);
            _btnToggleSidebar.Cursor = Cursors.Hand;
            _sidebarToolTip.SetToolTip(_btnToggleSidebar, "Collapse / Expand Sidebar");
            _btnToggleSidebar.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = global::System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (Pen p = new Pen(ThemePalette.TextPrimary, 1.8f))
                {
                    p.StartCap = global::System.Drawing.Drawing2D.LineCap.Round;
                    p.EndCap = global::System.Drawing.Drawing2D.LineCap.Round;
                    e.Graphics.DrawLine(p, 7, 10, 22, 10);
                    e.Graphics.DrawLine(p, 7, 15, 22, 15);
                    e.Graphics.DrawLine(p, 7, 20, 22, 20);
                }
            };
            _btnToggleSidebar.Click += delegate { ToggleSidebar(); };

            brandHeader.Controls.Add(_picLogo);
            brandHeader.Controls.Add(_lblBrand);
            brandHeader.Controls.Add(_lblTagline);
            brandHeader.Controls.Add(_btnToggleSidebar);

            // Bottom Pro Upgrade Card inside Sidebar
            Panel promoWrapper = new Panel();
            promoWrapper.Dock = DockStyle.Bottom;
            promoWrapper.Height = 132;
            promoWrapper.Padding = new Padding(12, 8, 12, 12);

            _proPromoCard = new RoundedCardPanel();
            _proPromoCard.Dock = DockStyle.Fill;
            _proPromoCard.CardBackColor = ThemePalette.LightBlue;
            _proPromoCard.BorderColor = Color.FromArgb(0xD0, 0xE3, 0xFF);
            _proPromoCard.Padding = new Padding(12);

            Label lblProTitle = new Label();
            lblProTitle.Text = "PC Optimizer Pro";
            lblProTitle.UseMnemonic = false;
            lblProTitle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblProTitle.ForeColor = ThemePalette.TextPrimary;
            lblProTitle.AutoSize = true;
            lblProTitle.Location = new Point(12, 12);

            Label lblProDesc = new Label();
            lblProDesc.Text = "Unlock advanced tools, automation and detailed reports.";
            lblProDesc.UseMnemonic = false;
            lblProDesc.Font = new Font("Segoe UI", 7.8f, FontStyle.Regular);
            lblProDesc.ForeColor = ThemePalette.TextSecondary;
            lblProDesc.Location = new Point(12, 34);
            lblProDesc.Size = new Size(184, 30);

            ModernButton btnUpgrade = new ModernButton();
            btnUpgrade.Text = "Upgrade to Pro  ->";
            btnUpgrade.Variant = ModernButtonVariant.Primary;
            btnUpgrade.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnUpgrade.Location = new Point(12, 70);
            btnUpgrade.Size = new Size(186, 30);
            btnUpgrade.Click += delegate { if (_btnLicense != null) ActivateNavItem(_btnLicense); };

            _proPromoCard.Controls.Add(lblProTitle);
            _proPromoCard.Controls.Add(lblProDesc);
            _proPromoCard.Controls.Add(btnUpgrade);
            promoWrapper.Controls.Add(_proPromoCard);

            // Main area + Bottom Status Bar
            Panel mainContainer = new Panel();
            mainContainer.Dock = DockStyle.Fill;
            mainContainer.BackColor = ThemePalette.MainBackground;

            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = ThemePalette.MainBackground;

            Panel bottomStatusBar = new Panel();
            bottomStatusBar.Dock = DockStyle.Bottom;
            bottomStatusBar.Height = 32;
            bottomStatusBar.BackColor = ThemePalette.Surface;

            Panel bottomBorder = new Panel();
            bottomBorder.Dock = DockStyle.Top;
            bottomBorder.Height = 1;
            bottomBorder.BackColor = ThemePalette.Border;

            _lblBottomStatus = new Label();
            _lblBottomStatus.Text = "  ●  All Systems Normal";
            _lblBottomStatus.UseMnemonic = false;
            _lblBottomStatus.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _lblBottomStatus.ForeColor = ThemePalette.SuccessGreen;
            _lblBottomStatus.AutoSize = true;
            _lblBottomStatus.Location = new Point(18, 8);

            _lblBottomVersion = new Label();
            _lblBottomVersion.Text = string.Format("PC Optimizer v0.1.0 ({0}) • {1}", Environment.Is64BitProcess ? "x64" : "x86", _entitlementService.GetEffectiveEditionLabel());
            _lblBottomVersion.UseMnemonic = false;
            _lblBottomVersion.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
            _lblBottomVersion.ForeColor = ThemePalette.TextSecondary;
            _lblBottomVersion.Dock = DockStyle.Right;
            _lblBottomVersion.AutoSize = true;
            _lblBottomVersion.Padding = new Padding(0, 8, 18, 0);

            bottomStatusBar.Controls.Add(bottomBorder);
            bottomStatusBar.Controls.Add(_lblBottomStatus);
            bottomStatusBar.Controls.Add(_lblBottomVersion);

            mainContainer.Controls.Add(_contentHost);
            mainContainer.Controls.Add(bottomStatusBar);

            Controls.Add(mainContainer);
            Controls.Add(_sidebar);

            // Views
            Control settingsView = new SettingsControl(_logger, updateService);
            Control licenseView = new LicenseControl(licenseService, _logger);
            Control accountView = new AccountControl(accountService, entitlementService, _logger, RefreshEditionStatus);
            Control toolsView = new SystemToolsForm(systemToolsService, _logger);
            Control diskView = new DiskAnalyzerForm(diskAnalyzerService, diskMonitorService, _logger);
            Control startupView = new StartupManagerForm(startupManagerService, _logger);
            Control cleanerView = new CleanerForm(junkCleanerService, _logger);
            Control healthCheckView = new HealthCheckForm(healthCheckService, _logger);

            SidebarButton btnSettings = AddNavItem(AppIconKind.Settings, "Settings", settingsView);
            _btnLicense = AddNavItem(AppIconKind.License, "License", licenseView);
            SidebarButton btnAccount = AddNavItem(AppIconKind.ShieldCheck, "Account", accountView);
            SidebarButton btnTools = AddNavItem(AppIconKind.Tools, "System Tools", toolsView);
            SidebarButton btnDisk = AddNavItem(AppIconKind.Disk, "Disk Analyzer", diskView);
            SidebarButton btnStartup = AddNavItem(AppIconKind.Startup, "Startup Manager", startupView);
            SidebarButton btnRam = AddNavItem(AppIconKind.Ram, "RAM Optimizer", _ramView);
            SidebarButton btnCleaner = AddNavItem(AppIconKind.Cleaner, "Junk Cleaner", cleanerView);
            SidebarButton btnHealthCheck = AddNavItem(AppIconKind.ShieldCheck, "PC Health Check", healthCheckView);
            SidebarButton btnDashboard = AddNavItem(AppIconKind.Dashboard, "Dashboard", _dashboardView);

            _sidebar.Controls.Add(promoWrapper);
            _sidebar.Controls.Add(btnSettings);
            _sidebar.Controls.Add(_btnLicense);
            _sidebar.Controls.Add(btnAccount);
            _sidebar.Controls.Add(btnTools);
            _sidebar.Controls.Add(btnDisk);
            _sidebar.Controls.Add(btnStartup);
            _sidebar.Controls.Add(btnRam);
            _sidebar.Controls.Add(btnCleaner);
            _sidebar.Controls.Add(btnHealthCheck);
            _sidebar.Controls.Add(btnDashboard);
            _sidebar.Controls.Add(brandHeader);

            ActivateNavItem(btnDashboard);
        }

        public void RefreshEditionStatus()
        {
            _lblBottomVersion.Text = string.Format("PC Optimizer v0.1.0 ({0}) • {1}", Environment.Is64BitProcess ? "x64" : "x86", _entitlementService.GetEffectiveEditionLabel());
        }

        public void NavigateToModule(string moduleName)
        {
            for (int i = 0; i < _navButtons.Count; i++)
            {
                if (string.Equals(_navButtons[i].LabelText, moduleName, StringComparison.OrdinalIgnoreCase))
                {
                    ActivateNavItem(_navButtons[i]);
                    return;
                }
            }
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

            Control nextView = _views[selected];
            bool isDashboard = (nextView == _dashboardView);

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

            if (nextView == _ramView)
            {
                _ramView.StartMonitoring();
            }
            else
            {
                _ramView.StopMonitoring();
            }

            _logger.Info("Navigation", "Switched view to " + selected.LabelText);
        }

        private void ToggleSidebar()
        {
            _isSidebarCollapsed = !_isSidebarCollapsed;
            _targetSidebarWidth = _isSidebarCollapsed ? 68 : 236;
            _picLogo.Visible = !_isSidebarCollapsed;
            _lblBrand.Visible = !_isSidebarCollapsed;
            _lblTagline.Visible = !_isSidebarCollapsed;
            _proPromoCard.Visible = !_isSidebarCollapsed;

            for (int i = 0; i < _navButtons.Count; i++)
            {
                _navButtons[i].IsCollapsed = _isSidebarCollapsed;
            }

            if (!_sidebarAnimTimer.Enabled)
            {
                _sidebarAnimTimer.Start();
            }
        }

        private void OnSidebarAnimTick(object sender, EventArgs e)
        {
            int diff = _targetSidebarWidth - _sidebar.Width;
            if (Math.Abs(diff) <= 18)
            {
                _sidebar.Width = _targetSidebarWidth;
                _btnToggleSidebar.Location = _isSidebarCollapsed ? new Point(19, 20) : new Point(196, 20);
                _sidebarAnimTimer.Stop();
            }
            else
            {
                _sidebar.Width += diff > 0 ? 18 : -18;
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
