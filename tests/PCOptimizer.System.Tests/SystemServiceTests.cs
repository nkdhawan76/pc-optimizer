using System;
using System.Collections.Generic;
using PCOptimizer.Core.Models;
using PCOptimizer.System.Memory;
using PCOptimizer.System.Processes;
using PCOptimizer.System.Storage;
using PCOptimizer.System.Windows;

namespace PCOptimizer.System.Tests
{
    internal static class Assert
    {
        public static void IsTrue(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Assertion failed: " + message);
        }
    }

    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("Running PCOptimizer.System.Tests (Arch={0})...", Environment.Is64BitProcess ? "x64" : "x86");
            int passed = 0;
            int failed = 0;

            RunTest("MemoryMonitorService_ReturnsValidPhysicalMemory", delegate
            {
                MemoryMonitorService svc = new MemoryMonitorService();
                MemoryInfo info = svc.GetMemoryInfo();
                Assert.IsTrue(info.TotalPhysicalBytes > 0, "TotalPhysicalBytes > 0");
                Assert.IsTrue(info.AvailablePhysicalBytes <= info.TotalPhysicalBytes, "Available <= Total");
                Assert.IsTrue(info.UsagePercent >= 0.0 && info.UsagePercent <= 100.0, "UsagePercent in [0, 100]");
            }, ref passed, ref failed);

            RunTest("CpuMonitorService_ReturnsValidCpuUsage", delegate
            {
                CpuMonitorService svc = new CpuMonitorService();
                CpuInfo info = svc.GetCpuInfo();
                Assert.IsTrue(info.LogicalProcessorCount >= 1, "LogicalProcessorCount >= 1");
                Assert.IsTrue(info.UsagePercent >= 0.0 && info.UsagePercent <= 100.0, "CPU UsagePercent in [0, 100]");
                Assert.IsTrue(!string.IsNullOrEmpty(info.ProcessorName), "ProcessorName non-empty");
            }, ref passed, ref failed);

            RunTest("DiskMonitorService_ReturnsFixedDrives", delegate
            {
                DiskMonitorService svc = new DiskMonitorService();
                IList<DiskInfo> disks = svc.GetFixedDisks();
                Assert.IsTrue(disks.Count >= 1, "At least one fixed drive detected");
                Assert.IsTrue(disks[0].TotalSizeBytes > 0, "Drive total size > 0");
            }, ref passed, ref failed);

            RunTest("SystemInfoService_DetectsWindowsAndArchitecture", delegate
            {
                SystemInfoService svc = new SystemInfoService();
                OsArchitectureInfo info = svc.GetOsArchitectureInfo();
                Assert.IsTrue(!string.IsNullOrEmpty(info.WindowsProductName), "WindowsProductName non-empty");
                Assert.IsTrue(!string.IsNullOrEmpty(info.BuildNumber), "BuildNumber non-empty");
                Assert.IsTrue(info.SystemUptime.TotalSeconds >= 0, "SystemUptime >= 0");
                Assert.IsTrue(info.Is64BitProcess == Environment.Is64BitProcess, "Process bitness matches");
            }, ref passed, ref failed);

            Console.WriteLine("Summary: {0} passed, {1} failed.", passed, failed);
            return failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action test, ref int passed, ref int failed)
        {
            try
            {
                test();
                Console.WriteLine("  [PASS] " + name);
                passed++;
            }
            catch (Exception ex)
            {
                Console.WriteLine("  [FAIL] " + name + " -> " + ex.Message);
                failed++;
            }
        }
    }
}
