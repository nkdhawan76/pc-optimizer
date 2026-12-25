using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Cleanup
{
    public sealed class JunkCleanerService : IJunkCleanerService
    {
        private readonly ICleanupHistoryStore _historyStore;
        private readonly IAppLogger _logger;
        private readonly string _overrideUserTempRoot;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);

        private const uint SHERB_NOCONFIRMATION = 0x00000001;
        private const uint SHERB_NOPROGRESSUI = 0x00000002;
        private const uint SHERB_NOSOUND = 0x00000004;

        public JunkCleanerService(ICleanupHistoryStore historyStore, IAppLogger logger)
            : this(historyStore, logger, null)
        {
        }

        /// <summary>
        /// Optional overrideUserTempRoot allows isolated integration tests on temporary folders.
        /// </summary>
        public JunkCleanerService(ICleanupHistoryStore historyStore, IAppLogger logger, string overrideUserTempRoot)
        {
            if (historyStore == null) throw new ArgumentNullException("historyStore");
            if (logger == null) throw new ArgumentNullException("logger");

            _historyStore = historyStore;
            _logger = logger;
            _overrideUserTempRoot = overrideUserTempRoot;
        }

        public Task<JunkScanReport> ScanAsync(IProgress<string> progress, CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                List<JunkCategoryResult> categories = new List<JunkCategoryResult>();
                bool cancelled = false;

                try
                {
                    if (!string.IsNullOrWhiteSpace(_overrideUserTempRoot))
                    {
                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.UserTemp,
                            "User Temporary Files",
                            "Temporary files in the configured scan folder.",
                            true,
                            false,
                            new[] { _overrideUserTempRoot },
                            null,
                            progress,
                            cancellationToken));
                    }
                    else
                    {
                        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.UserTemp,
                            "User Temporary Files",
                            "Temporary files created by user applications (%TEMP%).",
                            true,
                            false,
                            new[] { Path.GetTempPath() },
                            null,
                            progress,
                            cancellationToken));

                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.WindowsTemp,
                            "Windows Temporary Files",
                            "System-level temporary files in Windows\\Temp (some files may require elevation).",
                            false,
                            true,
                            new[] { Path.Combine(winDir, "Temp") },
                            null,
                            progress,
                            cancellationToken));

                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.ThumbnailCache,
                            "Thumbnail Cache",
                            "Windows Explorer cached thumbnail databases (thumbcache_*.db).",
                            true,
                            false,
                            new[] { Path.Combine(localApp, "Microsoft", "Windows", "Explorer") },
                            "thumbcache_*.db",
                            progress,
                            cancellationToken));

                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.DirectXShaderCache,
                            "DirectX Shader Cache",
                            "Compiled graphics shader caches regenerated automatically when needed.",
                            true,
                            false,
                            new[] { Path.Combine(localApp, "D3DSCache") },
                            null,
                            progress,
                            cancellationToken));

                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.BrowserCache,
                            "Browser Cache (Edge / Chrome)",
                            "Cached web media only (passwords, cookies, and profiles are never touched).",
                            false,
                            false,
                            new[]
                            {
                                Path.Combine(localApp, "Microsoft", "Edge", "User Data", "Default", "Cache", "Cache_Data"),
                                Path.Combine(localApp, "Google", "Chrome", "User Data", "Default", "Cache", "Cache_Data")
                            },
                            null,
                            progress,
                            cancellationToken));

                        categories.Add(ScanDirectoryCategory(
                            JunkCategoryKind.CrashDumps,
                            "Application Crash Dumps",
                            "Local user-mode crash dump files (%LocalAppData%\\CrashDumps).",
                            false,
                            false,
                            new[] { Path.Combine(localApp, "CrashDumps") },
                            null,
                            progress,
                            cancellationToken));

                        categories.Add(ScanRecycleBin(progress, cancellationToken));
                    }
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }

                long totalBytes = 0;
                int totalFiles = 0;
                for (int i = 0; i < categories.Count; i++)
                {
                    totalBytes += categories[i].TotalBytes;
                    totalFiles += categories[i].FileCount;
                }

                _logger.Info("JunkCleaner", string.Format("Scan completed: {0} files, {1} bytes (Cancelled={2}).", totalFiles, totalBytes, cancelled));

                return new JunkScanReport
                {
                    ScannedAtUtc = DateTime.UtcNow,
                    Categories = categories,
                    TotalBytes = totalBytes,
                    TotalFileCount = totalFiles,
                    WasCancelled = cancelled
                };
            }, cancellationToken);
        }

        public Task<CleanupExecutionResult> CleanAsync(
            IList<JunkFileCandidate> approvedFiles,
            bool emptyRecycleBin,
            IProgress<int> progress,
            CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                int deleted = 0;
                int skipped = 0;
                long recovered = 0;
                bool cancelled = false;
                List<CleanupFailureItem> failures = new List<CleanupFailureItem>();

                int totalSteps = (approvedFiles != null ? approvedFiles.Count : 0) + (emptyRecycleBin ? 1 : 0);
                int completedSteps = 0;

                if (approvedFiles != null)
                {
                    for (int i = 0; i < approvedFiles.Count; i++)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            cancelled = true;
                            break;
                        }

                        JunkFileCandidate item = approvedFiles[i];
                        if (item == null || string.IsNullOrWhiteSpace(item.FullPath))
                        {
                            skipped++;
                            continue;
                        }

                        if (ProtectedPathGuard.IsProtectedPath(item.FullPath) || ProtectedPathGuard.IsReparsePoint(item.FullPath))
                        {
                            skipped++;
                            failures.Add(new CleanupFailureItem { Path = item.FullPath, Reason = "Protected path or reparse point." });
                            continue;
                        }

                        try
                        {
                            if (File.Exists(item.FullPath))
                            {
                                long size = new FileInfo(item.FullPath).Length;
                                File.Delete(item.FullPath);
                                deleted++;
                                recovered += size;
                            }
                            else
                            {
                                skipped++;
                            }
                        }
                        catch (Exception ex)
                        {
                            skipped++;
                            failures.Add(new CleanupFailureItem { Path = item.FullPath, Reason = ex.Message });
                        }

                        completedSteps++;
                        if (progress != null && totalSteps > 0)
                        {
                            progress.Report((int)Math.Min(100, completedSteps * 100L / totalSteps));
                        }
                    }
                }

                if (!cancelled && emptyRecycleBin)
                {
                    try
                    {
                        SHQUERYRBINFO rbInfo = new SHQUERYRBINFO();
                        rbInfo.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
                        int qResult = SHQueryRecycleBin(null, ref rbInfo);
                        int hr = SHEmptyRecycleBin(IntPtr.Zero, null, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
                        if (hr == 0 && qResult == 0)
                        {
                            deleted += (int)Math.Min(int.MaxValue, rbInfo.i64NumItems);
                            recovered += Math.Max(0, rbInfo.i64Size);
                        }
                    }
                    catch (Exception ex)
                    {
                        failures.Add(new CleanupFailureItem { Path = "Recycle Bin", Reason = ex.Message });
                    }

                    completedSteps++;
                    if (progress != null && totalSteps > 0)
                    {
                        progress.Report(100);
                    }
                }

                DateTime executedUtc = DateTime.UtcNow;
                CleanupExecutionResult result = new CleanupExecutionResult
                {
                    ExecutedAtUtc = executedUtc,
                    DeletedCount = deleted,
                    SkippedCount = skipped,
                    RecoveredBytes = recovered,
                    FailedItems = failures,
                    WasCancelled = cancelled
                };

                _historyStore.SaveLastCleanupSummary(new CleanupReportSummary
                {
                    HasRun = true,
                    LastCleanupUtc = executedUtc,
                    DeletedFilesCount = deleted,
                    SkippedFilesCount = skipped,
                    RecoveredBytes = recovered
                });

                _logger.Info("JunkCleaner", string.Format(
                    "Cleanup finished: deleted={0}, skipped={1}, recovered={2} bytes.",
                    deleted,
                    skipped,
                    recovered));

                return result;
            }, cancellationToken);
        }

        private static JunkCategoryResult ScanDirectoryCategory(
            JunkCategoryKind kind,
            string displayName,
            string description,
            bool selectedByDefault,
            bool requiresElevation,
            string[] roots,
            string searchPattern,
            IProgress<string> progress,
            CancellationToken ct)
        {
            List<JunkFileCandidate> files = new List<JunkFileCandidate>();
            long totalBytes = 0;

            if (progress != null)
            {
                progress.Report("Scanning " + displayName + "...");
            }

            for (int r = 0; r < roots.Length; r++)
            {
                ct.ThrowIfCancellationRequested();
                string root = roots[r];
                if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) continue;
                if (ProtectedPathGuard.IsProtectedPath(root) || ProtectedPathGuard.IsReparsePoint(root)) continue;

                CollectFilesSafe(root, kind, searchPattern, files, ref totalBytes, ct);
            }

            return new JunkCategoryResult
            {
                Category = kind,
                DisplayName = displayName,
                Description = description,
                IsSelectedByDefault = selectedByDefault,
                RequiresElevation = requiresElevation,
                Files = files,
                TotalBytes = totalBytes,
                FileCount = files.Count
            };
        }

        private static void CollectFilesSafe(
            string directory,
            JunkCategoryKind kind,
            string searchPattern,
            IList<JunkFileCandidate> files,
            ref long totalBytes,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                string[] entries = string.IsNullOrEmpty(searchPattern)
                    ? Directory.GetFiles(directory)
                    : Directory.GetFiles(directory, searchPattern);

                for (int i = 0; i < entries.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    string filePath = entries[i];
                    if (ProtectedPathGuard.IsProtectedPath(filePath) || ProtectedPathGuard.IsReparsePoint(filePath))
                    {
                        continue;
                    }

                    try
                    {
                        FileInfo fi = new FileInfo(filePath);
                        files.Add(new JunkFileCandidate
                        {
                            FullPath = filePath,
                            SizeBytes = fi.Length,
                            Category = kind,
                            LastModifiedUtc = fi.LastWriteTimeUtc
                        });
                        totalBytes += fi.Length;
                    }
                    catch
                    {
                        // Skip inaccessible files.
                    }
                }
            }
            catch
            {
                // Skip inaccessible directories.
            }

            try
            {
                string[] subDirs = Directory.GetDirectories(directory);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    string sub = subDirs[i];
                    if (ProtectedPathGuard.IsProtectedPath(sub) || ProtectedPathGuard.IsReparsePoint(sub))
                    {
                        continue;
                    }

                    CollectFilesSafe(sub, kind, searchPattern, files, ref totalBytes, ct);
                }
            }
            catch
            {
                // Skip inaccessible subdirectories.
            }
        }

        private static JunkCategoryResult ScanRecycleBin(IProgress<string> progress, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (progress != null) progress.Report("Checking Recycle Bin...");

            long size = 0;
            int count = 0;
            try
            {
                SHQUERYRBINFO info = new SHQUERYRBINFO();
                info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
                if (SHQueryRecycleBin(null, ref info) == 0)
                {
                    size = Math.Max(0, info.i64Size);
                    count = (int)Math.Min(int.MaxValue, Math.Max(0, info.i64NumItems));
                }
            }
            catch
            {
                // Fallback to 0 if shell query fails.
            }

            return new JunkCategoryResult
            {
                Category = JunkCategoryKind.RecycleBin,
                DisplayName = "Recycle Bin",
                Description = "Files currently waiting in the Windows Recycle Bin.",
                IsSelectedByDefault = false,
                RequiresElevation = false,
                Files = new List<JunkFileCandidate>(),
                TotalBytes = size,
                FileCount = count
            };
        }
    }
}
