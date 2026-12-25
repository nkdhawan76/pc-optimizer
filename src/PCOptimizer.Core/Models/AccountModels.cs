using System;
using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    public enum FeatureKey
    {
        Dashboard,
        HealthCheck,
        BasicJunkCleaner,
        AdvancedJunkCleaner,
        RamMonitor,
        RamTrim,
        StartupView,
        StartupManage,
        DiskBasic,
        DiskDuplicates,
        SystemTools
    }

    public sealed class UserAccountProfile
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string Status { get; set; }
        public bool EmailVerified { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string ActivePlanCode { get; set; }
    }

    public sealed class AccountSessionState
    {
        public bool IsSignedIn { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public bool RememberMe { get; set; }
        public UserAccountProfile User { get; set; }
    }

    public sealed class AccountOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public AccountSessionState Session { get; set; }
    }

    public sealed class SubscriptionPlanInfo
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string LicenseType { get; set; }
        public double PriceUsd { get; set; }
        public double PriceInr { get; set; }
        public int? DurationDays { get; set; }
        public int MaxDevices { get; set; }
        public IList<string> IncludedFeatures { get; set; }
    }

    public sealed class RegisteredDeviceInfo
    {
        public string ActivationId { get; set; }
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string LicenseType { get; set; }
        public DateTime ActivatedAtUtc { get; set; }
        public DateTime LastSeenAtUtc { get; set; }
    }
}
