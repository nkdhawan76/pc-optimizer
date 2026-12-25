using System;

namespace PCOptimizer.Core.Models
{
    public sealed class CleanupReportSummary
    {
        public bool HasRun { get; set; }
        public DateTime? LastCleanupUtc { get; set; }
        public long RecoveredBytes { get; set; }
        public int DeletedFilesCount { get; set; }
        public int SkippedFilesCount { get; set; }
    }
}
