using System;
using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    public enum JunkCategoryKind
    {
        UserTemp,
        WindowsTemp,
        ThumbnailCache,
        DirectXShaderCache,
        BrowserCache,
        CrashDumps,
        RecycleBin
    }

    public sealed class JunkFileCandidate
    {
        public string FullPath { get; set; }
        public long SizeBytes { get; set; }
        public JunkCategoryKind Category { get; set; }
        public DateTime LastModifiedUtc { get; set; }
    }

    public sealed class JunkCategoryResult
    {
        public JunkCategoryKind Category { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public bool IsSelectedByDefault { get; set; }
        public bool RequiresElevation { get; set; }
        public IList<JunkFileCandidate> Files { get; set; }
        public long TotalBytes { get; set; }
        public int FileCount { get; set; }
    }

    public sealed class JunkScanReport
    {
        public DateTime ScannedAtUtc { get; set; }
        public IList<JunkCategoryResult> Categories { get; set; }
        public long TotalBytes { get; set; }
        public int TotalFileCount { get; set; }
        public bool WasCancelled { get; set; }
    }

    public sealed class CleanupFailureItem
    {
        public string Path { get; set; }
        public string Reason { get; set; }
    }

    public sealed class CleanupExecutionResult
    {
        public DateTime ExecutedAtUtc { get; set; }
        public int DeletedCount { get; set; }
        public int SkippedCount { get; set; }
        public long RecoveredBytes { get; set; }
        public IList<CleanupFailureItem> FailedItems { get; set; }
        public bool WasCancelled { get; set; }
    }
}
