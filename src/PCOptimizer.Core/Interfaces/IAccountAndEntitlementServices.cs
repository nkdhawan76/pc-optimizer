using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface IAccountSessionStore
    {
        AccountSessionState LoadSession();
        void SaveSession(AccountSessionState session);
        void ClearSession();
    }

    public interface IAccountService
    {
        AccountSessionState GetCurrentSession();
        Task<AccountOperationResult> RegisterAsync(string fullName, string email, string password, string confirmPassword, bool acceptTerms, CancellationToken ct);
        Task<AccountOperationResult> LoginAsync(string email, string password, bool rememberMe, CancellationToken ct);
        Task LogoutAsync(CancellationToken ct);
        Task<string> ForgotPasswordAsync(string email, CancellationToken ct);
        Task<IList<SubscriptionPlanInfo>> GetPlansAsync(CancellationToken ct);
        Task<IList<RegisteredDeviceInfo>> GetDevicesAsync(CancellationToken ct);
        Task<bool> DeactivateDeviceAsync(string activationOrDeviceId, CancellationToken ct);
    }

    public interface IFeatureEntitlementService
    {
        string GetEffectiveEditionLabel();
        bool IsFeatureEnabled(FeatureKey feature);
        bool IsDeveloperEntitlementActive();
    }
}
