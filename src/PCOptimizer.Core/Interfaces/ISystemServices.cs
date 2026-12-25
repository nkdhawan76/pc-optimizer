using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface ICpuMonitorService
    {
        CpuInfo GetCpuInfo();
    }

    public interface IMemoryMonitorService
    {
        MemoryInfo GetMemoryInfo();
    }

    public interface IDiskMonitorService
    {
        System.Collections.Generic.IList<DiskInfo> GetFixedDisks();
    }

    public interface ISystemInfoService
    {
        OsArchitectureInfo GetOsArchitectureInfo();
    }

    public interface ICleanupHistoryStore
    {
        CleanupReportSummary GetLastCleanupSummary();
        void SaveLastCleanupSummary(CleanupReportSummary summary);
    }

    public interface IDashboardService
    {
        SystemSnapshot CaptureSnapshot();
    }
}
