using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class AccountControl : UserControl
    {
        private readonly IAccountService _accountService;
        private readonly IFeatureEntitlementService _entitlementService;
        private readonly IAppLogger _logger;
        private readonly Action _onAccountChanged;

        private Panel _authPanel;
        private Panel _profilePanel;
        private Panel _loginTab;
        private Panel _registerTab;
        private Panel _forgotTab;

        // Login
        private TextBox _txtLoginEmail;
        private TextBox _txtLoginPassword;
        private CheckBox _chkRememberMe;
        private Label _lblAuthFeedback;

        // Register
        private TextBox _txtRegName;
        private TextBox _txtRegEmail;
        private TextBox _txtRegPassword;
        private TextBox _txtRegConfirm;
        private CheckBox _chkRegTerms;

        // Forgot
        private TextBox _txtForgotEmail;

        // Profile
        private Label _lblProfName;
        private Label _lblProfEmail;
        private Label _lblProfRole;
        private Label _lblProfEdition;
        private Label _lblProfStatus;
        private ListView _lvDevices;

        public AccountControl(
            IAccountService accountService,
            IFeatureEntitlementService entitlementService,
            IAppLogger logger,
            Action onAccountChanged)
        {
            if (accountService == null) throw new ArgumentNullException("accountService");
            if (entitlementService == null) throw new ArgumentNullException("entitlementService");
            if (logger == null) throw new ArgumentNullException("logger");

            _accountService = accountService;
            _entitlementService = entitlementService;
            _logger = logger;
            _onAccountChanged = onAccountChanged;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

            BuildLayout();
            RefreshView();
        }

        private void BuildLayout()
        {
            _authPanel = BuildAuthCard();
            _profilePanel = BuildProfilePanel();

            Controls.Add(_authPanel);
            Controls.Add(_profilePanel);
        }

        private RoundedCardPanel BuildAuthCard()
        {
            RoundedCardPanel card = new RoundedCardPanel { Dock = DockStyle.Top, Height = 450 };

            Label lblTitle = new Label { Text = "PC Optimizer Account (Optional for Free Edition)", UseMnemonic = false, Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(22, 18) };
            Label lblSub = new Label { Text = "Sign in to manage Pro subscriptions, device activations, or Developer entitlements.", UseMnemonic = false, Font = new Font("Segoe UI", 9f), ForeColor = ThemePalette.TextSecondary, AutoSize = true, Location = new Point(22, 46) };

            ModernButton btnTabLogin = new ModernButton { Text = "Sign In", Variant = ModernButtonVariant.Primary, Location = new Point(22, 80), Size = new Size(110, 34) };
            ModernButton btnTabRegister = new ModernButton { Text = "Create Account", Variant = ModernButtonVariant.Secondary, Location = new Point(140, 80), Size = new Size(132, 34) };
            ModernButton btnTabForgot = new ModernButton { Text = "Forgot Password", Variant = ModernButtonVariant.Subtle, Location = new Point(280, 80), Size = new Size(138, 34) };

            _loginTab = BuildLoginTab();
            _registerTab = BuildRegisterTab();
            _forgotTab = BuildForgotTab();

            btnTabLogin.Click += delegate
            {
                btnTabLogin.Variant = ModernButtonVariant.Primary;
                btnTabRegister.Variant = ModernButtonVariant.Secondary;
                btnTabForgot.Variant = ModernButtonVariant.Subtle;
                ShowAuthTab(_loginTab);
            };
            btnTabRegister.Click += delegate
            {
                btnTabLogin.Variant = ModernButtonVariant.Secondary;
                btnTabRegister.Variant = ModernButtonVariant.Primary;
                btnTabForgot.Variant = ModernButtonVariant.Subtle;
                ShowAuthTab(_registerTab);
            };
            btnTabForgot.Click += delegate
            {
                btnTabLogin.Variant = ModernButtonVariant.Secondary;
                btnTabRegister.Variant = ModernButtonVariant.Secondary;
                btnTabForgot.Variant = ModernButtonVariant.Primary;
                ShowAuthTab(_forgotTab);
            };

            _lblAuthFeedback = new Label { Text = "Free Edition works offline without an account.", UseMnemonic = false, Font = new Font("Segoe UI", 9f), ForeColor = ThemePalette.TextSecondary, Location = new Point(22, 404), Size = new Size(640, 26) };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblSub);
            card.Controls.Add(btnTabLogin);
            card.Controls.Add(btnTabRegister);
            card.Controls.Add(btnTabForgot);
            card.Controls.Add(_loginTab);
            card.Controls.Add(_registerTab);
            card.Controls.Add(_forgotTab);
            card.Controls.Add(_lblAuthFeedback);

            ShowAuthTab(_loginTab);
            return card;
        }

        private Panel BuildLoginTab()
        {
            Panel p = new Panel { Location = new Point(22, 128), Size = new Size(520, 266) };
            p.Controls.Add(new Label { Text = "Email Address", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(0, 4) });
            _txtLoginEmail = new TextBox { Location = new Point(0, 28), Size = new Size(340, 28), BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10f) };

            p.Controls.Add(new Label { Text = "Password", Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(0, 68) });
            _txtLoginPassword = new TextBox { Location = new Point(0, 92), Size = new Size(340, 28), BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, Font = new Font("Segoe UI", 10f) };

            _chkRememberMe = new CheckBox { Text = "Keep me signed in on this PC (DPAPI protected)", Checked = true, AutoSize = true, Location = new Point(0, 132) };

            ModernButton btnLogin = new ModernButton { Text = "Sign In", Variant = ModernButtonVariant.Primary, Location = new Point(0, 170), Size = new Size(136, 36) };
            btnLogin.Click += delegate { DoLogin(); };

            p.Controls.Add(_txtLoginEmail);
            p.Controls.Add(_txtLoginPassword);
            p.Controls.Add(_chkRememberMe);
            p.Controls.Add(btnLogin);
            return p;
        }

        private Panel BuildRegisterTab()
        {
            Panel p = new Panel { Location = new Point(22, 128), Size = new Size(560, 266) };
            p.Controls.Add(new Label { Text = "Full Name", AutoSize = true, Location = new Point(0, 0), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold) });
            _txtRegName = new TextBox { Location = new Point(0, 20), Size = new Size(250, 26), BorderStyle = BorderStyle.FixedSingle };

            p.Controls.Add(new Label { Text = "Email Address", AutoSize = true, Location = new Point(270, 0), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold) });
            _txtRegEmail = new TextBox { Location = new Point(270, 20), Size = new Size(250, 26), BorderStyle = BorderStyle.FixedSingle };

            p.Controls.Add(new Label { Text = "Password (8+ chars)", AutoSize = true, Location = new Point(0, 58), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold) });
            _txtRegPassword = new TextBox { Location = new Point(0, 78), Size = new Size(250, 26), BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };

            p.Controls.Add(new Label { Text = "Confirm Password", AutoSize = true, Location = new Point(270, 58), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold) });
            _txtRegConfirm = new TextBox { Location = new Point(270, 78), Size = new Size(250, 26), BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };

            _chkRegTerms = new CheckBox { Text = "I accept the Terms of Service and Privacy Policy", AutoSize = true, Location = new Point(0, 120) };

            ModernButton btnRegister = new ModernButton { Text = "Create Account", Variant = ModernButtonVariant.Primary, Location = new Point(0, 156), Size = new Size(154, 36) };
            btnRegister.Click += delegate { DoRegister(); };

            p.Controls.Add(_txtRegName);
            p.Controls.Add(_txtRegEmail);
            p.Controls.Add(_txtRegPassword);
            p.Controls.Add(_txtRegConfirm);
            p.Controls.Add(_chkRegTerms);
            p.Controls.Add(btnRegister);
            return p;
        }

        private Panel BuildForgotTab()
        {
            Panel p = new Panel { Location = new Point(22, 128), Size = new Size(520, 266) };
            p.Controls.Add(new Label { Text = "Account Email Address", Font = new Font("Segoe UI", 9f, FontStyle.Bold), AutoSize = true, Location = new Point(0, 8) });
            _txtForgotEmail = new TextBox { Location = new Point(0, 32), Size = new Size(340, 28), BorderStyle = BorderStyle.FixedSingle };

            ModernButton btnSend = new ModernButton { Text = "Send Reset Link", Variant = ModernButtonVariant.Primary, Location = new Point(0, 76), Size = new Size(150, 36) };
            btnSend.Click += delegate { DoForgotPassword(); };

            p.Controls.Add(_txtForgotEmail);
            p.Controls.Add(btnSend);
            return p;
        }

        private Panel BuildProfilePanel()
        {
            TableLayoutPanel stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent };

            RoundedCardPanel profCard = new RoundedCardPanel { Dock = DockStyle.Top, Height = 224, Margin = new Padding(0, 0, 0, 16) };
            Label title = new Label { Text = "Account Profile", UseMnemonic = false, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(20, 16) };

            ModernButton btnLogout = new ModernButton { Text = "Sign Out", Variant = ModernButtonVariant.Subtle, Size = new Size(100, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(profCard.Width - 124, 16) };
            btnLogout.Click += delegate { DoLogout(); };

            TableLayoutPanel grid = new TableLayoutPanel { Location = new Point(20, 56), Size = new Size(640, 140), ColumnCount = 2, RowCount = 5 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblProfName = AddRow(grid, 0, "Full Name");
            _lblProfEmail = AddRow(grid, 1, "Email");
            _lblProfRole = AddRow(grid, 2, "Account Role");
            _lblProfEdition = AddRow(grid, 3, "Effective Edition");
            _lblProfStatus = AddRow(grid, 4, "Account Status");

            profCard.Controls.Add(title);
            profCard.Controls.Add(btnLogout);
            profCard.Controls.Add(grid);

            RoundedCardPanel devicesCard = new RoundedCardPanel { Dock = DockStyle.Top, Height = 240 };
            Label devTitle = new Label { Text = "Active Devices", UseMnemonic = false, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, Dock = DockStyle.Top, Height = 30 };

            _lvDevices = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, BackColor = ThemePalette.Surface, Font = new Font("Segoe UI", 9f) };
            _lvDevices.Columns.Add("Device Name", 200);
            _lvDevices.Columns.Add("Device ID", 240);
            _lvDevices.Columns.Add("Licence Type", 140);

            devicesCard.Controls.Add(_lvDevices);
            devicesCard.Controls.Add(devTitle);

            stack.Controls.Add(profCard);
            stack.Controls.Add(devicesCard);
            return stack;
        }

        private static Label AddRow(TableLayoutPanel grid, int row, string label)
        {
            Label k = new Label { Text = label, UseMnemonic = false, Font = new Font("Segoe UI", 9f), ForeColor = ThemePalette.TextSecondary, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            Label v = new Label { Text = "--", UseMnemonic = false, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            grid.Controls.Add(k, 0, row);
            grid.Controls.Add(v, 1, row);
            return v;
        }

        private void ShowAuthTab(Panel active)
        {
            _loginTab.Visible = (active == _loginTab);
            _registerTab.Visible = (active == _registerTab);
            _forgotTab.Visible = (active == _forgotTab);
        }

        private void DoLogin()
        {
            _lblAuthFeedback.Text = "Signing in...";
            _accountService.LoginAsync(_txtLoginEmail.Text, _txtLoginPassword.Text, _chkRememberMe.Checked, CancellationToken.None)
                .ContinueWith(delegate(Task<AccountOperationResult> t)
                {
                    if (IsDisposed) return;
                    if (t.IsFaulted || !t.Result.Success)
                    {
                        _lblAuthFeedback.Text = t.IsFaulted ? "Sign in failed." : t.Result.Message;
                        return;
                    }
                    _txtLoginPassword.Text = string.Empty;
                    RefreshView();
                    if (_onAccountChanged != null) _onAccountChanged();
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void DoRegister()
        {
            _lblAuthFeedback.Text = "Creating account...";
            _accountService.RegisterAsync(_txtRegName.Text, _txtRegEmail.Text, _txtRegPassword.Text, _txtRegConfirm.Text, _chkRegTerms.Checked, CancellationToken.None)
                .ContinueWith(delegate(Task<AccountOperationResult> t)
                {
                    if (IsDisposed) return;
                    _lblAuthFeedback.Text = t.IsFaulted ? "Registration failed." : t.Result.Message;
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void DoForgotPassword()
        {
            _lblAuthFeedback.Text = "Requesting password reset...";
            _accountService.ForgotPasswordAsync(_txtForgotEmail.Text, CancellationToken.None)
                .ContinueWith(delegate(Task<string> t)
                {
                    if (IsDisposed) return;
                    _lblAuthFeedback.Text = t.IsFaulted ? "Request failed." : t.Result;
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void DoLogout()
        {
            _accountService.LogoutAsync(CancellationToken.None).ContinueWith(delegate(Task t)
            {
                if (IsDisposed) return;
                RefreshView();
                if (_onAccountChanged != null) _onAccountChanged();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void RefreshView()
        {
            AccountSessionState sess = _accountService.GetCurrentSession();
            bool signedIn = sess != null && sess.IsSignedIn && sess.User != null;

            _authPanel.Visible = !signedIn;
            _profilePanel.Visible = signedIn;

            if (signedIn)
            {
                _lblProfName.Text = sess.User.FullName ?? "--";
                _lblProfEmail.Text = sess.User.Email ?? "--";
                _lblProfRole.Text = _entitlementService.IsDeveloperEntitlementActive() ? "Developer (Authorized)" : (sess.User.Role ?? "user");
                _lblProfEdition.Text = _entitlementService.GetEffectiveEditionLabel();
                _lblProfStatus.Text = sess.User.Status ?? "active";

                _accountService.GetDevicesAsync(CancellationToken.None).ContinueWith(delegate(Task<IList<RegisteredDeviceInfo>> t)
                {
                    if (IsDisposed || t.IsFaulted || t.Result == null) return;
                    _lvDevices.BeginUpdate();
                    try
                    {
                        _lvDevices.Items.Clear();
                        for (int i = 0; i < t.Result.Count; i++)
                        {
                            RegisteredDeviceInfo d = t.Result[i];
                            ListViewItem row = new ListViewItem(d.DeviceName ?? "Windows PC");
                            row.SubItems.Add(d.DeviceId ?? "--");
                            row.SubItems.Add(d.LicenseType ?? "Pro");
                            _lvDevices.Items.Add(row);
                        }
                    }
                    finally
                    {
                        _lvDevices.EndUpdate();
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
            }
        }
    }
}
