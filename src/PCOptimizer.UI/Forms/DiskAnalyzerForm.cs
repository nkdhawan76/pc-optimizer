using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class DiskAnalyzerForm : UserControl
    {
        private readonly IDiskAnalyzerService _analyzerService;
        private readonly IDiskMonitorService _diskMonitor;
        private readonly IAppLogger _logger;
        private CancellationTokenSource _cts;

        private ComboBox _cmbDrives;
        private Label _lblStatus;
        private ModernButton _btnAnalyze;
        private ModernButton _btnDuplicates;
        private ModernButton _btnCancel;
        private ModernButton _btnOpenFolder;
        private ListView _lvResults;

        public DiskAnalyzerForm(IDiskAnalyzerService analyzerService, IDiskMonitorService diskMonitor, IAppLogger logger)
        {
            if (analyzerService == null) throw new ArgumentNullException("analyzerService");
            if (diskMonitor == null) throw new ArgumentNullException("diskMonitor");
            if (logger == null) throw new ArgumentNullException("logger");

            _analyzerService = analyzerService;
            _diskMonitor = diskMonitor;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            Padding = new Padding(22, 18, 22, 18);

            BuildLayout();
            LoadDrives();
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
            Label lblTitle = new Label { Text = "Disk Analyzer & Duplicate Finder", UseMnemonic = false, Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = ThemePalette.TextPrimary, AutoSize = true, Location = new Point(20, 14) };
            _lblStatus = new Label { Text = "Select a drive to analyze folder sizes, large files (>25 MB), or SHA-256 duplicates.", UseMnemonic = false, Font = new Font("Segoe UI", 8.8f), ForeColor = ThemePalette.TextSecondary, AutoSize = true, Location = new Point(20, 40) };

            _cmbDrives = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f), Location = new Point(20, 72), Size = new Size(160, 28) };

            _btnAnalyze = new ModernButton { Text = "Analyze Folders & Large Files", Variant = ModernButtonVariant.Primary, Location = new Point(192, 68), Size = new Size(204, 34) };
            _btnAnalyze.Click += delegate { RunFolderAndLargeAnalysis(); };

            _btnDuplicates = new ModernButton { Text = "Find Duplicates (SHA-256)", Variant = ModernButtonVariant.Secondary, Location = new Point(406, 68), Size = new Size(184, 34) };
            _btnDuplicates.Click += delegate { RunDuplicateScan(); };

            _btnCancel = new ModernButton { Text = "Cancel", Variant = ModernButtonVariant.Subtle, Location = new Point(600, 68), Size = new Size(86, 34), Enabled = false };
            _btnCancel.Click += delegate { if (_cts != null) _cts.Cancel(); };

            _btnOpenFolder = new ModernButton { Text = "Open Location", Variant = ModernButtonVariant.Subtle, Location = new Point(696, 68), Size = new Size(116, 34), Enabled = false };
            _btnOpenFolder.Click += delegate { OpenSelectedPath(); };

            topCard.Controls.Add(lblTitle);
            topCard.Controls.Add(_lblStatus);
            topCard.Controls.Add(_cmbDrives);
            topCard.Controls.Add(_btnAnalyze);
            topCard.Controls.Add(_btnDuplicates);
            topCard.Controls.Add(_btnCancel);
            topCard.Controls.Add(_btnOpenFolder);

            RoundedCardPanel listCard = new RoundedCardPanel { Dock = DockStyle.Fill };
            _lvResults = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.None,
                BackColor = ThemePalette.Surface,
                Font = new Font("Segoe UI", 9f)
            };
            _lvResults.Columns.Add("Type", 120);
            _lvResults.Columns.Add("Path", 520);
            _lvResults.Columns.Add("Size", 110);
            _lvResults.Columns.Add("Details", 180);
            _lvResults.SelectedIndexChanged += delegate { _btnOpenFolder.Enabled = _lvResults.SelectedItems.Count > 0; };
            listCard.Controls.Add(_lvResults);

            root.Controls.Add(topCard, 0, 0);
            root.Controls.Add(listCard, 0, 1);
            Controls.Add(root);
        }

        private void LoadDrives()
        {
            IList<DiskInfo> disks = _diskMonitor.GetFixedDisks();
            _cmbDrives.Items.Clear();
            for (int i = 0; i < disks.Count; i++)
            {
                _cmbDrives.Items.Add(disks[i].Name);
            }
            if (_cmbDrives.Items.Count > 0) _cmbDrives.SelectedIndex = 0;
        }

        private void RunFolderAndLargeAnalysis()
        {
            string root = _cmbDrives.SelectedItem as string;
            if (string.IsNullOrEmpty(root)) return;

            _cts = new CancellationTokenSource();
            SetBusy(true, "Analyzing " + root + "...");
            _lvResults.Items.Clear();

            IProgress<string> progress = new Progress<string>(delegate(string msg) { if (!IsDisposed) _lblStatus.Text = msg; });
            _analyzerService.AnalyzeFoldersAndLargeFilesAsync(root, 25L * 1024L * 1024L, progress, _cts.Token)
                .ContinueWith(delegate(Task<DiskAnalysisReport> t)
                {
                    if (IsDisposed) return;
                    SetBusy(false, null);
                    if (t.IsFaulted || t.Result == null)
                    {
                        _lblStatus.Text = "Disk analysis failed.";
                        return;
                    }

                    DiskAnalysisReport r = t.Result;
                    _lvResults.BeginUpdate();
                    try
                    {
                        for (int i = 0; i < r.TopFolders.Count; i++)
                        {
                            FolderSizeItem f = r.TopFolders[i];
                            ListViewItem row = new ListViewItem("Folder");
                            row.Tag = f.FolderPath;
                            row.SubItems.Add(f.FolderPath);
                            row.SubItems.Add(ByteFormatter.FormatBytes(f.SizeBytes));
                            row.SubItems.Add(f.FileCount.ToString(CultureInfo.InvariantCulture) + " files");
                            _lvResults.Items.Add(row);
                        }
                        for (int i = 0; i < r.LargeFiles.Count; i++)
                        {
                            LargeFileItem lf = r.LargeFiles[i];
                            ListViewItem row = new ListViewItem("Large File");
                            row.Tag = lf.FullPath;
                            row.SubItems.Add(lf.FullPath);
                            row.SubItems.Add(ByteFormatter.FormatBytes(lf.SizeBytes));
                            row.SubItems.Add(lf.LastModifiedUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                            _lvResults.Items.Add(row);
                        }
                    }
                    finally
                    {
                        _lvResults.EndUpdate();
                    }

                    _lblStatus.Text = string.Format(CultureInfo.InvariantCulture, "Found {0} top-level folders and {1} large files (>25 MB).", r.TopFolders.Count, r.LargeFiles.Count);
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void RunDuplicateScan()
        {
            string root = _cmbDrives.SelectedItem as string;
            if (string.IsNullOrEmpty(root)) return;

            _cts = new CancellationTokenSource();
            SetBusy(true, "Scanning for duplicate files (SHA-256) in " + root + "...");
            _lvResults.Items.Clear();

            IProgress<string> progress = new Progress<string>(delegate(string msg) { if (!IsDisposed) _lblStatus.Text = msg; });
            _analyzerService.FindDuplicateFilesAsync(root, 1024L * 1024L, progress, _cts.Token)
                .ContinueWith(delegate(Task<IList<DuplicateGroupItem>> t)
                {
                    if (IsDisposed) return;
                    SetBusy(false, null);
                    if (t.IsFaulted || t.Result == null)
                    {
                        _lblStatus.Text = "Duplicate scan failed.";
                        return;
                    }

                    IList<DuplicateGroupItem> groups = t.Result;
                    _lvResults.BeginUpdate();
                    try
                    {
                        for (int i = 0; i < groups.Count; i++)
                        {
                            DuplicateGroupItem g = groups[i];
                            for (int j = 0; j < g.FilePaths.Count; j++)
                            {
                                ListViewItem row = new ListViewItem("Duplicate #" + (i + 1));
                                row.Tag = g.FilePaths[j];
                                row.SubItems.Add(g.FilePaths[j]);
                                row.SubItems.Add(ByteFormatter.FormatBytes(g.FileSizeBytes));
                                row.SubItems.Add("SHA-256: " + g.Sha256Hash.Substring(0, 12) + "...");
                                _lvResults.Items.Add(row);
                            }
                        }
                    }
                    finally
                    {
                        _lvResults.EndUpdate();
                    }

                    _lblStatus.Text = string.Format(CultureInfo.InvariantCulture, "Found {0} duplicate file groups (>=1 MB). No files are deleted automatically.", groups.Count);
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void OpenSelectedPath()
        {
            if (_lvResults.SelectedItems.Count == 0) return;
            string path = _lvResults.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (File.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
                else if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                _logger.Warning("DiskAnalyzerForm", "Unable to open path: " + ex.Message);
            }
        }

        private void SetBusy(bool busy, string status)
        {
            _btnAnalyze.Enabled = !busy;
            _btnDuplicates.Enabled = !busy;
            _cmbDrives.Enabled = !busy;
            _btnCancel.Enabled = busy;
            if (!string.IsNullOrEmpty(status)) _lblStatus.Text = status;
        }
    }
}
