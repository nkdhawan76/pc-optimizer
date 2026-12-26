using System;
using System.Collections.Generic;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;
using PCOptimizer.Core.Services;

namespace PCOptimizer.Core.Tests
{
    [TestFixture]
    public sealed class CoreServiceTests
    {
        [TestMethod]
        public void ByteFormatter_FormatsExpectedUnits()
        {
            Assert.AreEqual("0 B", ByteFormatter.FormatBytes(0L), "Zero bytes");
            Assert.AreEqual("0 B", ByteFormatter.FormatBytes(-5L), "Negative bytes");
            Assert.AreEqual("512 B", ByteFormatter.FormatBytes(512L), "Bytes");
            Assert.AreEqual("1 KB", ByteFormatter.FormatBytes(1024L), "Kilobyte");
            Assert.AreEqual("1.5 GB", ByteFormatter.FormatBytes(1610612736L), "Gigabytes");
        }

        [TestMethod]
        public void ByteFormatter_FormatsUptime()
        {
            Assert.AreEqual("5m 10s", ByteFormatter.FormatUptime(new TimeSpan(0, 5, 10)), "Minutes");
            Assert.AreEqual("2h 15m 30s", ByteFormatter.FormatUptime(new TimeSpan(2, 15, 30)), "Hours");
            Assert.AreEqual("3d 4h 20m", ByteFormatter.FormatUptime(new TimeSpan(3, 4, 20, 0)), "Days");
        }

        [TestMethod]
        public void SemanticVersionComparer_ComparesUpgradesAndDowngrades()
        {
            Assert.IsTrue(SemanticVersionComparer.Compare("v0.2.0", "0.1.0") > 0, "0.2.0 > 0.1.0");
            Assert.IsTrue(SemanticVersionComparer.Compare("0.1.0", "v0.2.0") < 0, "0.1.0 < 0.2.0");
            Assert.AreEqual(0, SemanticVersionComparer.Compare("v1.0.0", "1.0.0.0"), "v1.0.0 == 1.0.0.0");
        }

        [TestMethod]
        public void ProtectedPathGuard_ProtectsUserAndSystemPaths()
        {
            string docsFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "report.docx");
            string sysFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "kernel32.dll");
            string browserCreds = @"C:\Users\Test\AppData\Local\Google\Chrome\User Data\Default\Login Data";
            string safeTemp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pcopt_test_123.tmp");

            Assert.IsTrue(ProtectedPathGuard.IsProtectedPath(docsFile), "Documents must be protected");
            Assert.IsTrue(ProtectedPathGuard.IsProtectedPath(sysFile), "System32 must be protected");
            Assert.IsTrue(ProtectedPathGuard.IsProtectedPath(browserCreds), "Browser Login Data must be protected");
            Assert.IsTrue(!ProtectedPathGuard.IsProtectedPath(safeTemp), "Temp file should be allowed");
        }

        [TestMethod]
        public void DashboardService_AggregatesDiskTotalsAndHandlesProviderFailure()
        {
            DashboardService service = new DashboardService(
                new FailingCpuMonitor(),
                new StubMemoryMonitor(),
                new StubDiskMonitor(),
                new StubSystemInfo(),
                new StubCleanupStore(),
                new NullLogger());

            SystemSnapshot snapshot = service.CaptureSnapshot();
            Assert.IsNotNull(snapshot, "Snapshot");
            Assert.AreEqual(0.0, snapshot.Cpu.UsagePercent, "CPU fallback on error");
            Assert.AreEqual(50.0, snapshot.Memory.UsagePercent, "Memory usage");
            Assert.AreEqual(300L, snapshot.TotalDiskBytes, "Total disk bytes");
            Assert.AreEqual(150L, snapshot.TotalDiskAvailableBytes, "Available disk bytes");
            Assert.AreEqual(50.0, snapshot.TotalDiskUsagePercent, "Disk usage percent");
        }

        private sealed class FailingCpuMonitor : ICpuMonitorService
        {
            public CpuInfo GetCpuInfo() { throw new InvalidOperationException("Simulated CPU read failure"); }
        }

        private sealed class StubMemoryMonitor : IMemoryMonitorService
        {
            public MemoryInfo GetMemoryInfo()
            {
                return new MemoryInfo { TotalPhysicalBytes = 2000, AvailablePhysicalBytes = 1000, UsedPhysicalBytes = 1000, UsagePercent = 50.0 };
            }
        }

        private sealed class StubDiskMonitor : IDiskMonitorService
        {
            public IList<DiskInfo> GetFixedDisks()
            {
                return new List<DiskInfo>
                {
                    new DiskInfo { Name = "C:\\", TotalSizeBytes = 100, AvailableFreeSpaceBytes = 50, UsedSpaceBytes = 50, UsagePercent = 50.0 },
                    new DiskInfo { Name = "D:\\", TotalSizeBytes = 200, AvailableFreeSpaceBytes = 100, UsedSpaceBytes = 100, UsagePercent = 50.0 }
                };
            }
        }

        private sealed class StubSystemInfo : ISystemInfoService
        {
            public OsArchitectureInfo GetOsArchitectureInfo() { return new OsArchitectureInfo { MachineName = "TEST-PC" }; }
        }

        private sealed class StubCleanupStore : ICleanupHistoryStore
        {
            public CleanupReportSummary GetLastCleanupSummary() { return new CleanupReportSummary { HasRun = false }; }
            public void SaveLastCleanupSummary(CleanupReportSummary summary) { }
        }

        private sealed class NullLogger : IAppLogger
        {
            public string LogDirectory { get { return string.Empty; } }
            public void Log(LogLevel level, string category, string message) { }
            public void Info(string category, string message) { }
            public void Warning(string category, string message) { }
            public void Error(string category, string message, Exception exception) { }
        }

        [TestMethod]
        public void SensorValueSanitizer_MasksZeroPowerTempAndPackedSmartValues()
        {
            Assert.AreEqual("N/A", SensorValueSanitizer.FormatSensorValue("Power", 0f, true), "Zero power without access -> N/A");
            Assert.AreEqual("N/A", SensorValueSanitizer.FormatSensorValue("Temperature", 0f, true), "Zero temp without access -> N/A");
            Assert.AreEqual("0", SensorValueSanitizer.FormatSensorValue("Load", 0f, true), "Zero load is valid");
            Assert.AreEqual("31", SensorValueSanitizer.FormatSensorValue("Temperature", 31f, true), "Nonzero temp preserved");
            Assert.AreEqual("N/A", SensorValueSanitizer.FormatSensorValue("Clock", null, false), "Null clock -> N/A");

            Assert.AreEqual(null, SensorValueSanitizer.SanitizeSmartReportLine("Serial Number: ABC123"), "Serial line redacted");
            string packed188 = SensorValueSanitizer.SanitizeSmartReportLine("  188, Command Timeout, 4.295033E+09, 0");
            Assert.IsTrue(packed188.Contains("(packed raw hidden)"), "ID 188 packed value masked");
            string packed190 = SensorValueSanitizer.SanitizeSmartReportLine("  190, Airflow Temperature, 4.542956E+08, 0");
            Assert.IsTrue(packed190.Contains("(packed raw hidden)"), "ID 190 packed value masked");
            string packed194 = SensorValueSanitizer.SanitizeSmartReportLine("  194, Temperature, 4.724464E+10, 0");
            Assert.IsTrue(packed194.Contains("(packed raw hidden)"), "ID 194 packed value masked");
            string normal5 = SensorValueSanitizer.SanitizeSmartReportLine("    5, Reallocated Sectors Count, 0, 0");
            Assert.IsTrue(normal5.Contains("Reallocated Sectors Count") && !normal5.Contains("packed raw hidden"), "ID 5 preserved");
        }
    }

    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("Running PCOptimizer.Core.Tests...");
            return TestRunner.RunAssembly(typeof(Program).Assembly);
        }
    }
}
