using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Interfaces
{
    public interface ISensorServiceClient
    {
        Task<bool> PingAsync(CancellationToken cancellationToken);
        Task<SensorServiceCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken);
        Task<HardwareSensorSnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
    }
}
