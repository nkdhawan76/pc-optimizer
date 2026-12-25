using System;

namespace PCOptimizer.Core.Models
{
    public sealed class UpdateReleaseInfo
    {
        public string Version { get; set; }
        public string TagName { get; set; }
        public string ReleaseNotes { get; set; }
        public string InstallerDownloadUrl { get; set; }
        public string InstallerFileName { get; set; }
        public string ChecksumsDownloadUrl { get; set; }
        public string ExpectedSha256 { get; set; }
        public DateTime PublishedAtUtc { get; set; }
        public bool IsPrerelease { get; set; }
    }

    public sealed class UpdateCheckResult
    {
        public bool IsUpdateAvailable { get; set; }
        public bool IsDowngradeBlocked { get; set; }
        public string CurrentVersion { get; set; }
        public UpdateReleaseInfo LatestRelease { get; set; }
        public string Message { get; set; }
    }

    public sealed class SignatureVerificationResult
    {
        public bool IsValid { get; set; }
        public string SubjectName { get; set; }
        public string IssuerName { get; set; }
        public string Thumbprint { get; set; }
        public string ErrorMessage { get; set; }
    }
}
