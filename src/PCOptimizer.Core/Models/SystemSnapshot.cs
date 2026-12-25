using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    public sealed class SystemSnapshot
    {
        public CpuInfo Cpu { get; set; }
        public MemoryInfo Memory { get; set; }
        public IList<DiskInfo> Disks { get; set; }
        public long TotalDiskBytes { get; set; }
        public long TotalDiskAvailableBytes { get; set; }
        public long TotalDiskUsedBytes { get; set; }
        public double TotalDiskUsagePercent { get; set; }
        public OsArchitectureInfo OsInfo { get; set; }
        public CleanupReportSummary LastCleanup { get; set; }
    }
}
