using System;
using System.Collections.Generic;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Services
{
    public sealed class DashboardService : IDashboardService
    {
        private readonly ICpuMonitorService _cpuMonitor;
        private readonly IMemoryMonitorService _memoryMonitor;
        private readonly IDiskMonitorService _diskMonitor;
        private readonly ISystemInfoService _systemInfo;
        private readonly ICleanupHistoryStore _cleanupHistory;
        private readonly IAppLogger _logger;

        public DashboardService(
            ICpuMonitorService cpuMonitor,
            IMemoryMonitorService memoryMonitor,
            IDiskMonitorService diskMonitor,
            ISystemInfoService systemInfo,
            ICleanupHistoryStore cleanupHistory,
            IAppLogger logger)
        {
            if (cpuMonitor == null) throw new ArgumentNullException("cpuMonitor");
            if (memoryMonitor == null) throw new ArgumentNullException("memoryMonitor");
            if (diskMonitor == null) throw new ArgumentNullException("diskMonitor");
            if (systemInfo == null) throw new ArgumentNullException("systemInfo");
            if (cleanupHistory == null) throw new ArgumentNullException("cleanupHistory");
            if (logger == null) throw new ArgumentNullException("logger");

            _cpuMonitor = cpuMonitor;
            _memoryMonitor = memoryMonitor;
            _diskMonitor = diskMonitor;
            _systemInfo = systemInfo;
            _cleanupHistory = cleanupHistory;
            _logger = logger;
        }

        public SystemSnapshot CaptureSnapshot()
        {
            CpuInfo cpu = SafeExecute("CPU", delegate { return _cpuMonitor.GetCpuInfo(); }, new CpuInfo());
            MemoryInfo memory = SafeExecute("Memory", delegate { return _memoryMonitor.GetMemoryInfo(); }, new MemoryInfo());
            IList<DiskInfo> disks = SafeExecute("Disk", delegate { return _diskMonitor.GetFixedDisks(); }, new List<DiskInfo>());
            OsArchitectureInfo osInfo = SafeExecute("SystemInfo", delegate { return _systemInfo.GetOsArchitectureInfo(); }, new OsArchitectureInfo());
            CleanupReportSummary cleanup = SafeExecute("CleanupHistory", delegate { return _cleanupHistory.GetLastCleanupSummary(); }, new CleanupReportSummary());

            long totalDiskBytes = 0;
            long totalDiskAvailable = 0;
            long totalDiskUsed = 0;

            for (int i = 0; i < disks.Count; i++)
            {
                totalDiskBytes += disks[i].TotalSizeBytes;
                totalDiskAvailable += disks[i].AvailableFreeSpaceBytes;
                totalDiskUsed += disks[i].UsedSpaceBytes;
            }

            double diskPercent = totalDiskBytes > 0
                ? Math.Round((double)totalDiskUsed / totalDiskBytes * 100.0, 1)
                : 0.0;

            return new SystemSnapshot
            {
                Cpu = cpu,
                Memory = memory,
                Disks = disks,
                TotalDiskBytes = totalDiskBytes,
                TotalDiskAvailableBytes = totalDiskAvailable,
                TotalDiskUsedBytes = totalDiskUsed,
                TotalDiskUsagePercent = diskPercent,
                OsInfo = osInfo,
                LastCleanup = cleanup
            };
        }

        private T SafeExecute<T>(string component, Func<T> action, T fallback)
        {
            try
            {
                return action();
            }
            catch (Exception ex)
            {
                _logger.Error("DashboardService", "Failed to read " + component + " metrics.", ex);
                return fallback;
            }
        }
    }
}
