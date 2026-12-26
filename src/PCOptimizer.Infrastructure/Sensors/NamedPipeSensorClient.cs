using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Infrastructure.Sensors
{
    /// <summary>
    /// Hardened named-pipe client for PCOptimizer.SensorService.
    /// Uses TokenImpersonationLevel.Identification, verifies server SID ownership,
    /// caps response size (256 KB), and parses JSON without type-name deserialization.
    /// </summary>
    public sealed class NamedPipeSensorClient : ISensorServiceClient
    {
        public const string DefaultPipeName = "PCOptimizer.SensorService.v1";
        public const int ConnectTimeoutMs = 500;
        public const int TotalDeadlineMs = 3000;
        public const int MaxResponseBytes = 262144;

        private static readonly SecurityIdentifier LocalSystemSid = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        private static readonly SecurityIdentifier BuiltinAdminsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);

        private readonly string _pipeName;
        private readonly IAppLogger _logger;
        private readonly Func<NamedPipeClientStream, bool> _ownerValidator;

        public string LastError { get; private set; }

        public NamedPipeSensorClient(IAppLogger logger)
            : this(DefaultPipeName, logger, null)
        {
        }

        public NamedPipeSensorClient(string pipeName, IAppLogger logger, Func<NamedPipeClientStream, bool> customOwnerValidator)
        {
            _pipeName = string.IsNullOrWhiteSpace(pipeName) ? DefaultPipeName : pipeName;
            _logger = logger;
            _ownerValidator = customOwnerValidator ?? DefaultVerifyTrustedOwner;
        }

        public async Task<bool> PingAsync(CancellationToken cancellationToken)
        {
            Dictionary<string, object> resp = await SendCommandAsync("PING", cancellationToken).ConfigureAwait(false);
            return resp != null && GetBool(resp, "ok");
        }

        public async Task<SensorServiceCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken)
        {
            Dictionary<string, object> resp = await SendCommandAsync("GET_CAPABILITIES", cancellationToken).ConfigureAwait(false);
            if (resp == null || !GetBool(resp, "ok"))
            {
                return new SensorServiceCapabilities
                {
                    ServiceRunning = false,
                    PawnIODetected = false,
                    StorageSmartAvailable = false,
                    ServiceVersion = null
                };
            }

            return new SensorServiceCapabilities
            {
                ServiceRunning = true,
                PawnIODetected = GetBool(resp, "pawnIODetected"),
                StorageSmartAvailable = GetBool(resp, "storageSmartAvailable"),
                ServiceVersion = GetString(resp, "serviceVersion")
            };
        }

        public async Task<HardwareSensorSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
        {
            Dictionary<string, object> resp = await SendCommandAsync("GET_SNAPSHOT", cancellationToken).ConfigureAwait(false);
            if (resp == null || !GetBool(resp, "ok"))
            {
                return null;
            }

            return ParseSnapshot(resp);
        }

        private async Task<Dictionary<string, object>> SendCommandAsync(string command, CancellationToken cancellationToken)
        {
            LastError = null;
            using (CancellationTokenSource deadlineCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                deadlineCts.CancelAfter(TotalDeadlineMs);
                try
                {
                    using (NamedPipeClientStream pipe = new NamedPipeClientStream(
                        ".",
                        _pipeName,
                        PipeDirection.InOut,
                        PipeOptions.Asynchronous,
                        TokenImpersonationLevel.Identification))
                    {
                        try
                        {
                            pipe.Connect(ConnectTimeoutMs);
                        }
                        catch (TimeoutException)
                        {
                            LastError = string.Format("Connect timeout ({0} ms) on pipe '{1}'.", ConnectTimeoutMs, _pipeName);
                            return null;
                        }

                        if (!_ownerValidator(pipe))
                        {
                            LastError = "Rejected pipe: server owner SID is not SYSTEM or Administrators.";
                            if (_logger != null)
                            {
                                _logger.Warning("Sensors", LastError);
                            }
                            return null;
                        }

                        byte[] reqBytes = Encoding.UTF8.GetBytes("{\"cmd\":\"" + command + "\"}\n");
                        await pipe.WriteAsync(reqBytes, 0, reqBytes.Length, deadlineCts.Token).ConfigureAwait(false);
                        await pipe.FlushAsync(deadlineCts.Token).ConfigureAwait(false);

                        byte[] buffer = new byte[4096];
                        using (MemoryStream ms = new MemoryStream())
                        {
                            while (true)
                            {
                                int read = await pipe.ReadAsync(buffer, 0, buffer.Length, deadlineCts.Token).ConfigureAwait(false);
                                if (read <= 0)
                                {
                                    break;
                                }

                                if (ms.Length + read > MaxResponseBytes)
                                {
                                    LastError = string.Format("Response exceeded max size ({0} bytes).", MaxResponseBytes);
                                    if (_logger != null)
                                    {
                                        _logger.Warning("Sensors", LastError);
                                    }
                                    return null;
                                }

                                ms.Write(buffer, 0, read);
                                if (Array.IndexOf(buffer, (byte)'\n', 0, read) >= 0)
                                {
                                    break;
                                }
                            }

                            string json = Encoding.UTF8.GetString(ms.ToArray()).Trim();
                            if (string.IsNullOrEmpty(json))
                            {
                                LastError = "Empty response from sensor service (EOF before newline).";
                                return null;
                            }

                            Dictionary<string, object> parsed = ParseUntrustedJsonObject(json);
                            if (parsed == null)
                            {
                                LastError = "Invalid or untrusted JSON response from sensor service.";
                                return null;
                            }

                            if (!GetBool(parsed, "ok"))
                            {
                                string srvErr = GetString(parsed, "error");
                                LastError = "Server returned error: " + (string.IsNullOrEmpty(srvErr) ? "UNKNOWN" : srvErr);
                            }

                            return parsed;
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    LastError = string.Format("Client deadline exceeded ({0} ms) for command {1}.", TotalDeadlineMs, command);
                    return null;
                }
                catch (IOException ex)
                {
                    LastError = "Pipe IOException: " + ex.Message;
                    return null;
                }
                catch (UnauthorizedAccessException ex)
                {
                    LastError = "Pipe UnauthorizedAccessException: " + ex.Message;
                    return null;
                }
                catch (Exception ex)
                {
                    LastError = ex.GetType().Name + ": " + ex.Message;
                    if (_logger != null)
                    {
                        _logger.Warning("Sensors", "Sensor pipe client error: " + LastError);
                    }
                    return null;
                }
            }
        }

        public static bool DefaultVerifyTrustedOwner(NamedPipeClientStream pipe)
        {
            if (pipe == null) return false;
            try
            {
                PipeSecurity sec = pipe.GetAccessControl();
                IdentityReference owner = sec.GetOwner(typeof(SecurityIdentifier));
                SecurityIdentifier sid = owner as SecurityIdentifier;
                if (sid == null) return false;
                return sid.Equals(LocalSystemSid) || sid.Equals(BuiltinAdminsSid);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Strictly parses a JSON object without JavaScriptTypeResolver and rejects any "__type" metadata.
        /// </summary>
        public static Dictionary<string, object> ParseUntrustedJsonObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            if (json.IndexOf("\"__type\"", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return null;
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = MaxResponseBytes;
            serializer.RecursionLimit = 16;
            object parsed = serializer.DeserializeObject(json);
            return parsed as Dictionary<string, object>;
        }

        private static HardwareSensorSnapshot ParseSnapshot(Dictionary<string, object> root)
        {
            HardwareSensorSnapshot snap = new HardwareSensorSnapshot();
            snap.FromService = true;
            snap.PawnIODetected = GetBool(root, "pawnIODetected");
            snap.StorageSmartAvailable = GetBool(root, "storageSmartAvailable");

            DateTime sampledAt;
            string ts = GetString(root, "sampledAtUtc");
            if (!string.IsNullOrEmpty(ts) && DateTime.TryParse(ts, out sampledAt))
            {
                snap.SampledAtUtc = sampledAt.ToUniversalTime();
            }
            else
            {
                snap.SampledAtUtc = DateTime.UtcNow;
            }

            object rawDevices;
            if (root.TryGetValue("devices", out rawDevices) && rawDevices is IEnumerable)
            {
                foreach (object devObj in (IEnumerable)rawDevices)
                {
                    Dictionary<string, object> devDict = devObj as Dictionary<string, object>;
                    if (devDict == null) continue;

                    HardwareDeviceReading dev = new HardwareDeviceReading
                    {
                        Name = GetString(devDict, "name"),
                        HardwareType = GetString(devDict, "hardwareType")
                    };

                    object rawSensors;
                    if (devDict.TryGetValue("sensors", out rawSensors) && rawSensors is IEnumerable)
                    {
                        foreach (object sObj in (IEnumerable)rawSensors)
                        {
                            Dictionary<string, object> sDict = sObj as Dictionary<string, object>;
                            if (sDict == null) continue;

                            dev.Sensors.Add(new SensorReading
                            {
                                Name = GetString(sDict, "name"),
                                SensorType = GetString(sDict, "sensorType"),
                                Value = GetNullableFloat(sDict, "value"),
                                FormattedValue = GetString(sDict, "formattedValue")
                            });
                        }
                    }

                    object rawSmart;
                    if (devDict.TryGetValue("smartHealth", out rawSmart) && rawSmart is Dictionary<string, object>)
                    {
                        Dictionary<string, object> smartDict = (Dictionary<string, object>)rawSmart;
                        dev.SmartHealth = new StorageSmartHealth
                        {
                            DriveName = GetString(smartDict, "driveName"),
                            TemperatureCelsius = GetNullableFloat(smartDict, "temperatureCelsius"),
                            RemainingLifePercent = GetNullableFloat(smartDict, "remainingLifePercent"),
                            PowerOnHours = GetNullableInt(smartDict, "powerOnHours"),
                            PowerCycleCount = GetNullableInt(smartDict, "powerCycleCount"),
                            ReallocatedSectorsCount = GetNullableLong(smartDict, "reallocatedSectorsCount"),
                            ReportedUncorrectableErrors = GetNullableLong(smartDict, "reportedUncorrectableErrors"),
                            CurrentPendingSectorCount = GetNullableLong(smartDict, "currentPendingSectorCount"),
                            OfflineUncorrectableCount = GetNullableLong(smartDict, "offlineUncorrectableCount"),
                            HasWarning = GetBool(smartDict, "hasWarning"),
                            WarningReason = GetString(smartDict, "warningReason")
                        };
                    }

                    snap.Devices.Add(dev);
                }
            }

            return snap;
        }

        private static bool GetBool(Dictionary<string, object> d, string key)
        {
            object v;
            if (d.TryGetValue(key, out v) && v is bool) return (bool)v;
            return false;
        }

        private static string GetString(Dictionary<string, object> d, string key)
        {
            object v;
            if (d.TryGetValue(key, out v) && v != null) return v as string;
            return null;
        }

        private static float? GetNullableFloat(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return null;
            float parsed;
            if (v is float) parsed = (float)v;
            else if (v is double) parsed = (float)(double)v;
            else if (v is decimal) parsed = (float)(decimal)v;
            else if (v is int) parsed = (int)v;
            else if (v is long) parsed = (long)v;
            else return null;

            if (float.IsNaN(parsed) || float.IsInfinity(parsed)) return null;
            return parsed;
        }

        private static int? GetNullableInt(Dictionary<string, object> d, string key)
        {
            long? l = GetNullableLong(d, key);
            if (!l.HasValue || l.Value < int.MinValue || l.Value > int.MaxValue) return null;
            return (int)l.Value;
        }

        private static long? GetNullableLong(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return null;
            if (v is int) return (int)v;
            if (v is long) return (long)v;
            if (v is decimal) return (long)(decimal)v;
            if (v is double) return (long)(double)v;
            return null;
        }
    }
}
