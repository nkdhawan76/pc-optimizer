using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface IDeviceIdentityProvider
    {
        string GetOrCreateDeviceId();
        string GetDeviceName();
        void ResetDeviceId();
    }

    public interface ILicenseTokenStore
    {
        LicenseEntitlement LoadEntitlement();
        void SaveEntitlement(LicenseEntitlement entitlement);
        void ClearEntitlement();
    }

    public interface ILicenseService
    {
        LicenseEntitlement GetCurrentEntitlement();
        Task<LicenseOperationResult> ActivateAsync(string licenseKey, CancellationToken cancellationToken);
        Task<LicenseOperationResult> ValidateAsync(CancellationToken cancellationToken);
        Task<LicenseOperationResult> DeactivateAsync(CancellationToken cancellationToken);
        Task<LicenseOperationResult> RestoreAsync(string licenseKey, CancellationToken cancellationToken);
    }
}
