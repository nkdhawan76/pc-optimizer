using System;

namespace PCOptimizer.Core.Models
{
    public sealed class MemoryInfo
    {
        public ulong TotalPhysicalBytes { get; set; }
        public ulong AvailablePhysicalBytes { get; set; }
        public ulong UsedPhysicalBytes { get; set; }
        public double UsagePercent { get; set; }
        public ulong TotalPageFileBytes { get; set; }
        public ulong AvailablePageFileBytes { get; set; }
        public DateTime SampledAtUtc { get; set; }
    }
}
