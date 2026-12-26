using System;
using System.Diagnostics;

namespace PCOptimizer.SensorService
{
    public static class ServiceEventLogger
    {
        private const string SourceName = "PCOptimizerSensorService";

        public static void LogWarning(string message)
        {
            WriteEntry(message, EventLogEntryType.Warning);
        }

        public static void LogError(string message, Exception ex)
        {
            string full = ex == null
                ? message
                : string.Format("{0} ({1}: {2})", message, ex.GetType().Name, ex.Message);
            WriteEntry(full, EventLogEntryType.Error);
        }

        private static void WriteEntry(string message, EventLogEntryType type)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            try
            {
                if (EventLog.SourceExists(SourceName))
                {
                    EventLog.WriteEntry(SourceName, message, type);
                }
            }
            catch
            {
                // Ignore EventLog permission errors in non-admin console/test runs.
            }
        }
    }
}
