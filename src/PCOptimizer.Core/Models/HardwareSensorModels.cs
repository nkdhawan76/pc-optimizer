using System;
using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    public sealed class SensorServiceCapabilities
    {
        public bool ServiceRunning { get; set; }
        public bool PawnIODetected { get; set; }
        public bool StorageSmartAvailable { get; set; }
        public string ServiceVersion { get; set; }
    }

    public sealed class SensorReading
    {
        public string Name { get; set; }
        public string SensorType { get; set; }
        public float? Value { get; set; }
        public string FormattedValue { get; set; }
    }

    public sealed class StorageSmartHealth
    {
        public string DriveName { get; set; }
        public float? TemperatureCelsius { get; set; }
        public float? RemainingLifePercent { get; set; }
        public int? PowerOnHours { get; set; }
        public int? PowerCycleCount { get; set; }
        public long? ReallocatedSectorsCount { get; set; }
        public long? ReportedUncorrectableErrors { get; set; }
        public long? CurrentPendingSectorCount { get; set; }
        public long? OfflineUncorrectableCount { get; set; }
        public bool HasWarning { get; set; }
        public string WarningReason { get; set; }
    }

    public sealed class HardwareDeviceReading
    {
        public HardwareDeviceReading()
        {
            Sensors = new List<SensorReading>();
        }

        public string Name { get; set; }
        public string HardwareType { get; set; }
        public List<SensorReading> Sensors { get; set; }
        public StorageSmartHealth SmartHealth { get; set; }
    }

    public sealed class HardwareSensorSnapshot
    {
        public HardwareSensorSnapshot()
        {
            Devices = new List<HardwareDeviceReading>();
        }

        public DateTime SampledAtUtc { get; set; }
        public bool FromService { get; set; }
        public bool PawnIODetected { get; set; }
        public bool StorageSmartAvailable { get; set; }
        public List<HardwareDeviceReading> Devices { get; set; }
    }
}
