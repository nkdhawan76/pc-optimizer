using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface IRamOptimizerService
    {
        RamSnapshot CaptureRamSnapshot(int maxProcesses);
        Task<RamTrimResult> TrimWorkingSetsAsync(CancellationToken cancellationToken);
    }

    public interface IStartupManagerService
    {
        IList<StartupEntryItem> GetStartupEntries();
        bool SetStartupEntryEnabled(StartupEntryItem entry, bool enabled, out string errorMessage);
    }

    public interface IDiskAnalyzerService
    {
        Task<DiskAnalysisReport> AnalyzeFoldersAndLargeFilesAsync(
            string rootPath,
            long largeFileThresholdBytes,
            IProgress<string> progress,
            CancellationToken cancellationToken);

        Task<IList<DuplicateGroupItem>> FindDuplicateFilesAsync(
            string rootPath,
            long minimumFileSizeBytes,
            IProgress<string> progress,
            CancellationToken cancellationToken);
    }

    public interface ISystemToolsService
    {
        IList<InstalledAppItem> GetInstalledApplications();
        IList<NetworkAdapterItem> GetNetworkAdapters();
        string FlushDnsCache();
    }
}
