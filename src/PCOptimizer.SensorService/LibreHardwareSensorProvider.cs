using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using LibreHardwareMonitor.Hardware;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Models;

namespace PCOptimizer.SensorService
{
    internal sealed class ReadOnlyUpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer)
        {
            computer.Traverse(this);
        }

        public void VisitHardware(IHardware hardware)
        {
            try
            {
                hardware.Update();
                foreach (IHardware sub in hardware.SubHardware)
                {
                    try { sub.Update(); } catch { }
                }
            }
            catch
            {
                // Read-only fallback when a sensor or driver is unavailable.
            }
        }

        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }

    /// <summary>
    /// Strictly read-only LibreHardwareMonitorLib provider. Never exposes or invokes IControl/write APIs.
    /// Caches snapshots for 1000 ms to prevent polling DoS.
    /// </summary>
    public sealed class LibreHardwareSensorProvider : ISensorSnapshotProvider
    {
        private const int CacheTtlMs = 1000;
        private readonly object _sync = new object();
        private Computer _computer;
        private bool _opened;
        private DateTime _lastSampleUtc = DateTime.MinValue;
        private HardwareSensorSnapshot _cached;
        private int _refreshInFlight;

        public void StartBackgroundRefresh()
        {
            if (Interlocked.CompareExchange(ref _refreshInFlight, 1, 0) != 0)
            {
                return;
            }

            Thread bg = new Thread(delegate()
            {
                try
                {
                    SampleAndCache();
                }
                catch (Exception ex)
                {
                    ServiceEventLogger.LogError("Background hardware sensor scan failed.", ex);
                }
                finally
                {
                    Interlocked.Exchange(ref _refreshInFlight, 0);
                }
            });
            bg.IsBackground = true;
            bg.Start();
        }

        public SensorServiceCapabilities GetCapabilities()
        {
            HardwareSensorSnapshot snap = GetSnapshot();
            return new SensorServiceCapabilities
            {
                ServiceRunning = true,
                PawnIODetected = snap != null && snap.PawnIODetected,
                StorageSmartAvailable = snap != null && snap.StorageSmartAvailable,
                ServiceVersion = "0.1.0"
            };
        }

        public HardwareSensorSnapshot GetSnapshot()
        {
            HardwareSensorSnapshot current = _cached;
            if (current != null)
            {
                if ((DateTime.UtcNow - _lastSampleUtc).TotalMilliseconds >= CacheTtlMs)
                {
                    StartBackgroundRefresh();
                }
                return current;
            }

            StartBackgroundRefresh();
            return new HardwareSensorSnapshot
            {
                SampledAtUtc = DateTime.UtcNow,
                FromService = true,
                PawnIODetected = false,
                StorageSmartAvailable = false
            };
        }

        private HardwareSensorSnapshot SampleAndCache()
        {
            lock (_sync)
            {
                if (_cached != null && (DateTime.UtcNow - _lastSampleUtc).TotalMilliseconds < CacheTtlMs)
                {
                    return _cached;
                }

                EnsureOpened();
                ReadOnlyUpdateVisitor visitor = new ReadOnlyUpdateVisitor();
                _computer.Accept(visitor);

                bool pawnIoDetected = false;
                bool storageSmartAvailable = false;
                HardwareSensorSnapshot snap = new HardwareSensorSnapshot
                {
                    SampledAtUtc = DateTime.UtcNow,
                    FromService = true
                };

                foreach (IHardware hw in _computer.Hardware)
                {
                    HardwareDeviceReading dev = new HardwareDeviceReading
                    {
                        Name = hw.Name,
                        HardwareType = hw.HardwareType.ToString()
                    };

                    if (hw.HardwareType == HardwareType.Cpu)
                    {
                        foreach (ISensor s in hw.Sensors)
                        {
                            if ((s.SensorType == SensorType.Temperature || s.SensorType == SensorType.Clock) && s.Value.HasValue)
                            {
                                pawnIoDetected = true;
                                break;
                            }
                        }
                    }

                    AddSanitizedSensors(dev.Sensors, hw.Sensors, !pawnIoDetected && hw.HardwareType == HardwareType.Cpu);
                    foreach (IHardware sub in hw.SubHardware)
                    {
                        AddSanitizedSensors(dev.Sensors, sub.Sensors, !pawnIoDetected);
                    }

                    if (hw.HardwareType == HardwareType.Storage)
                    {
                        dev.SmartHealth = ExtractSmartHealth(hw, dev.Sensors);
                        if (HasMeasuredSmartData(dev.SmartHealth))
                        {
                            storageSmartAvailable = true;
                        }
                    }

                    snap.Devices.Add(dev);
                }

                snap.PawnIODetected = pawnIoDetected;
                snap.StorageSmartAvailable = storageSmartAvailable;
                _cached = snap;
                _lastSampleUtc = DateTime.UtcNow;
                return snap;
            }
        }

        public static bool HasMeasuredSmartData(StorageSmartHealth smart)
        {
            if (smart == null) return false;
            return smart.TemperatureCelsius.HasValue ||
                   smart.RemainingLifePercent.HasValue ||
                   smart.PowerOnHours.HasValue ||
                   smart.PowerCycleCount.HasValue ||
                   smart.ReallocatedSectorsCount.HasValue ||
                   smart.ReportedUncorrectableErrors.HasValue ||
                   smart.CurrentPendingSectorCount.HasValue ||
                   smart.OfflineUncorrectableCount.HasValue;
        }

        private void EnsureOpened()
        {
            if (_opened) return;

            _computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMemoryEnabled = true,
                IsMotherboardEnabled = true,
                IsStorageEnabled = true
            };
            _computer.Open();
            ReadOnlyUpdateVisitor visitor = new ReadOnlyUpdateVisitor();
            _computer.Accept(visitor);
            Thread.Sleep(1000);
            _computer.Accept(visitor);
            _opened = true;
        }

        private static void AddSanitizedSensors(List<SensorReading> target, ISensor[] sensors, bool treatZeroTempOrPowerAsNa)
        {
            if (sensors == null) return;
            for (int i = 0; i < sensors.Length; i++)
            {
                ISensor s = sensors[i];
                bool maskZero = treatZeroTempOrPowerAsNa || s.SensorType == SensorType.Power;
                string formatted = SensorValueSanitizer.FormatSensorValue(s.SensorType.ToString(), s.Value, maskZero);
                float? cleanVal = string.Equals(formatted, "N/A", StringComparison.Ordinal) ? (float?)null : s.Value;
                target.Add(new SensorReading
                {
                    Name = s.Name,
                    SensorType = s.SensorType.ToString(),
                    Value = cleanVal,
                    FormattedValue = formatted
                });
            }
        }

        private static StorageSmartHealth ExtractSmartHealth(IHardware storageHw, List<SensorReading> sensors)
        {
            StorageSmartHealth health = new StorageSmartHealth { DriveName = storageHw.Name };
            for (int i = 0; i < sensors.Count; i++)
            {
                SensorReading s = sensors[i];
                if (!s.Value.HasValue) continue;
                if (s.SensorType == "Temperature" && !health.TemperatureCelsius.HasValue)
                    health.TemperatureCelsius = s.Value.Value;
                else if (s.Name == "Life" && s.SensorType == "Level")
                    health.RemainingLifePercent = s.Value.Value;
                else if (s.Name == "Power On Hours")
                    health.PowerOnHours = (int)s.Value.Value;
                else if (s.Name == "Power On Count")
                    health.PowerCycleCount = (int)s.Value.Value;
            }

            try
            {
                string report = storageHw.GetReport();
                if (!string.IsNullOrWhiteSpace(report))
                {
                    string[] lines = report.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string sanitized = SensorValueSanitizer.SanitizeSmartReportLine(lines[i]);
                        if (sanitized == null) continue;
                        string[] parts = sanitized.Trim().Split(',');
                        int id;
                        double rawVal;
                        if (parts.Length >= 4 &&
                            int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) &&
                            double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out rawVal))
                        {
                            long val = (long)Math.Round(rawVal);
                            if (id == 5) health.ReallocatedSectorsCount = val;
                            else if (id == 187) health.ReportedUncorrectableErrors = val;
                            else if (id == 197) health.CurrentPendingSectorCount = val;
                            else if (id == 198) health.OfflineUncorrectableCount = val;
                        }
                    }
                }
            }
            catch
            {
                // Ignore SMART report parse failures.
            }

            if ((health.ReallocatedSectorsCount ?? 0) > 0 ||
                (health.ReportedUncorrectableErrors ?? 0) > 0 ||
                (health.CurrentPendingSectorCount ?? 0) > 0 ||
                (health.OfflineUncorrectableCount ?? 0) > 0)
            {
                health.HasWarning = true;
                health.WarningReason = "Non-zero SMART error/reallocation counter detected. Back up important data.";
            }

            return health;
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_computer != null)
                {
                    try { _computer.Close(); } catch { }
                    _computer = null;
                    _opened = false;
                }
            }
        }
    }
}
