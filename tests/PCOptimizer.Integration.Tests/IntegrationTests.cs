using System;
using System.IO;
using PCOptimizer.Core.Models;
using PCOptimizer.Core.Services;
using PCOptimizer.Infrastructure.Logging;
using PCOptimizer.Infrastructure.Reports;
using PCOptimizer.System.Memory;
using PCOptimizer.System.Processes;
using PCOptimizer.System.Storage;
using PCOptimizer.System.Windows;

namespace PCOptimizer.Integration.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("Running PCOptimizer.Integration.Tests (Arch={0})...", Environment.Is64BitProcess ? "x64" : "x86");
            string tempRoot = Path.Combine(Path.GetTempPath(), "PCOptimizer_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);

            try
            {
                string logDir = Path.Combine(tempRoot, "logs");
                string reportPath = Path.Combine(tempRoot, "reports", "last-cleanup.txt");

                FileAppLogger logger = new FileAppLogger(logDir);
                CleanupHistoryStore store = new CleanupHistoryStore(reportPath);

                DateTime nowUtc = DateTime.UtcNow;
                store.SaveLastCleanupSummary(new CleanupReportSummary
                {
                    HasRun = true,
                    LastCleanupUtc = nowUtc,
                    RecoveredBytes = 4096,
                    DeletedFilesCount = 3,
                    SkippedFilesCount = 1
                });

                DashboardService dashboard = new DashboardService(
                    new CpuMonitorService(),
                    new MemoryMonitorService(),
                    new DiskMonitorService(),
                    new SystemInfoService(),
                    store,
                    logger);

                SystemSnapshot snapshot = dashboard.CaptureSnapshot();
                if (snapshot.Memory.TotalPhysicalBytes == 0 || snapshot.Disks.Count == 0 || !snapshot.LastCleanup.HasRun)
                {
                    Console.WriteLine("  [FAIL] End-to-end DashboardService snapshot validation failed.");
                    return 1;
                }

                logger.Info("IntegrationTest", "Dashboard snapshot verified.");
                string[] logFiles = Directory.GetFiles(logDir, "pcoptimizer-*.log");
                if (logFiles.Length == 0)
                {
                    Console.WriteLine("  [FAIL] Expected log file was not created.");
                    return 1;
                }

                Console.WriteLine("  [PASS] DashboardAndLogging_EndToEnd");
                Console.WriteLine("Summary: 1 passed, 0 failed.");
                return 0;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempRoot))
                    {
                        Directory.Delete(tempRoot, true);
                    }
                }
                catch
                {
                    // Best-effort cleanup of temp test directory.
                }
            }
        }
    }
}
