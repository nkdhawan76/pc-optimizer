using System;
using System.Threading;
using PCOptimizer.Core.Models;
using PCOptimizer.Infrastructure.Sensors;

namespace PipeProbe
{
    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("=== PC Optimizer PipeProbe (Standard User Read-Only Client) ===");
            Console.WriteLine("Pipe: \\\\.\\pipe\\" + NamedPipeSensorClient.DefaultPipeName);
            Console.WriteLine();

            NamedPipeSensorClient client = new NamedPipeSensorClient(null);
            CancellationToken ct = CancellationToken.None;

            bool pingOk = client.PingAsync(ct).Result;
            Console.WriteLine("PING: " + (pingOk ? "OK" : "UNAVAILABLE (" + (client.LastError ?? "unknown") + ")"));

            SensorServiceCapabilities caps = client.GetCapabilitiesAsync(ct).Result;
            Console.WriteLine(string.Format(
                "GET_CAPABILITIES: ServiceRunning={0}, PawnIODetected={1}, StorageSmartAvailable={2}, Version={3}{4}",
                caps.ServiceRunning,
                caps.PawnIODetected,
                caps.StorageSmartAvailable,
                string.IsNullOrEmpty(caps.ServiceVersion) ? "N/A" : caps.ServiceVersion,
                caps.ServiceRunning ? string.Empty : " (" + (client.LastError ?? "unknown") + ")"));

            HardwareSensorSnapshot snap = client.GetSnapshotAsync(ct).Result;
            if (snap == null)
            {
                Console.WriteLine("GET_SNAPSHOT: N/A (" + (client.LastError ?? "no snapshot returned") + ")");
                return pingOk ? 1 : 0;
            }

            Console.WriteLine(string.Format(
                "GET_SNAPSHOT: SampledAtUtc={0:o}, Devices={1}",
                snap.SampledAtUtc,
                snap.Devices.Count));

            for (int i = 0; i < snap.Devices.Count; i++)
            {
                HardwareDeviceReading dev = snap.Devices[i];
                Console.WriteLine(string.Format("  [{0}] {1}", dev.HardwareType, dev.Name));
                for (int j = 0; j < dev.Sensors.Count; j++)
                {
                    SensorReading s = dev.Sensors[j];
                    Console.WriteLine(string.Format(
                        "    - {0} [{1}]: {2}",
                        s.Name,
                        s.SensorType,
                        string.IsNullOrEmpty(s.FormattedValue) ? "N/A" : s.FormattedValue));
                }

                if (dev.SmartHealth != null)
                {
                    StorageSmartHealth sm = dev.SmartHealth;
                    Console.WriteLine(string.Format(
                        "    [SMART] Temp={0} C, Life={1}%, PowerOnHours={2}, ID5={3}, ID187={4}, ID197={5}, ID198={6}, Warning={7}",
                        sm.TemperatureCelsius.HasValue ? sm.TemperatureCelsius.Value.ToString("0.#") : "N/A",
                        sm.RemainingLifePercent.HasValue ? sm.RemainingLifePercent.Value.ToString("0.#") : "N/A",
                        sm.PowerOnHours.HasValue ? sm.PowerOnHours.Value.ToString() : "N/A",
                        sm.ReallocatedSectorsCount.HasValue ? sm.ReallocatedSectorsCount.Value.ToString() : "N/A",
                        sm.ReportedUncorrectableErrors.HasValue ? sm.ReportedUncorrectableErrors.Value.ToString() : "N/A",
                        sm.CurrentPendingSectorCount.HasValue ? sm.CurrentPendingSectorCount.Value.ToString() : "N/A",
                        sm.OfflineUncorrectableCount.HasValue ? sm.OfflineUncorrectableCount.Value.ToString() : "N/A",
                        sm.HasWarning ? ("YES - " + sm.WarningReason) : "None"));
                }
            }

            return 0;
        }
    }
}
