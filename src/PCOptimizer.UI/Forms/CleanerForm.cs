using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.UI.Controls;

namespace PCOptimizer.UI.Forms
{
    public sealed class CleanerForm : UserControl
    {
        private readonly IJunkCleanerService _cleanerService;
        private readonly IAppLogger _logger;
        private CancellationTokenSource _cts;
        private JunkScanReport _lastReport;

        private ModernButton _btnScan;
        private ModernButton _btnClean;
        private ModernButton _btnCancel;
        private Label _lblStatus;
        private Label _lblSummaryPill;
        private ProgressBarEx _progressBar;
        private ListView _lvCategories;
        private ListView _lvPreviewFiles;
        private Label _lblPreviewHeader;

        public CleanerForm(IJunkCleanerService cleanerService, IAppLogger logger)
        {
            if (cleanerService == null) throw new ArgumentNullException("cleanerService");
            if (logger == null) throw new ArgumentNullException("logger");

            _cleanerService = cleanerService;
            _logger = logger;

            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = ThemePalette.MainBackground;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(24, 20, 24, 24);

            BuildLayout();
        }

        private void BuildLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.BackColor = Color.Transparent;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 142f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));

            root.Controls.Add(BuildActionHeaderCard(), 0, 0);
            root.Controls.Add(BuildCategoriesCard(), 0, 1);
            root.Controls.Add(BuildPreviewCard(), 0, 2);

            Controls.Add(root);
        }

        private RoundedCardPanel BuildActionHeaderCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 14);

            Label lblTitle = new Label();
            lblTitle.Text = "Smart Junk Cleaner";
            lblTitle.UseMnemonic = false;
            lblTitle.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            lblTitle.ForeColor = ThemePalette.TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 16);

            _lblSummaryPill = new Label();
            _lblSummaryPill.Text = "Ready to Scan";
            _lblSummaryPill.UseMnemonic = false;
            _lblSummaryPill.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblSummaryPill.ForeColor = ThemePalette.PrimaryBlue;
            _lblSummaryPill.BackColor = ThemePalette.LightBlue;
            _lblSummaryPill.AutoSize = true;
            _lblSummaryPill.Padding = new Padding(10, 4, 10, 4);
            _lblSummaryPill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblSummaryPill.Location = new Point(card.Width - 150, 16);

            _lblStatus = new Label();
            _lblStatus.Text = "Scan temporary locations first, review files, and approve what to delete. Personal folders are always protected.";
            _lblStatus.UseMnemonic = false;
            _lblStatus.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            _lblStatus.ForeColor = ThemePalette.TextSecondary;
            _lblStatus.AutoSize = true;
            _lblStatus.Location = new Point(20, 44);

            _btnScan = new ModernButton { Text = "Scan for Junk", Variant = ModernButtonVariant.Primary, Location = new Point(20, 74), Size = new Size(140, 36) };
            _btnScan.Click += delegate { StartScan(); };

            _btnClean = new ModernButton { Text = "Clean Selected", Variant = ModernButtonVariant.Secondary, Location = new Point(170, 74), Size = new Size(142, 36), Enabled = false };
            _btnClean.Click += delegate { ConfirmAndClean(); };

            _btnCancel = new ModernButton { Text = "Cancel", Variant = ModernButtonVariant.Subtle, Location = new Point(322, 74), Size = new Size(96, 36), Enabled = false };
            _btnCancel.Click += delegate { CancelCurrentOperation(); };

            _progressBar = new ProgressBarEx { Location = new Point(436, 88), Size = new Size(300, 8), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Visible = false };

            card.Controls.Add(lblTitle);
            card.Controls.Add(_lblSummaryPill);
            card.Controls.Add(_lblStatus);
            card.Controls.Add(_btnScan);
            card.Controls.Add(_btnClean);
            card.Controls.Add(_btnCancel);
            card.Controls.Add(_progressBar);
            return card;
        }

        private RoundedCardPanel BuildCategoriesCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 14);

            Label header = new Label();
            header.Text = "Cleanup Categories (Check categories to include, click a row to preview files)";
            header.UseMnemonic = false;
            header.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            header.ForeColor = ThemePalette.TextPrimary;
            header.Dock = DockStyle.Top;
            header.Height = 28;

            _lvCategories = new ListView();
            _lvCategories.Dock = DockStyle.Fill;
            _lvCategories.View = View.Details;
            _lvCategories.CheckBoxes = true;
            _lvCategories.FullRowSelect = true;
            _lvCategories.BorderStyle = BorderStyle.None;
            _lvCategories.BackColor = ThemePalette.Surface;
            _lvCategories.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _lvCategories.Columns.Add("Category", 240);
            _lvCategories.Columns.Add("Files", 90);
            _lvCategories.Columns.Add("Recoverable", 120);
            _lvCategories.Columns.Add("Notes", 380);
            _lvCategories.SelectedIndexChanged += delegate { PopulateSelectedCategoryPreview(); };
            _lvCategories.ItemChecked += delegate { UpdateSelectedSummary(); };

            card.Controls.Add(_lvCategories);
            card.Controls.Add(header);
            return card;
        }

        private RoundedCardPanel BuildPreviewCard()
        {
            RoundedCardPanel card = new RoundedCardPanel();
            card.Dock = DockStyle.Fill;

            _lblPreviewHeader = new Label();
            _lblPreviewHeader.Text = "File Preview (Select a category above after scanning)";
            _lblPreviewHeader.UseMnemonic = false;
            _lblPreviewHeader.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _lblPreviewHeader.ForeColor = ThemePalette.TextPrimary;
            _lblPreviewHeader.Dock = DockStyle.Top;
            _lblPreviewHeader.Height = 28;

            _lvPreviewFiles = new ListView();
            _lvPreviewFiles.Dock = DockStyle.Fill;
            _lvPreviewFiles.View = View.Details;
            _lvPreviewFiles.FullRowSelect = true;
            _lvPreviewFiles.BorderStyle = BorderStyle.None;
            _lvPreviewFiles.BackColor = ThemePalette.Surface;
            _lvPreviewFiles.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            _lvPreviewFiles.Columns.Add("File Path", 560);
            _lvPreviewFiles.Columns.Add("Size", 110);
            _lvPreviewFiles.Columns.Add("Last Modified (UTC)", 160);

            card.Controls.Add(_lvPreviewFiles);
            card.Controls.Add(_lblPreviewHeader);
            return card;
        }

        private void StartScan()
        {
            _cts = new CancellationTokenSource();
            SetBusy(true, "Scanning eligible temporary locations...");
            _lvCategories.Items.Clear();
            _lvPreviewFiles.Items.Clear();
            _lastReport = null;

            IProgress<string> progress = new Progress<string>(delegate(string msg)
            {
                if (!IsDisposed) _lblStatus.Text = msg;
            });

            _cleanerService.ScanAsync(progress, _cts.Token).ContinueWith(delegate(Task<JunkScanReport> t)
            {
                if (IsDisposed) return;
                SetBusy(false, null);

                if (t.IsFaulted)
                {
                    _logger.Error("CleanerForm", "Junk scan failed.", t.Exception);
                    _lblStatus.Text = "Scan failed. Check local logs for details.";
                    return;
                }

                _lastReport = t.Result;
                PopulateCategories(_lastReport);
                _lblStatus.Text = _lastReport.WasCancelled
                    ? "Scan cancelled. Partial results shown below."
                    : string.Format(CultureInfo.InvariantCulture, "Scan complete: {0} files ({1}) eligible for review.", _lastReport.TotalFileCount, ByteFormatter.FormatBytes(_lastReport.TotalBytes));
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void PopulateCategories(JunkScanReport report)
        {
            _lvCategories.BeginUpdate();
            try
            {
                _lvCategories.Items.Clear();
                if (report == null || report.Categories == null) return;

                for (int i = 0; i < report.Categories.Count; i++)
                {
                    JunkCategoryResult cat = report.Categories[i];
                    ListViewItem item = new ListViewItem(cat.DisplayName);
                    item.Checked = cat.IsSelectedByDefault && cat.FileCount > 0;
                    item.Tag = cat;
                    item.SubItems.Add(cat.FileCount.ToString(CultureInfo.InvariantCulture));
                    item.SubItems.Add(ByteFormatter.FormatBytes(cat.TotalBytes));
                    item.SubItems.Add(cat.RequiresElevation ? cat.Description + " [Admin may be needed]" : cat.Description);
                    _lvCategories.Items.Add(item);
                }

                if (_lvCategories.Items.Count > 0)
                {
                    _lvCategories.Items[0].Selected = true;
                }
            }
            finally
            {
                _lvCategories.EndUpdate();
            }

            UpdateSelectedSummary();
        }

        private void PopulateSelectedCategoryPreview()
        {
            _lvPreviewFiles.BeginUpdate();
            try
            {
                _lvPreviewFiles.Items.Clear();
                if (_lvCategories.SelectedItems.Count == 0) return;

                JunkCategoryResult cat = _lvCategories.SelectedItems[0].Tag as JunkCategoryResult;
                if (cat == null) return;

                if (cat.Category == JunkCategoryKind.RecycleBin)
                {
                    _lblPreviewHeader.Text = string.Format(CultureInfo.InvariantCulture, "Recycle Bin ({0} items, {1})", cat.FileCount, ByteFormatter.FormatBytes(cat.TotalBytes));
                    return;
                }

                int maxPreview = Math.Min(500, cat.Files.Count);
                _lblPreviewHeader.Text = cat.Files.Count > maxPreview
                    ? string.Format(CultureInfo.InvariantCulture, "File Preview — {0} (showing first {1} of {2} files)", cat.DisplayName, maxPreview, cat.Files.Count)
                    : string.Format(CultureInfo.InvariantCulture, "File Preview — {0} ({1} files)", cat.DisplayName, cat.Files.Count);

                for (int i = 0; i < maxPreview; i++)
                {
                    JunkFileCandidate f = cat.Files[i];
                    ListViewItem row = new ListViewItem(f.FullPath);
                    row.SubItems.Add(ByteFormatter.FormatBytes(f.SizeBytes));
                    row.SubItems.Add(f.LastModifiedUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                    _lvPreviewFiles.Items.Add(row);
                }
            }
            finally
            {
                _lvPreviewFiles.EndUpdate();
            }
        }

        private void UpdateSelectedSummary()
        {
            long selectedBytes = 0;
            int selectedFiles = 0;
            bool hasSelection = false;

            for (int i = 0; i < _lvCategories.Items.Count; i++)
            {
                if (_lvCategories.Items[i].Checked)
                {
                    JunkCategoryResult cat = _lvCategories.Items[i].Tag as JunkCategoryResult;
                    if (cat != null && cat.FileCount > 0)
                    {
                        hasSelection = true;
                        selectedBytes += cat.TotalBytes;
                        selectedFiles += cat.FileCount;
                    }
                }
            }

            _btnClean.Enabled = hasSelection && !_btnCancel.Enabled;
            _lblSummaryPill.Text = hasSelection
                ? string.Format(CultureInfo.InvariantCulture, "Selected: {0} ({1} items)", ByteFormatter.FormatBytes(selectedBytes), selectedFiles)
                : "No Items Selected";
        }

        private void ConfirmAndClean()
        {
            List<JunkFileCandidate> approvedFiles = new List<JunkFileCandidate>();
            bool emptyRecycleBin = false;
            long estimatedBytes = 0;
            int estimatedCount = 0;

            for (int i = 0; i < _lvCategories.Items.Count; i++)
            {
                if (!_lvCategories.Items[i].Checked) continue;
                JunkCategoryResult cat = _lvCategories.Items[i].Tag as JunkCategoryResult;
                if (cat == null || cat.FileCount == 0) continue;

                estimatedBytes += cat.TotalBytes;
                estimatedCount += cat.FileCount;
                if (cat.Category == JunkCategoryKind.RecycleBin)
                {
                    emptyRecycleBin = true;
                }
                else if (cat.Files != null)
                {
                    approvedFiles.AddRange(cat.Files);
                }
            }

            if (estimatedCount == 0) return;

            DialogResult confirm = MessageBox.Show(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "Permanently delete {0} selected temporary items (estimated {1})?\r\n\r\nLocked or protected files will be skipped automatically.",
                    estimatedCount,
                    ByteFormatter.FormatBytes(estimatedBytes)),
                "Confirm Safe Cleanup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            _cts = new CancellationTokenSource();
            SetBusy(true, "Cleaning approved temporary files...");
            _progressBar.Visible = true;
            _progressBar.Value = 0;

            IProgress<int> progress = new Progress<int>(delegate(int pct)
            {
                if (!IsDisposed) _progressBar.Value = pct;
            });

            _cleanerService.CleanAsync(approvedFiles, emptyRecycleBin, progress, _cts.Token).ContinueWith(delegate(Task<CleanupExecutionResult> t)
            {
                if (IsDisposed) return;
                SetBusy(false, null);
                _progressBar.Visible = false;

                if (t.IsFaulted)
                {
                    _logger.Error("CleanerForm", "Cleanup execution failed.", t.Exception);
                    _lblStatus.Text = "Cleanup encountered an error. Check local logs.";
                    return;
                }

                CleanupExecutionResult res = t.Result;
                _lblStatus.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Cleanup complete: {0} deleted, {1} skipped, {2} recovered.",
                    res.DeletedCount,
                    res.SkippedCount,
                    ByteFormatter.FormatBytes(res.RecoveredBytes));
                _lblSummaryPill.Text = "Recovered " + ByteFormatter.FormatBytes(res.RecoveredBytes);
                _lblSummaryPill.ForeColor = ThemePalette.SuccessGreen;
                _lblSummaryPill.BackColor = ThemePalette.SuccessLight;
                _btnClean.Enabled = false;
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void CancelCurrentOperation()
        {
            if (_cts != null && !_cts.IsCancellationRequested)
            {
                _cts.Cancel();
                _lblStatus.Text = "Cancelling operation...";
            }
        }

        private void SetBusy(bool busy, string status)
        {
            _btnScan.Enabled = !busy;
            _btnCancel.Enabled = busy;
            if (busy)
            {
                _btnClean.Enabled = false;
                _lblSummaryPill.ForeColor = ThemePalette.PrimaryBlue;
                _lblSummaryPill.BackColor = ThemePalette.LightBlue;
            }
            if (!string.IsNullOrEmpty(status))
            {
                _lblStatus.Text = status;
            }
        }
    }
}
