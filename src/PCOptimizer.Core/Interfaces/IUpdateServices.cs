using System;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface IHashVerifier
    {
        string ComputeSha256(string filePath);
        bool VerifySha256(string filePath, string expectedHexHash);
    }

    public interface ISignatureVerifier
    {
        SignatureVerificationResult VerifyFileSignature(string filePath, string expectedPublisherSubstring);
    }

    public interface IUpdateService
    {
        string CurrentVersion { get; }
        Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken);
        Task<string> DownloadAndVerifyUpdateAsync(
            UpdateReleaseInfo release,
            string destinationDirectory,
            string expectedPublisherSubstring,
            IProgress<int> progress,
            CancellationToken cancellationToken);
    }
}
