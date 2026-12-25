using System;
using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    // RAM Optimizer
    public sealed class ProcessMemoryItem
    {
        public int ProcessId { get; set; }
        public string ProcessName { get; set; }
        public long WorkingSetBytes { get; set; }
        public long PrivateMemoryBytes { get; set; }
        public bool IsProtectedSystemProcess { get; set; }
    }

    public sealed class RamSnapshot
    {
        public MemoryInfo Memory { get; set; }
        public IList<ProcessMemoryItem> TopProcesses { get; set; }
    }

    public sealed class RamTrimResult
    {
        public int TrimmedProcessCount { get; set; }
        public ulong MemoryBeforeAvailableBytes { get; set; }
        public ulong MemoryAfterAvailableBytes { get; set; }
        public string SummaryMessage { get; set; }
    }

    // Startup Manager
    public sealed class StartupEntryItem
    {
        public string Name { get; set; }
        public string Command { get; set; }
        public string ExecutablePath { get; set; }
        public string Publisher { get; set; }
        public string SourceLocation { get; set; }
        public string RegistrySubKey { get; set; }
        public bool IsRegistry64 { get; set; }
        public bool IsUserScope { get; set; }
        public bool IsEnabled { get; set; }
        public bool IsSystemOrSecurity { get; set; }
    }

    // Disk Analyzer
    public sealed class FolderSizeItem
    {
        public string FolderPath { get; set; }
        public long SizeBytes { get; set; }
        public int FileCount { get; set; }
    }

    public sealed class LargeFileItem
    {
        public string FullPath { get; set; }
        public long SizeBytes { get; set; }
        public DateTime LastModifiedUtc { get; set; }
    }

    public sealed class DuplicateGroupItem
    {
        public string Sha256Hash { get; set; }
        public long FileSizeBytes { get; set; }
        public IList<string> FilePaths { get; set; }
    }

    public sealed class DiskAnalysisReport
    {
        public string TargetRoot { get; set; }
        public IList<FolderSizeItem> TopFolders { get; set; }
        public IList<LargeFileItem> LargeFiles { get; set; }
        public IList<DuplicateGroupItem> DuplicateGroups { get; set; }
        public bool WasCancelled { get; set; }
    }

    // System Tools
    public sealed class InstalledAppItem
    {
        public string DisplayName { get; set; }
        public string Publisher { get; set; }
        public string Version { get; set; }
        public string InstallDate { get; set; }
        public string UninstallString { get; set; }
    }

    public sealed class NetworkAdapterItem
    {
        public string Name { get; set; }
        public string AdapterType { get; set; }
        public string Status { get; set; }
        public string SpeedLabel { get; set; }
        public string IpAddresses { get; set; }
        public string DnsServers { get; set; }
    }
}
