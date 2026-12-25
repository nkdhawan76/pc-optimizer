using System;
using System.IO;
using PCOptimizer.Core.Models;
using PCOptimizer.Core.Services;
using PCOptimizer.Infrastructure.Licensing;
using PCOptimizer.Infrastructure.Logging;
using PCOptimizer.Infrastructure.Reports;
using PCOptimizer.Infrastructure.Security;
using PCOptimizer.Infrastructure.Updates;
using PCOptimizer.System.Cleanup;
using PCOptimizer.System.Diagnostics;
using PCOptimizer.System.Memory;
using PCOptimizer.System.Processes;
using PCOptimizer.System.Startup;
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

                string sampleFile = Path.Combine(tempRoot, "sample.bin");
                File.WriteAllText(sampleFile, "pc-optimizer-integrity-check");
                Sha256HashVerifier hashVerifier = new Sha256HashVerifier();
                string actualHash = hashVerifier.ComputeSha256(sampleFile);
                if (!hashVerifier.VerifySha256(sampleFile, actualHash) || hashVerifier.VerifySha256(sampleFile, "0000"))
                {
                    Console.WriteLine("  [FAIL] Sha256HashVerifier validation failed.");
                    return 1;
                }
                Console.WriteLine("  [PASS] Sha256HashVerifier_ValidatesAndRejectsMismatch");

                AuthenticodeSignatureVerifier sigVerifier = new AuthenticodeSignatureVerifier();
                SignatureVerificationResult sigRes = sigVerifier.VerifyFileSignature(sampleFile, "PC Optimizer");
                if (sigRes.IsValid)
                {
                    Console.WriteLine("  [FAIL] Unsigned file should not pass Authenticode verification.");
                    return 1;
                }
                Console.WriteLine("  [PASS] AuthenticodeSignatureVerifier_RejectsUnsignedFile");

                if (!GitHubReleaseUpdateService.IsTrustedHttpsAssetUrl("https://github.com/nkdhawan76/pc-optimizer/releases/download/v0.1.0/setup.exe") ||
                    GitHubReleaseUpdateService.IsTrustedHttpsAssetUrl("http://github.com/nkdhawan76/pc-optimizer/releases/download/v0.1.0/setup.exe") ||
                    GitHubReleaseUpdateService.IsTrustedHttpsAssetUrl("https://evil.example.com/setup.exe"))
                {
                    Console.WriteLine("  [FAIL] Update URL trust validation failed.");
                    return 1;
                }
                Console.WriteLine("  [PASS] GitHubReleaseUpdateService_EnforcesTrustedHttpsUrls");

                DpapiDeviceIdentityProvider devProvider = new DpapiDeviceIdentityProvider(Path.Combine(tempRoot, "license", "device.dat"));
                string dev1 = devProvider.GetOrCreateDeviceId();
                string dev2 = devProvider.GetOrCreateDeviceId();
                if (string.IsNullOrEmpty(dev1) || dev1 != dev2)
                {
                    Console.WriteLine("  [FAIL] DpapiDeviceIdentityProvider did not persist stable device ID.");
                    return 1;
                }
                Console.WriteLine("  [PASS] DpapiDeviceIdentityProvider_PersistsStableId");

                DpapiLicenseTokenStore tokenStore = new DpapiLicenseTokenStore(Path.Combine(tempRoot, "license", "entitlement.dat"));
                HttpLicenseService licenseService = new HttpLicenseService("https://licensing.pcoptimizer.local", devProvider, tokenStore, logger, 7);
                LicenseEntitlement freeEnt = licenseService.GetCurrentEntitlement();
                if (freeEnt.Edition != "Free" || freeEnt.Status != LicenseStatus.Free)
                {
                    Console.WriteLine("  [FAIL] Default unactivated state should be Free.");
                    return 1;
                }

                tokenStore.SaveEntitlement(new LicenseEntitlement
                {
                    Edition = "Pro",
                    LicenseType = LicenseType.ProYearly,
                    Status = LicenseStatus.Active,
                    ActivatedAtUtc = DateTime.UtcNow.AddDays(-1),
                    LastVerifiedUtc = DateTime.UtcNow.AddDays(-2),
                    OfflineGraceDays = 7,
                    SignedToken = "signed-header.signed-payload"
                });

                LicenseEntitlement proCached = licenseService.GetCurrentEntitlement();
                if (!proCached.IsProActive)
                {
                    Console.WriteLine("  [FAIL] Valid cached Pro token within grace period should remain active.");
                    return 1;
                }

                tokenStore.SaveEntitlement(new LicenseEntitlement
                {
                    Edition = "Pro",
                    LicenseType = LicenseType.ProMonthly,
                    Status = LicenseStatus.Active,
                    ActivatedAtUtc = DateTime.UtcNow.AddDays(-15),
                    LastVerifiedUtc = DateTime.UtcNow.AddDays(-10),
                    OfflineGraceDays = 7,
                    SignedToken = "signed-header.signed-payload"
                });

                LicenseEntitlement graceExpired = licenseService.GetCurrentEntitlement();
                if (graceExpired.IsProActive || graceExpired.Edition != "Free")
                {
                    Console.WriteLine("  [FAIL] Expired offline grace period should revert to Free edition.");
                    return 1;
                }
                Console.WriteLine("  [PASS] HttpLicenseService_HandlesFreeAndOfflineGracePolicy");

                // Phase 2: Isolated JunkCleanerService scan + locked-file handling + clean + HealthCheckService
                string isolatedJunkDir = Path.Combine(tempRoot, "junk-sandbox");
                Directory.CreateDirectory(isolatedJunkDir);
                string fileA = Path.Combine(isolatedJunkDir, "a.tmp");
                string fileB = Path.Combine(isolatedJunkDir, "b.tmp");
                string lockedFile = Path.Combine(isolatedJunkDir, "locked.tmp");
                File.WriteAllBytes(fileA, new byte[1024]);
                File.WriteAllBytes(fileB, new byte[2048]);
                File.WriteAllBytes(lockedFile, new byte[512]);

                JunkCleanerService cleaner = new JunkCleanerService(store, logger, isolatedJunkDir);
                JunkScanReport scan = cleaner.ScanAsync(null, global::System.Threading.CancellationToken.None).Result;
                if (scan.TotalFileCount != 3 || scan.TotalBytes != 3584)
                {
                    Console.WriteLine("  [FAIL] JunkCleanerService scan count/bytes mismatch.");
                    return 1;
                }

                using (FileStream lockStream = new FileStream(lockedFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    CleanupExecutionResult cleanRes = cleaner.CleanAsync(
                        scan.Categories[0].Files,
                        false,
                        null,
                        global::System.Threading.CancellationToken.None).Result;

                    if (cleanRes.DeletedCount != 2 || cleanRes.SkippedCount != 1 || cleanRes.RecoveredBytes != 3072)
                    {
                        Console.WriteLine("  [FAIL] JunkCleanerService cleanup/locked-file result mismatch.");
                        return 1;
                    }
                }
                Console.WriteLine("  [PASS] JunkCleanerService_ScanCleanAndLockedFileHandling");

                HealthCheckService healthSvc = new HealthCheckService(
                    new CpuMonitorService(),
                    new MemoryMonitorService(),
                    new DiskMonitorService(),
                    cleaner,
                    logger);
                HealthCheckReport healthReport = healthSvc.RunHealthCheckAsync(null, global::System.Threading.CancellationToken.None).Result;
                if (healthReport.Score < 0 || healthReport.Score > 100 || healthReport.Findings.Count == 0)
                {
                    Console.WriteLine("  [FAIL] HealthCheckService returned invalid report.");
                    return 1;
                }
                Console.WriteLine("  [PASS] HealthCheckService_ProducesValidScoreAndFindings");

                RamOptimizerService ramSvc = new RamOptimizerService(new MemoryMonitorService(), logger);
                RamSnapshot ramSnap = ramSvc.CaptureRamSnapshot(10);
                if (ramSnap.Memory.TotalPhysicalBytes == 0 || ramSnap.TopProcesses.Count == 0)
                {
                    Console.WriteLine("  [FAIL] RamOptimizerService returned empty snapshot.");
                    return 1;
                }
                Console.WriteLine("  [PASS] RamOptimizerService_CapturesProcessesAndMemory");

                StartupManagerService startupSvc = new StartupManagerService(logger);
                global::System.Collections.Generic.IList<StartupEntryItem> startupItems = startupSvc.GetStartupEntries();
                if (startupItems == null)
                {
                    Console.WriteLine("  [FAIL] StartupManagerService returned null.");
                    return 1;
                }
                Console.WriteLine("  [PASS] StartupManagerService_EnumeratesEntries");

                string diskSandbox = Path.Combine(tempRoot, "disk-sandbox");
                string subFolder = Path.Combine(diskSandbox, "sub");
                Directory.CreateDirectory(subFolder);
                File.WriteAllText(Path.Combine(subFolder, "dup1.txt"), "duplicate-content-12345");
                File.WriteAllText(Path.Combine(subFolder, "dup2.txt"), "duplicate-content-12345");
                File.WriteAllText(Path.Combine(subFolder, "unique.txt"), "unique-content-999");

                DiskAnalyzerService diskSvc = new DiskAnalyzerService(logger);
                DiskAnalysisReport diskRep = diskSvc.AnalyzeFoldersAndLargeFilesAsync(diskSandbox, 10, null, global::System.Threading.CancellationToken.None).Result;
                global::System.Collections.Generic.IList<DuplicateGroupItem> dupGroups = diskSvc.FindDuplicateFilesAsync(diskSandbox, 5, null, global::System.Threading.CancellationToken.None).Result;
                if (diskRep.TopFolders.Count != 1 || dupGroups.Count != 1 || dupGroups[0].FilePaths.Count != 2)
                {
                    Console.WriteLine("  [FAIL] DiskAnalyzerService folder/duplicate analysis mismatch.");
                    return 1;
                }
                Console.WriteLine("  [PASS] DiskAnalyzerService_AnalyzesFoldersAndDetectsSha256Duplicates");

                SystemToolsService toolsSvc = new SystemToolsService(logger);
                if (toolsSvc.GetNetworkAdapters().Count == 0 || toolsSvc.GetInstalledApplications() == null)
                {
                    Console.WriteLine("  [FAIL] SystemToolsService returned invalid inventory.");
                    return 1;
                }
                Console.WriteLine("  [PASS] SystemToolsService_ListsAppsAndNetworkAdapters");

                DpapiAccountSessionStore sessionStore = new DpapiAccountSessionStore(Path.Combine(tempRoot, "license", "session.dat"));
                sessionStore.SaveSession(new AccountSessionState
                {
                    IsSignedIn = true,
                    AccessToken = "test-access",
                    RefreshToken = "test-refresh",
                    RememberMe = true,
                    User = new UserAccountProfile { Id = "u1", FullName = "Test User", Email = "test@example.com", Role = "user" }
                });
                AccountSessionState loadedSess = sessionStore.LoadSession();
                if (!loadedSess.IsSignedIn || loadedSess.User == null || loadedSess.User.Email != "test@example.com")
                {
                    Console.WriteLine("  [FAIL] DpapiAccountSessionStore round-trip failed.");
                    return 1;
                }
                sessionStore.ClearSession();
                if (sessionStore.LoadSession().IsSignedIn)
                {
                    Console.WriteLine("  [FAIL] DpapiAccountSessionStore clear failed.");
                    return 1;
                }
                Console.WriteLine("  [PASS] DpapiAccountSessionStore_RoundTripAndClear");

                Console.WriteLine("Summary: 13 passed, 0 failed.");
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
