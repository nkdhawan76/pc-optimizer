namespace PCOptimizer.Core.Models
{
    public sealed class DiskInfo
    {
        public string Name { get; set; }
        public string VolumeLabel { get; set; }
        public string DriveFormat { get; set; }
        public long TotalSizeBytes { get; set; }
        public long AvailableFreeSpaceBytes { get; set; }
        public long UsedSpaceBytes { get; set; }
        public double UsagePercent { get; set; }
    }
}
