using System;
using System.Diagnostics;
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
    public sealed class LicenseControl : UserControl
    {
        private const string UpgradeUrl = "https://github.com/nkdhawan76/pc-optimizer#readme";

        private readonly ILicenseService _licenseService;
        private readonly IAppLogger _logger;

        private Label _lblEditionPill;
        private Label _lblEditionValue;
        private Label _lblStatusValue;
        private Label _lblTypeValue;
        private Label _lblActivatedAtValue;
        private Label _lblExpiresAtValue;
        private Label _lblDeviceStatusValue;
        private Label _lblFeedback;

        private TextBox _txtLicenseKey;
        private ModernButton _btnActivate;
        private ModernButton _btnRestore;
        private ModernButton _btnDeactivate;
        private ModernButton _btnUpgrade;

        public LicenseControl(ILicenseService licenseService, IAppLogger logger)
        {
            if (licenseService == null) throw new ArgumentNullException("licenseService");
            if (logger == null) throw new ArgumentNullException("logger");

            _licenseService = licenseService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

            BuildLayout();
            RefreshDisplay(_licenseService.GetCurrentEntitlement());
        }

        private void BuildLayout()
        {
            TableLayoutPanel stack = new TableLayoutPanel();
            stack.Dock = DockStyle.Top;
            stack.AutoSize = true;
            stack.ColumnCount = 1;
            stack.RowCount = 2;
            stack.BackColor = Color.Transparent;

            stack.Controls.Add(BuildStatusCard());
            stack.Controls.Add(BuildActionsCard());
            Controls.Add(stack);
        }

        private RoundedCardPanel BuildStatusCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 250;
            card.Margin = new Padding(0, 0, 0, 16);

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 40;

            Label lblTitle = new Label();
            lblTitle.Text = "Licence & Device Status";
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(0, 4);

            _lblEditionPill = new Label();
            _lblEditionPill.Text = "Free Edition";
            _lblEditionPill.UseMnemonic = false;
            _lblEditionPill.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblEditionPill.ForeColor = ThemePalette.PrimaryBlue;
            _lblEditionPill.BackColor = ThemePalette.LightBlue;
            _lblEditionPill.AutoSize = true;
            _lblEditionPill.Padding = new Padding(10, 4, 10, 4);
            _lblEditionPill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblEditionPill.Location = new Point(header.Width - 130, 4);

            header.Controls.Add(lblTitle);
            header.Controls.Add(_lblEditionPill);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 6;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            _lblEditionValue = AddRow(grid, 0, "Current Edition");
            _lblStatusValue = AddRow(grid, 1, "Licence Status");
            _lblTypeValue = AddRow(grid, 2, "Licence Type");
            _lblActivatedAtValue = AddRow(grid, 3, "Activation Date");
            _lblExpiresAtValue = AddRow(grid, 4, "Expiration Date");
            _lblDeviceStatusValue = AddRow(grid, 5, "Device Status");

            card.Controls.Add(grid);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildActionsCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Top;
            card.Height = 236;

            Label lblHeader = new Label();
            lblHeader.Text = "Device Activation & Recovery";
            lblHeader.UseMnemonic = false;
            lblHeader.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            lblHeader.ForeColor = ThemePalette.TextPrimary;
            lblHeader.AutoSize = true;
            lblHeader.Location = new Point(20, 18);

            Label lblKeyPrompt = new Label();
            lblKeyPrompt.Text = "Enter Pro Licence Key (protected via Windows DPAPI; never stored in plaintext):";
            lblKeyPrompt.UseMnemonic = false;
            lblKeyPrompt.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            lblKeyPrompt.ForeColor = ThemePalette.TextSecondary;
            lblKeyPrompt.AutoSize = true;
            lblKeyPrompt.Location = new Point(20, 50);

            _txtLicenseKey = new TextBox();
            _txtLicenseKey.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            _txtLicenseKey.BorderStyle = BorderStyle.FixedSingle;
            _txtLicenseKey.Location = new Point(20, 76);
            _txtLicenseKey.Size = new Size(380, 28);

            _btnActivate = CreateActionButton("Activate Licence", ModernButtonVariant.Primary, new Point(20, 118), 142);
            _btnActivate.Click += delegate { RunLicenseOperation("activate"); };

            _btnRestore = CreateActionButton("Restore Licence", ModernButtonVariant.Secondary, new Point(172, 118), 136);
            _btnRestore.Click += delegate { RunLicenseOperation("restore"); };

            _btnDeactivate = CreateActionButton("Deactivate Device", ModernButtonVariant.Subtle, new Point(318, 118), 146);
            _btnDeactivate.Click += delegate { ConfirmAndDeactivate(); };

            _btnUpgrade = CreateActionButton("Upgrade to Pro", ModernButtonVariant.Secondary, new Point(474, 118), 136);
            _btnUpgrade.Click += delegate
            {
                try
                {
                    Process.Start(UpgradeUrl);
                }
                catch (Exception ex)
                {
                    _logger.Warning("LicenseControl", "Failed to open upgrade URL: " + ex.Message);
                }
            };

            _lblFeedback = new Label();
            _lblFeedback.Text = "Free edition works offline with no account required.";
            _lblFeedback.UseMnemonic = false;
            _lblFeedback.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _lblFeedback.ForeColor = ThemePalette.TextSecondary;
            _lblFeedback.Location = new Point(20, 170);
            _lblFeedback.Size = new Size(640, 42);

            card.Controls.Add(lblHeader);
            card.Controls.Add(lblKeyPrompt);
            card.Controls.Add(_txtLicenseKey);
            card.Controls.Add(_btnActivate);
            card.Controls.Add(_btnRestore);
            card.Controls.Add(_btnDeactivate);
            card.Controls.Add(_btnUpgrade);
            card.Controls.Add(_lblFeedback);
            return card;
        }

        private static Label AddRow(TableLayoutPanel grid, int row, string label)
        {
            Label key = new Label();
            key.Text = label;
            key.UseMnemonic = false;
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

            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
            grid.Controls.Add(key, 0, row);
            grid.Controls.Add(val, 1, row);
            return val;
        }

        private static ModernButton CreateActionButton(string text, ModernButtonVariant variant, Point location, int width)
        {
            ModernButton btn = new ModernButton();
            btn.Text = text;
            btn.Variant = variant;
            btn.Location = location;
            btn.Size = new Size(width, 36);
            return btn;
        }

        private void RunLicenseOperation(string operation)
        {
            string key = _txtLicenseKey.Text;
            SetBusy(true, operation == "activate" ? "Activating device..." : "Restoring licence...");

            Task<LicenseOperationResult> task = operation == "activate"
                ? _licenseService.ActivateAsync(key, CancellationToken.None)
                : _licenseService.RestoreAsync(key, CancellationToken.None);

            task.ContinueWith(delegate(Task<LicenseOperationResult> t)
            {
                if (IsDisposed) return;
                SetBusy(false, null);

                if (t.IsFaulted)
                {
                    _lblFeedback.Text = "Operation failed. Free edition remains active.";
                    return;
                }

                LicenseOperationResult res = t.Result;
                if (res.Entitlement != null)
                {
                    RefreshDisplay(res.Entitlement);
                }
                _lblFeedback.Text = res.Message;
                if (res.Success)
                {
                    _txtLicenseKey.Text = string.Empty;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ConfirmAndDeactivate()
        {
            DialogResult confirm = MessageBox.Show(
                "Deactivate Pro licence on this device? You can still use all Free edition features.",
                "Deactivate Device",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            SetBusy(true, "Deactivating device...");
            _licenseService.DeactivateAsync(CancellationToken.None).ContinueWith(delegate(Task<LicenseOperationResult> t)
            {
                if (IsDisposed) return;
                SetBusy(false, null);
                if (!t.IsFaulted && t.Result != null)
                {
                    if (t.Result.Entitlement != null) RefreshDisplay(t.Result.Entitlement);
                    _lblFeedback.Text = t.Result.Message;
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SetBusy(bool busy, string statusMessage)
        {
            _btnActivate.Enabled = !busy;
            _btnRestore.Enabled = !busy;
            _btnDeactivate.Enabled = !busy;
            if (!string.IsNullOrEmpty(statusMessage))
            {
                _lblFeedback.Text = statusMessage;
            }
        }

        private void RefreshDisplay(LicenseEntitlement ent)
        {
            if (ent == null) return;

            _lblEditionValue.Text = ent.Edition ?? "Free";
            _lblStatusValue.Text = ent.Status.ToString();
            _lblTypeValue.Text = FormatLicenseType(ent.LicenseType);
            _lblEditionPill.Text = ent.IsProActive ? "Pro Active" : "Free Edition";
            _lblEditionPill.ForeColor = ent.IsProActive ? ThemePalette.SuccessGreen : ThemePalette.PrimaryBlue;
            _lblEditionPill.BackColor = ent.IsProActive ? ThemePalette.SuccessLight : ThemePalette.LightBlue;

            _lblActivatedAtValue.Text = ent.ActivatedAtUtc.HasValue
                ? ent.ActivatedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : "Not activated";
            _lblExpiresAtValue.Text = ent.LicenseType == LicenseType.ProLifetime
                ? "Never (Lifetime)"
                : (ent.ExpiresAtUtc.HasValue
                    ? ent.ExpiresAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : "N/A");
            _lblDeviceStatusValue.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0}  (ID: {1})",
                ent.DeviceName ?? Environment.MachineName,
                ent.DeviceId ?? "Pending");
            _btnDeactivate.Enabled = ent.IsProActive;
        }

        private static string FormatLicenseType(LicenseType type)
        {
            switch (type)
            {
                case LicenseType.ProMonthly: return "Pro Monthly";
                case LicenseType.ProYearly: return "Pro Yearly";
                case LicenseType.ProLifetime: return "Pro Lifetime";
                default: return "Free";
            }
        }
    }
}
