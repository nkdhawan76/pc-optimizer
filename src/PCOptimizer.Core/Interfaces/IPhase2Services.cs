using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface IJunkCleanerService
    {
        Task<JunkScanReport> ScanAsync(IProgress<string> progress, CancellationToken cancellationToken);
        Task<CleanupExecutionResult> CleanAsync(
            IList<JunkFileCandidate> approvedFiles,
            bool emptyRecycleBin,
            IProgress<int> progress,
            CancellationToken cancellationToken);
    }

    public interface IHealthCheckService
    {
        Task<HealthCheckReport> RunHealthCheckAsync(IProgress<string> progress, CancellationToken cancellationToken);
    }
}
