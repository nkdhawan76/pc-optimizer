using System;
using System.Globalization;

namespace PCOptimizer.Core.Helpers
{
    public static class ByteFormatter
    {
        private static readonly string[] Units = { "B", "KB", "MB", "GB", "TB" };

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0)
            {
                return "0 B";
            }

            return FormatBytes((ulong)bytes);
        }

        public static string FormatBytes(ulong bytes)
        {
            double value = bytes;
            int unitIndex = 0;

            while (value >= 1024.0 && unitIndex < Units.Length - 1)
            {
                value /= 1024.0;
                unitIndex++;
            }

            if (unitIndex == 0)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0} {1}", value, Units[unitIndex]);
            }

            return string.Format(CultureInfo.InvariantCulture, "{0:0.##} {1}", value, Units[unitIndex]);
        }

        public static string FormatUptime(TimeSpan uptime)
        {
            if (uptime.TotalDays >= 1)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}d {1}h {2}m",
                    (int)uptime.TotalDays,
                    uptime.Hours,
                    uptime.Minutes);
            }

            if (uptime.TotalHours >= 1)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}h {1}m {2}s",
                    uptime.Hours,
                    uptime.Minutes,
                    uptime.Seconds);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}m {1}s",
                uptime.Minutes,
                uptime.Seconds);
        }
    }
}
