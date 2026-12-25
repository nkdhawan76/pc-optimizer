using System;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Memory
{
    public sealed class MemoryMonitorService : IMemoryMonitorService
    {
        public MemoryInfo GetMemoryInfo()
        {
            NativeMemoryApi.MEMORYSTATUSEX raw = NativeMemoryApi.QueryMemoryStatus();
            ulong total = raw.ullTotalPhys;
            ulong available = raw.ullAvailPhys;
            ulong used = total >= available ? total - available : 0;
            double usagePercent = total > 0 ? Math.Round((double)used / total * 100.0, 1) : 0.0;

            return new MemoryInfo
            {
                TotalPhysicalBytes = total,
                AvailablePhysicalBytes = available,
                UsedPhysicalBytes = used,
                UsagePercent = usagePercent,
                TotalPageFileBytes = raw.ullTotalPageFile,
                AvailablePageFileBytes = raw.ullAvailPageFile,
                SampledAtUtc = DateTime.UtcNow
            };
        }
    }
}
