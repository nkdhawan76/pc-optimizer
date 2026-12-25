using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class SystemToolsForm : UserControl
    {
        private readonly ISystemToolsService _toolsService;
        private readonly IAppLogger _logger;
        private IList<InstalledAppItem> _apps = new List<InstalledAppItem>();
        private IList<NetworkAdapterItem> _adapters = new List<NetworkAdapterItem>();
        private bool _showingApps = true;

        private TextBox _txtSearch;
        private Label _lblStatus;
        private ModernButton _btnAppsTab;
        private ModernButton _btnNetworkTab;
        private ModernButton _btnFlushDns;
        private ModernButton _btnUninstall;
        private ListView _lvData;

        public SystemToolsForm(ISystemToolsService toolsService, IAppLogger logger)
        {
            if (toolsService == null) throw new ArgumentNullException("toolsService");
            if (logger == null) throw new ArgumentNullException("logger");

            _toolsService = toolsService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            Padding = new Padding(22, 18, 22, 18);

            BuildLayout();
            LoadDataAsync();
        }

        private void BuildLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.BackColor = Color.Transparent;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            RoundedCardPanel topCard = new RoundedCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12) };
            Label lblTitle = new Label { Text = "System Tools & Inventory", UseMnemonic = false, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(20, 14) };
            _lblStatus = new Label { Text = "Installed applications, network adapters, and Windows diagnostic shortcuts.", UseMnemonic = false, Font = new Font("Segoe UI", 8.8f), ForeColor = ThemePalette.TextSecondary, AutoSize = true, Location = new Point(20, 40) };

            _btnAppsTab = new ModernButton { Text = "Installed Apps", Variant = ModernButtonVariant.Primary, Location = new Point(20, 72), Size = new Size(124, 34) };
            _btnAppsTab.Click += delegate { SwitchMode(true); };

            _btnNetworkTab = new ModernButton { Text = "Network Adapters", Variant = ModernButtonVariant.Secondary, Location = new Point(152, 72), Size = new Size(138, 34) };
            _btnNetworkTab.Click += delegate { SwitchMode(false); };

            _txtSearch = new TextBox { Font = new Font("Segoe UI", 9.5f), BorderStyle = BorderStyle.FixedSingle, Location = new Point(302, 76), Size = new Size(200, 28) };
            _txtSearch.TextChanged += delegate { RenderList(); };

            _btnUninstall = new ModernButton { Text = "Uninstall Selected", Variant = ModernButtonVariant.Subtle, Location = new Point(512, 72), Size = new Size(136, 34), Enabled = false };
            _btnUninstall.Click += delegate { UninstallSelected(); };

            _btnFlushDns = new ModernButton { Text = "Flush DNS Cache", Variant = ModernButtonVariant.Secondary, Location = new Point(658, 72), Size = new Size(134, 34) };
            _btnFlushDns.Click += delegate { FlushDns(); };

            topCard.Controls.Add(lblTitle);
            topCard.Controls.Add(_lblStatus);
            topCard.Controls.Add(_btnAppsTab);
            topCard.Controls.Add(_btnNetworkTab);
            topCard.Controls.Add(_txtSearch);
            topCard.Controls.Add(_btnUninstall);
            topCard.Controls.Add(_btnFlushDns);

            RoundedCardPanel listCard = new RoundedCardPanel { Dock = DockStyle.Fill };
            _lvData = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.None,
                BackColor = ThemePalette.Surface,
                Font = new Font("Segoe UI", 9f)
            };
            _lvData.SelectedIndexChanged += delegate
            {
                InstalledAppItem app = _showingApps && _lvData.SelectedItems.Count > 0 ? _lvData.SelectedItems[0].Tag as InstalledAppItem : null;
                _btnUninstall.Enabled = app != null && !string.IsNullOrEmpty(app.UninstallString);
            };
            listCard.Controls.Add(_lvData);

            root.Controls.Add(topCard, 0, 0);
            root.Controls.Add(listCard, 0, 1);
            Controls.Add(root);
        }

        private void LoadDataAsync()
        {
            _lblStatus.Text = "Loading installed applications and network adapters...";
            Task.Factory.StartNew(delegate
            {
                IList<InstalledAppItem> apps = _toolsService.GetInstalledApplications();
                IList<NetworkAdapterItem> nics = _toolsService.GetNetworkAdapters();
                return new Tuple<IList<InstalledAppItem>, IList<NetworkAdapterItem>>(apps, nics);
            }).ContinueWith(delegate(Task<Tuple<IList<InstalledAppItem>, IList<NetworkAdapterItem>>> t)
            {
                if (IsDisposed || t.IsFaulted || t.Result == null) return;
                _apps = t.Result.Item1;
                _adapters = t.Result.Item2;
                RenderList();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SwitchMode(bool showApps)
        {
            _showingApps = showApps;
            _btnAppsTab.Variant = showApps ? ModernButtonVariant.Primary : ModernButtonVariant.Secondary;
            _btnNetworkTab.Variant = showApps ? ModernButtonVariant.Secondary : ModernButtonVariant.Primary;
            _btnUninstall.Visible = showApps;
            _txtSearch.Visible = showApps;
            RenderList();
        }

        private void RenderList()
        {
            _lvData.BeginUpdate();
            try
            {
                _lvData.Items.Clear();
                _lvData.Columns.Clear();

                if (_showingApps)
                {
                    _lvData.Columns.Add("Application", 290);
                    _lvData.Columns.Add("Publisher", 210);
                    _lvData.Columns.Add("Version", 120);
                    _lvData.Columns.Add("Install Date", 110);

                    string q = (_txtSearch.Text ?? string.Empty).Trim();
                    int shown = 0;
                    for (int i = 0; i < _apps.Count; i++)
                    {
                        InstalledAppItem a = _apps[i];
                        if (!string.IsNullOrEmpty(q) &&
                            a.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                            a.Publisher.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        ListViewItem row = new ListViewItem(a.DisplayName);
                        row.Tag = a;
                        row.SubItems.Add(a.Publisher);
                        row.SubItems.Add(a.Version);
                        row.SubItems.Add(a.InstallDate);
                        _lvData.Items.Add(row);
                        shown++;
                    }
                    _lblStatus.Text = "Showing " + shown + " installed applications.";
                }
                else
                {
                    _lvData.Columns.Add("Adapter Name", 210);
                    _lvData.Columns.Add("Type", 120);
                    _lvData.Columns.Add("Status", 90);
                    _lvData.Columns.Add("Link Speed", 100);
                    _lvData.Columns.Add("IPv4 Address", 160);
                    _lvData.Columns.Add("DNS Servers", 180);

                    for (int i = 0; i < _adapters.Count; i++)
                    {
                        NetworkAdapterItem n = _adapters[i];
                        ListViewItem row = new ListViewItem(n.Name);
                        row.SubItems.Add(n.AdapterType);
                        row.SubItems.Add(n.Status);
                        row.SubItems.Add(n.SpeedLabel);
                        row.SubItems.Add(n.IpAddresses);
                        row.SubItems.Add(n.DnsServers);
                        _lvData.Items.Add(row);
                    }
                    _lblStatus.Text = "Showing " + _adapters.Count + " network adapters.";
                }
            }
            finally
            {
                _lvData.EndUpdate();
            }
        }

        private void FlushDns()
        {
            string result = _toolsService.FlushDnsCache();
            _lblStatus.Text = result;
            MessageBox.Show(result, "DNS Cache Flush", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void UninstallSelected()
        {
            if (!_showingApps || _lvData.SelectedItems.Count == 0) return;
            InstalledAppItem app = _lvData.SelectedItems[0].Tag as InstalledAppItem;
            if (app == null || string.IsNullOrEmpty(app.UninstallString)) return;

            DialogResult confirm = MessageBox.Show(
                "Launch the official uninstaller for '" + app.DisplayName + "'?",
                "Confirm Uninstall",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c " + app.UninstallString) { CreateNoWindow = true, UseShellExecute = false });
                _logger.Info("SystemToolsForm", "Launched official uninstaller for " + app.DisplayName);
            }
            catch (Exception ex)
            {
                _logger.Error("SystemToolsForm", "Failed to launch uninstaller.", ex);
                MessageBox.Show("Unable to launch uninstaller: " + ex.Message, "System Tools", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
