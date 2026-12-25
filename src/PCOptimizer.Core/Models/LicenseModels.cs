using System;

namespace PCOptimizer.Core.Models
{
    public enum LicenseType
    {
        Free = 0,
        ProMonthly = 1,
        ProYearly = 2,
        ProLifetime = 3
    }

    public enum LicenseStatus
    {
        Free = 0,
        Active = 1,
        OfflineGrace = 2,
        Expired = 3,
        Revoked = 4
    }

    public sealed class LicenseEntitlement
    {
        public string Edition { get; set; }
        public LicenseType LicenseType { get; set; }
        public LicenseStatus Status { get; set; }
        public DateTime? ActivatedAtUtc { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public DateTime? LastVerifiedUtc { get; set; }
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string ActivationId { get; set; }
        public string SignedToken { get; set; }
        public int OfflineGraceDays { get; set; }
        public string Message { get; set; }

        public bool IsProActive
        {
            get { return Status == LicenseStatus.Active || Status == LicenseStatus.OfflineGrace; }
        }
    }

    public sealed class LicenseOperationResult
    {
        public bool Success { get; set; }
        public LicenseEntitlement Entitlement { get; set; }
        public string Message { get; set; }
    }
}
