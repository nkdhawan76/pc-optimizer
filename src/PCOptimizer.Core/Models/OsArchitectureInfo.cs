using System;

namespace PCOptimizer.Core.Models
{
    public sealed class OsArchitectureInfo
    {
        public string WindowsProductName { get; set; }
        public string WindowsVersion { get; set; }
        public string BuildNumber { get; set; }
        public string DisplayVersion { get; set; }
        public bool Is64BitOperatingSystem { get; set; }
        public bool Is64BitProcess { get; set; }
        public string OsArchitectureLabel { get; set; }
        public string ProcessArchitectureLabel { get; set; }
        public string MachineName { get; set; }
        public TimeSpan SystemUptime { get; set; }
        public string FormFactor { get; set; }
        public bool HasBattery { get; set; }
        public string BatterySummary { get; set; }
        public string GpuName { get; set; }
    }
}
