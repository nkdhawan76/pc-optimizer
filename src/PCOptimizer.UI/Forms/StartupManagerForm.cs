using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class StartupManagerForm : UserControl
    {
        private readonly IStartupManagerService _startupService;
        private readonly IAppLogger _logger;
        private IList<StartupEntryItem> _allEntries = new List<StartupEntryItem>();

        private TextBox _txtSearch;
        private Label _lblStatus;
        private ListView _lvEntries;
        private ModernButton _btnEnable;
        private ModernButton _btnDisable;
        private ModernButton _btnOpenLocation;

        public StartupManagerForm(IStartupManagerService startupService, IAppLogger logger)
        {
            if (startupService == null) throw new ArgumentNullException("startupService");
            if (logger == null) throw new ArgumentNullException("logger");

            _startupService = startupService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            Padding = new Padding(22, 18, 22, 18);

            BuildLayout();
            LoadEntriesAsync();
        }

        private void BuildLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.BackColor = Color.Transparent;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            RoundedCardPanel topCard = new RoundedCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12) };
            Label lblTitle = new Label { Text = "Startup Manager", UseMnemonic = false, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(20, 14) };
            _lblStatus = new Label { Text = "Inspect Windows startup applications. System and security entries are protected.", UseMnemonic = false, Font = new Font("Segoe UI", 8.8f), ForeColor = ThemePalette.TextSecondary, AutoSize = true, Location = new Point(20, 40) };

            _txtSearch = new TextBox { Font = new Font("Segoe UI", 9.5f), BorderStyle = BorderStyle.FixedSingle, Location = new Point(20, 72), Size = new Size(240, 28) };
            _txtSearch.TextChanged += delegate { ApplyFilter(); };

            ModernButton btnRefresh = new ModernButton { Text = "Refresh", Variant = ModernButtonVariant.Secondary, Location = new Point(272, 68), Size = new Size(92, 34) };
            btnRefresh.Click += delegate { LoadEntriesAsync(); };

            _btnEnable = new ModernButton { Text = "Enable", Variant = ModernButtonVariant.Primary, Location = new Point(374, 68), Size = new Size(88, 34), Enabled = false };
            _btnEnable.Click += delegate { ToggleSelected(true); };

            _btnDisable = new ModernButton { Text = "Disable", Variant = ModernButtonVariant.Subtle, Location = new Point(472, 68), Size = new Size(88, 34), Enabled = false };
            _btnDisable.Click += delegate { ToggleSelected(false); };

            _btnOpenLocation = new ModernButton { Text = "Open File Location", Variant = ModernButtonVariant.Subtle, Location = new Point(570, 68), Size = new Size(146, 34), Enabled = false };
            _btnOpenLocation.Click += delegate { OpenSelectedLocation(); };

            topCard.Controls.Add(lblTitle);
            topCard.Controls.Add(_lblStatus);
            topCard.Controls.Add(_txtSearch);
            topCard.Controls.Add(btnRefresh);
            topCard.Controls.Add(_btnEnable);
            topCard.Controls.Add(_btnDisable);
            topCard.Controls.Add(_btnOpenLocation);

            RoundedCardPanel listCard = new RoundedCardPanel { Dock = DockStyle.Fill };
            _lvEntries = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.None,
                BackColor = ThemePalette.Surface,
                Font = new Font("Segoe UI", 9f)
            };
            _lvEntries.Columns.Add("Application", 200);
            _lvEntries.Columns.Add("Publisher", 170);
            _lvEntries.Columns.Add("Status", 95);
            _lvEntries.Columns.Add("Source", 140);
            _lvEntries.Columns.Add("Command / Path", 340);
            _lvEntries.SelectedIndexChanged += delegate { UpdateActionButtons(); };
            listCard.Controls.Add(_lvEntries);

            root.Controls.Add(topCard, 0, 0);
            root.Controls.Add(listCard, 0, 1);
            Controls.Add(root);
        }

        private void LoadEntriesAsync()
        {
            _lblStatus.Text = "Loading startup entries...";
            Task.Factory.StartNew(delegate
            {
                return _startupService.GetStartupEntries();
            }).ContinueWith(delegate(Task<IList<StartupEntryItem>> t)
            {
                if (IsDisposed) return;
                if (t.IsFaulted || t.Result == null)
                {
                    _lblStatus.Text = "Failed to enumerate startup entries.";
                    return;
                }

                _allEntries = t.Result;
                ApplyFilter();
                _lblStatus.Text = "Found " + _allEntries.Count + " startup entries.";
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void ApplyFilter()
        {
            string q = (_txtSearch.Text ?? string.Empty).Trim();
            _lvEntries.BeginUpdate();
            try
            {
                _lvEntries.Items.Clear();
                for (int i = 0; i < _allEntries.Count; i++)
                {
                    StartupEntryItem item = _allEntries[i];
                    if (!string.IsNullOrEmpty(q) &&
                        item.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                        (item.Publisher ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    ListViewItem row = new ListViewItem(item.Name);
                    row.Tag = item;
                    row.SubItems.Add(item.Publisher ?? "Unknown");
                    row.SubItems.Add(item.IsEnabled ? "Enabled" : "Disabled");
                    row.SubItems.Add(item.SourceLocation);
                    row.SubItems.Add(item.Command);
                    _lvEntries.Items.Add(row);
                }
            }
            finally
            {
                _lvEntries.EndUpdate();
            }
            UpdateActionButtons();
        }

        private void UpdateActionButtons()
        {
            StartupEntryItem selected = GetSelected();
            _btnEnable.Enabled = selected != null && !selected.IsEnabled && !string.IsNullOrEmpty(selected.RegistrySubKey);
            _btnDisable.Enabled = selected != null && selected.IsEnabled && !selected.IsSystemOrSecurity && !string.IsNullOrEmpty(selected.RegistrySubKey);
            _btnOpenLocation.Enabled = selected != null && !string.IsNullOrEmpty(selected.ExecutablePath) && File.Exists(selected.ExecutablePath);
        }

        private StartupEntryItem GetSelected()
        {
            if (_lvEntries.SelectedItems.Count == 0) return null;
            return _lvEntries.SelectedItems[0].Tag as StartupEntryItem;
        }

        private void ToggleSelected(bool enable)
        {
            StartupEntryItem entry = GetSelected();
            if (entry == null) return;

            DialogResult confirm = MessageBox.Show(
                string.Format("{0} startup entry '{1}'?", enable ? "Enable" : "Disable", entry.Name),
                "Confirm Startup Change",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            string err;
            if (_startupService.SetStartupEntryEnabled(entry, enable, out err))
            {
                _lblStatus.Text = string.Format("Startup entry '{0}' {1}.", entry.Name, enable ? "enabled" : "disabled");
                ApplyFilter();
            }
            else
            {
                MessageBox.Show(err ?? "Unable to update startup entry.", "Startup Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenSelectedLocation()
        {
            StartupEntryItem entry = GetSelected();
            if (entry == null || string.IsNullOrEmpty(entry.ExecutablePath)) return;
            try
            {
                Process.Start("explorer.exe", "/select,\"" + entry.ExecutablePath + "\"");
            }
            catch (Exception ex)
            {
                _logger.Warning("StartupManagerForm", "Could not open file location: " + ex.Message);
            }
        }
    }
}
