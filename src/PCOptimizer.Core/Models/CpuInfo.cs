using System;

namespace PCOptimizer.Core.Models
{
    public sealed class CpuInfo
    {
        public double UsagePercent { get; set; }
        public int LogicalProcessorCount { get; set; }
        public string ProcessorName { get; set; }
        public DateTime SampledAtUtc { get; set; }
    }
}
