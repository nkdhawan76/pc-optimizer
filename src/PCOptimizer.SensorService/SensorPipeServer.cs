using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using PCOptimizer.Core.Models;

namespace PCOptimizer.SensorService
{
    public interface ISensorSnapshotProvider : IDisposable
    {
        SensorServiceCapabilities GetCapabilities();
        HardwareSensorSnapshot GetSnapshot();
    }

    /// <summary>
    /// Bounded-concurrency, deadline-enforced async named-pipe server for fixed read-only sensor commands.
    /// </summary>
    public sealed class SensorPipeServer : IDisposable
    {
        public const string DefaultPipeName = "PCOptimizer.SensorService.v1";
        public const int MaxInstances = 4;
        public const int MaxRequestBytes = 256;
        public const int ConnectionDeadlineMs = 3000;

        private readonly string _pipeName;
        private readonly ISensorSnapshotProvider _provider;
        private readonly PipeSecurity _pipeSecurity;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly List<Task> _workers = new List<Task>();
        private bool _started;

        public SensorPipeServer(ISensorSnapshotProvider provider)
            : this(DefaultPipeName, provider, PipeSecurityFactory.CreateStrictPipeSecurity())
        {
        }

        public SensorPipeServer(string pipeName, ISensorSnapshotProvider provider, PipeSecurity pipeSecurity)
        {
            if (provider == null) throw new ArgumentNullException("provider");
            if (pipeSecurity == null) throw new ArgumentNullException("pipeSecurity");
            _pipeName = string.IsNullOrWhiteSpace(pipeName) ? DefaultPipeName : pipeName;
            _provider = provider;
            _pipeSecurity = pipeSecurity;
        }

        public void Start()
        {
            if (_started) return;
            _started = true;

            // Create the first instance synchronously with FILE_FLAG_FIRST_PIPE_INSTANCE
            // so pipe name squatting fails immediately at startup.
            NamedPipeServerStream firstPipe = NativeNamedPipeFactory.CreateServerInstance(
                _pipeName,
                MaxInstances,
                true,
                _pipeSecurity);

            _workers.Add(Task.Run(delegate { return RunInstanceLoopAsync(firstPipe, _cts.Token); }));

            for (int i = 1; i < MaxInstances; i++)
            {
                NamedPipeServerStream extraPipe = NativeNamedPipeFactory.CreateServerInstance(
                    _pipeName,
                    MaxInstances,
                    false,
                    _pipeSecurity);
                _workers.Add(Task.Run(delegate { return RunInstanceLoopAsync(extraPipe, _cts.Token); }));
            }
        }

        private async Task RunInstanceLoopAsync(NamedPipeServerStream pipe, CancellationToken stopToken)
        {
            using (pipe)
            {
                while (!stopToken.IsCancellationRequested)
                {
                    try
                    {
                        await WaitForConnectionAsync(pipe, stopToken).ConfigureAwait(false);
                        await HandleConnectionWithDeadlineAsync(pipe, stopToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        ServiceEventLogger.LogError("Named pipe instance loop error.", ex);
                    }
                    finally
                    {
                        try
                        {
                            if (pipe.IsConnected)
                            {
                                pipe.Disconnect();
                            }
                        }
                        catch
                        {
                            // Ignore disconnect race.
                        }
                    }
                }
            }
        }

        private static Task WaitForConnectionAsync(NamedPipeServerStream pipe, CancellationToken ct)
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
            CancellationTokenRegistration reg = ct.Register(delegate
            {
                tcs.TrySetCanceled();
            });

            try
            {
                IAsyncResult iar = pipe.BeginWaitForConnection(delegate(IAsyncResult ar)
                {
                    try
                    {
                        pipe.EndWaitForConnection(ar);
                        tcs.TrySetResult(true);
                    }
                    catch (Exception ex)
                    {
                        tcs.TrySetException(ex);
                    }
                    finally
                    {
                        reg.Dispose();
                    }
                }, null);

                if (iar.CompletedSynchronously)
                {
                    // Callback still fires, nothing extra needed.
                }
            }
            catch (Exception ex)
            {
                reg.Dispose();
                tcs.TrySetException(ex);
            }

            return tcs.Task;
        }

        private async Task HandleConnectionWithDeadlineAsync(NamedPipeServerStream pipe, CancellationToken stopToken)
        {
            using (CancellationTokenSource deadlineCts = CancellationTokenSource.CreateLinkedTokenSource(stopToken))
            {
                deadlineCts.CancelAfter(ConnectionDeadlineMs);
                string responseJson;

                try
                {
                    string requestLine = await ReadBoundedLineAsync(pipe, MaxRequestBytes, deadlineCts.Token).ConfigureAwait(false);
                    Task<string> workTask = Task.Run(delegate { return ProcessRequest(requestLine); }, deadlineCts.Token);
                    Task timeoutTask = Task.Delay(ConnectionDeadlineMs, deadlineCts.Token);
                    Task completed = await Task.WhenAny(workTask, timeoutTask).ConfigureAwait(false);
                    if (completed != workTask)
                    {
                        ServiceEventLogger.LogWarning("Sensor pipe request exceeded 3000 ms deadline.");
                        responseJson = "{\"ok\":false,\"error\":\"TIMEOUT\"}\n";
                    }
                    else
                    {
                        responseJson = await workTask.ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    ServiceEventLogger.LogWarning("Sensor pipe client timed out before completing request.");
                    responseJson = "{\"ok\":false,\"error\":\"TIMEOUT\"}\n";
                }
                catch (Exception ex)
                {
                    ServiceEventLogger.LogWarning("Rejected invalid sensor pipe request: " + ex.Message);
                    responseJson = "{\"ok\":false,\"error\":\"INVALID_REQUEST\"}\n";
                }

                try
                {
                    byte[] respBytes = Encoding.UTF8.GetBytes(responseJson);
                    await pipe.WriteAsync(respBytes, 0, respBytes.Length, deadlineCts.Token).ConfigureAwait(false);
                    await pipe.FlushAsync(deadlineCts.Token).ConfigureAwait(false);
                    if (pipe.IsConnected)
                    {
                        pipe.WaitForPipeDrain();
                    }
                }
                catch
                {
                    // Client disconnected or deadline expired.
                }
            }
        }

        private static async Task<string> ReadBoundedLineAsync(Stream stream, int maxBytes, CancellationToken ct)
        {
            byte[] buffer = new byte[maxBytes + 1];
            int total = 0;
            byte[] single = new byte[1];

            while (total <= maxBytes)
            {
                int read = await stream.ReadAsync(single, 0, 1, ct).ConfigureAwait(false);
                if (read <= 0)
                {
                    break;
                }

                if (single[0] == (byte)'\n')
                {
                    return Encoding.UTF8.GetString(buffer, 0, total);
                }

                if (total == maxBytes)
                {
                    throw new InvalidDataException("Request exceeds maximum size.");
                }

                buffer[total++] = single[0];
            }

            return Encoding.UTF8.GetString(buffer, 0, total);
        }

        private string ProcessRequest(string requestLine)
        {
            if (string.IsNullOrWhiteSpace(requestLine))
            {
                return "{\"ok\":false,\"error\":\"INVALID_REQUEST\"}\n";
            }

            Dictionary<string, object> req;
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = MaxRequestBytes;
                serializer.RecursionLimit = 4;
                req = serializer.DeserializeObject(requestLine.Trim()) as Dictionary<string, object>;
            }
            catch
            {
                return "{\"ok\":false,\"error\":\"INVALID_REQUEST\"}\n";
            }

            if (req == null || !req.ContainsKey("cmd"))
            {
                return "{\"ok\":false,\"error\":\"INVALID_REQUEST\"}\n";
            }

            string cmd = req["cmd"] as string;
            if (string.Equals(cmd, "PING", StringComparison.Ordinal))
            {
                return "{\"ok\":true,\"serviceVersion\":\"0.1.0\"}\n";
            }

            if (string.Equals(cmd, "GET_CAPABILITIES", StringComparison.Ordinal))
            {
                SensorServiceCapabilities caps = _provider.GetCapabilities();
                JavaScriptSerializer ser = new JavaScriptSerializer();
                return ser.Serialize(new
                {
                    ok = true,
                    pawnIODetected = caps != null && caps.PawnIODetected,
                    storageSmartAvailable = caps != null && caps.StorageSmartAvailable,
                    serviceVersion = caps != null && caps.ServiceVersion != null ? caps.ServiceVersion : "0.1.0"
                }) + "\n";
            }

            if (string.Equals(cmd, "GET_SNAPSHOT", StringComparison.Ordinal))
            {
                HardwareSensorSnapshot snap = _provider.GetSnapshot();
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = 262144;
                return ser.Serialize(new
                {
                    ok = true,
                    sampledAtUtc = snap.SampledAtUtc.ToString("o"),
                    pawnIODetected = snap.PawnIODetected,
                    storageSmartAvailable = snap.StorageSmartAvailable,
                    devices = ConvertDevices(snap.Devices)
                }) + "\n";
            }

            return "{\"ok\":false,\"error\":\"INVALID_REQUEST\"}\n";
        }

        private static List<object> ConvertDevices(List<HardwareDeviceReading> devices)
        {
            List<object> list = new List<object>();
            if (devices == null) return list;

            for (int i = 0; i < devices.Count; i++)
            {
                HardwareDeviceReading d = devices[i];
                List<object> sensors = new List<object>();
                if (d.Sensors != null)
                {
                    for (int j = 0; j < d.Sensors.Count; j++)
                    {
                        SensorReading s = d.Sensors[j];
                        sensors.Add(new
                        {
                            name = s.Name,
                            sensorType = s.SensorType,
                            value = s.Value,
                            formattedValue = s.FormattedValue
                        });
                    }
                }

                object smartObj = null;
                if (d.SmartHealth != null)
                {
                    smartObj = new
                    {
                        driveName = d.SmartHealth.DriveName,
                        temperatureCelsius = d.SmartHealth.TemperatureCelsius,
                        remainingLifePercent = d.SmartHealth.RemainingLifePercent,
                        powerOnHours = d.SmartHealth.PowerOnHours,
                        powerCycleCount = d.SmartHealth.PowerCycleCount,
                        reallocatedSectorsCount = d.SmartHealth.ReallocatedSectorsCount,
                        reportedUncorrectableErrors = d.SmartHealth.ReportedUncorrectableErrors,
                        currentPendingSectorCount = d.SmartHealth.CurrentPendingSectorCount,
                        offlineUncorrectableCount = d.SmartHealth.OfflineUncorrectableCount,
                        hasWarning = d.SmartHealth.HasWarning,
                        warningReason = d.SmartHealth.WarningReason
                    };
                }

                list.Add(new
                {
                    name = d.Name,
                    hardwareType = d.HardwareType,
                    sensors = sensors,
                    smartHealth = smartObj
                });
            }
            return list;
        }

        public void Dispose()
        {
            _cts.Cancel();
            try
            {
                Task.WaitAll(_workers.ToArray(), 1000);
            }
            catch
            {
                // Best-effort shutdown.
            }
            _cts.Dispose();
        }
    }
}
