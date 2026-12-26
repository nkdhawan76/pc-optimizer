using System;
using System.IO;
using PCOptimizer.Core.Models;
using PCOptimizer.Core.Services;
using PCOptimizer.Infrastructure.Logging;
using PCOptimizer.Infrastructure.Reports;
using PCOptimizer.Infrastructure.Security;
using PCOptimizer.Infrastructure.Sensors;
using PCOptimizer.Infrastructure.Updates;
using PCOptimizer.SensorService;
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

                if (!TestPipeSecurityAcl()) return 1;
                Console.WriteLine("  [PASS] PipeSecurityFactory_EnforcesStrictAclWithoutCreateNewInstance");

                if (!TestSensorPipeSecurityAndConcurrency(logger)) return 1;
                Console.WriteLine("  [PASS] SensorPipeServer_HandlesUntrustedOversizedMalformedSlowAndConcurrentClients");

                if (!TestSlowProviderAndMeasuredSmart(logger)) return 1;
                Console.WriteLine("  [PASS] SensorPipeServer_SlowProviderTimesOutCleanlyAndSmartIsMeasured");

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

        private static bool TestPipeSecurityAcl()
        {
            global::System.IO.Pipes.PipeSecurity sec = PipeSecurityFactory.CreateStrictPipeSecurity();
            global::System.Security.AccessControl.AuthorizationRuleCollection rules =
                sec.GetAccessRules(true, true, typeof(global::System.Security.Principal.SecurityIdentifier));

            var interactiveSid = new global::System.Security.Principal.SecurityIdentifier(global::System.Security.Principal.WellKnownSidType.InteractiveSid, null);
            var networkSid = new global::System.Security.Principal.SecurityIdentifier(global::System.Security.Principal.WellKnownSidType.NetworkSid, null);
            var anonymousSid = new global::System.Security.Principal.SecurityIdentifier(global::System.Security.Principal.WellKnownSidType.AnonymousSid, null);

            bool sawInteractiveAllow = false;
            bool sawNetworkDeny = false;
            bool sawAnonDeny = false;

            foreach (global::System.IO.Pipes.PipeAccessRule rule in rules)
            {
                if (rule.IdentityReference.Equals(interactiveSid) && rule.AccessControlType == global::System.Security.AccessControl.AccessControlType.Allow)
                {
                    sawInteractiveAllow = true;
                    if ((rule.PipeAccessRights & global::System.IO.Pipes.PipeAccessRights.CreateNewInstance) != 0)
                    {
                        Console.WriteLine("  [FAIL] INTERACTIVE must NOT have CreateNewInstance.");
                        return false;
                    }
                }
                if (rule.IdentityReference.Equals(networkSid) && rule.AccessControlType == global::System.Security.AccessControl.AccessControlType.Deny)
                {
                    sawNetworkDeny = true;
                }
                if (rule.IdentityReference.Equals(anonymousSid) && rule.AccessControlType == global::System.Security.AccessControl.AccessControlType.Deny)
                {
                    sawAnonDeny = true;
                }
            }

            if (!sawInteractiveAllow || !sawNetworkDeny || !sawAnonDeny)
            {
                Console.WriteLine("  [FAIL] Missing expected INTERACTIVE Allow or NETWORK/ANONYMOUS Deny rules.");
                return false;
            }
            return true;
        }

        private static bool TestSensorPipeSecurityAndConcurrency(FileAppLogger logger)
        {
            if (NamedPipeSensorClient.ParseUntrustedJsonObject("{\"__type\":\"System.Diagnostics.Process\",\"ok\":true}") != null)
            {
                Console.WriteLine("  [FAIL] Client accepted __type metadata.");
                return false;
            }

            string pipeName = "PCOptimizer.TestPipe." + Guid.NewGuid().ToString("N");
            StubSnapshotProvider provider = new StubSnapshotProvider();
            using (SensorPipeServer server = new SensorPipeServer(pipeName, provider, PipeSecurityFactory.CreateCurrentUserTestPipeSecurity()))
            {
                server.Start();

                // 1. Default owner validator must reject a pipe owned by a non-SYSTEM/non-Admin user
                NamedPipeSensorClient strictClient = new NamedPipeSensorClient(pipeName, logger, null);
                // Note: if test process itself is not elevated, DefaultVerifyTrustedOwner rejects it.
                bool isAdmin;
                using (var id = global::System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    isAdmin = new global::System.Security.Principal.WindowsPrincipal(id)
                        .IsInRole(global::System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
                if (!isAdmin && strictClient.PingAsync(global::System.Threading.CancellationToken.None).Result)
                {
                    Console.WriteLine("  [FAIL] Strict client accepted non-admin pipe owner.");
                    return false;
                }

                // 2. Valid round-trip with test owner validator
                NamedPipeSensorClient testClient = new NamedPipeSensorClient(pipeName, logger, delegate { return true; });
                HardwareSensorSnapshot snap = testClient.GetSnapshotAsync(global::System.Threading.CancellationToken.None).Result;
                if (snap == null || snap.Devices.Count != 1 || snap.Devices[0].Sensors[0].FormattedValue != "42")
                {
                    Console.WriteLine("  [FAIL] Valid snapshot round-trip failed.");
                    return false;
                }

                // 3. Oversized (>256 bytes) & malformed & unknown commands
                string oversizedResp = SendRawPipeLine(pipeName, new string('A', 300) + "\n");
                if (oversizedResp == null || oversizedResp.IndexOf("INVALID_REQUEST", StringComparison.Ordinal) < 0)
                {
                    Console.WriteLine("  [FAIL] Oversized request was not rejected cleanly.");
                    return false;
                }

                string malformedResp = SendRawPipeLine(pipeName, "{bad json\n");
                if (malformedResp == null || malformedResp.IndexOf("INVALID_REQUEST", StringComparison.Ordinal) < 0)
                {
                    Console.WriteLine("  [FAIL] Malformed JSON was not rejected cleanly.");
                    return false;
                }

                string unknownCmdResp = SendRawPipeLine(pipeName, "{\"cmd\":\"RUN_SHELL\"}\n");
                if (unknownCmdResp == null || unknownCmdResp.IndexOf("INVALID_REQUEST", StringComparison.Ordinal) < 0)
                {
                    Console.WriteLine("  [FAIL] Unknown command was not rejected cleanly.");
                    return false;
                }

                // 4. Slow client stalling in slot 1 while 3 concurrent clients succeed immediately
                using (var slowClient = new global::System.IO.Pipes.NamedPipeClientStream(".", pipeName, global::System.IO.Pipes.PipeDirection.InOut, global::System.IO.Pipes.PipeOptions.Asynchronous, global::System.Security.Principal.TokenImpersonationLevel.Identification))
                {
                    slowClient.Connect(1000);
                    byte[] partial = global::System.Text.Encoding.UTF8.GetBytes("{");
                    slowClient.Write(partial, 0, partial.Length);
                    slowClient.Flush();

                    var t1 = testClient.GetSnapshotAsync(global::System.Threading.CancellationToken.None);
                    var t2 = testClient.GetSnapshotAsync(global::System.Threading.CancellationToken.None);
                    var t3 = testClient.GetSnapshotAsync(global::System.Threading.CancellationToken.None);
                    global::System.Threading.Tasks.Task.WaitAll(t1, t2, t3);
                    if (t1.Result == null || t2.Result == null || t3.Result == null)
                    {
                        Console.WriteLine("  [FAIL] Concurrent clients were blocked by slow client.");
                        return false;
                    }
                }
            }

            return true;
        }

        private static string SendRawPipeLine(string pipeName, string line)
        {
            using (var client = new global::System.IO.Pipes.NamedPipeClientStream(".", pipeName, global::System.IO.Pipes.PipeDirection.InOut, global::System.IO.Pipes.PipeOptions.None, global::System.Security.Principal.TokenImpersonationLevel.Identification))
            {
                client.Connect(1000);
                byte[] bytes = global::System.Text.Encoding.UTF8.GetBytes(line);
                client.Write(bytes, 0, bytes.Length);
                client.Flush();
                using (var reader = new StreamReader(client, global::System.Text.Encoding.UTF8))
                {
                    return reader.ReadLine();
                }
            }
        }

        private sealed class StubSnapshotProvider : ISensorSnapshotProvider
        {
            public SensorServiceCapabilities GetCapabilities()
            {
                return new SensorServiceCapabilities { ServiceRunning = true, PawnIODetected = false, StorageSmartAvailable = true, ServiceVersion = "0.1.0" };
            }

            public HardwareSensorSnapshot GetSnapshot()
            {
                HardwareSensorSnapshot s = new HardwareSensorSnapshot
                {
                    SampledAtUtc = DateTime.UtcNow,
                    FromService = true,
                    PawnIODetected = false,
                    StorageSmartAvailable = true
                };
                HardwareDeviceReading dev = new HardwareDeviceReading { Name = "Test CPU", HardwareType = "Cpu" };
                dev.Sensors.Add(new SensorReading { Name = "CPU Core #1", SensorType = "Load", Value = 42f, FormattedValue = "42" });
                s.Devices.Add(dev);
                return s;
            }

            public void Dispose() { }
        }

        private static bool TestSlowProviderAndMeasuredSmart(FileAppLogger logger)
        {
            if (LibreHardwareSensorProvider.HasMeasuredSmartData(new StorageSmartHealth { DriveName = "EmptyDrive" }))
            {
                Console.WriteLine("  [FAIL] Empty StorageSmartHealth reported measured SMART data.");
                return false;
            }
            if (!LibreHardwareSensorProvider.HasMeasuredSmartData(new StorageSmartHealth { DriveName = "RealDrive", TemperatureCelsius = 31f }))
            {
                Console.WriteLine("  [FAIL] Valid StorageSmartHealth with temperature was not detected.");
                return false;
            }

            string pipeName = "PCOptimizer.SlowPipe." + Guid.NewGuid().ToString("N");
            SlowSnapshotProvider slowProvider = new SlowSnapshotProvider();
            using (SensorPipeServer server = new SensorPipeServer(pipeName, slowProvider, PipeSecurityFactory.CreateCurrentUserTestPipeSecurity()))
            {
                server.Start();
                NamedPipeSensorClient client = new NamedPipeSensorClient(pipeName, logger, delegate { return true; });
                NamedPipeSensorClient pingClient = new NamedPipeSensorClient(pipeName, logger, delegate { return true; });

                var slowTask = client.GetSnapshotAsync(global::System.Threading.CancellationToken.None);
                bool pingOk = pingClient.PingAsync(global::System.Threading.CancellationToken.None).Result;
                HardwareSensorSnapshot snap = slowTask.Result;

                if (!pingOk)
                {
                    Console.WriteLine("  [FAIL] Concurrent PING was blocked by slow provider.");
                    return false;
                }
                if (snap != null || string.IsNullOrEmpty(client.LastError))
                {
                    Console.WriteLine("  [FAIL] Slow provider should have timed out cleanly with LastError set.");
                    return false;
                }
            }
            return true;
        }

        private sealed class SlowSnapshotProvider : ISensorSnapshotProvider
        {
            public SensorServiceCapabilities GetCapabilities()
            {
                return new SensorServiceCapabilities { ServiceRunning = true, PawnIODetected = false, StorageSmartAvailable = false, ServiceVersion = "0.1.0" };
            }

            public HardwareSensorSnapshot GetSnapshot()
            {
                global::System.Threading.Thread.Sleep(3500);
                return new HardwareSensorSnapshot { SampledAtUtc = DateTime.UtcNow, FromService = true };
            }

            public void Dispose() { }
        }
    }
}
