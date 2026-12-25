using System;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Services
{
    /// <summary>
    /// Centralized feature entitlement evaluator.
    /// Free Edition features are always available offline without an account.
    /// Pro and Developer Pro entitlements are evaluated from DPAPI-cached signed server state.
    /// </summary>
    public sealed class FeatureEntitlementService : IFeatureEntitlementService
    {
        private readonly ILicenseService _licenseService;
        private readonly IAccountSessionStore _sessionStore;

        public FeatureEntitlementService(ILicenseService licenseService, IAccountSessionStore sessionStore)
        {
            if (licenseService == null) throw new ArgumentNullException("licenseService");
            if (sessionStore == null) throw new ArgumentNullException("sessionStore");

            _licenseService = licenseService;
            _sessionStore = sessionStore;
        }

        public bool IsDeveloperEntitlementActive()
        {
            AccountSessionState session = _sessionStore.LoadSession();
            return session != null &&
                   session.IsSignedIn &&
                   session.User != null &&
                   string.Equals(session.User.Role, "developer", StringComparison.OrdinalIgnoreCase);
        }

        public string GetEffectiveEditionLabel()
        {
            if (IsDeveloperEntitlementActive())
            {
                return "Developer Pro";
            }

            LicenseEntitlement ent = _licenseService.GetCurrentEntitlement();
            return ent != null && ent.IsProActive ? "Pro" : "Free";
        }

        public bool IsFeatureEnabled(FeatureKey feature)
        {
            // Free Edition core features are always available offline
            switch (feature)
            {
                case FeatureKey.Dashboard:
                case FeatureKey.HealthCheck:
                case FeatureKey.BasicJunkCleaner:
                case FeatureKey.RamMonitor:
                case FeatureKey.StartupView:
                case FeatureKey.DiskBasic:
                case FeatureKey.SystemTools:
                    return true;
            }

            if (IsDeveloperEntitlementActive())
            {
                return true;
            }

            LicenseEntitlement ent = _licenseService.GetCurrentEntitlement();
            return ent != null && ent.IsProActive;
        }
    }
}
