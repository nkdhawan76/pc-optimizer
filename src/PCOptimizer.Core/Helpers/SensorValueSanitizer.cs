using System;
using System.Globalization;

namespace PCOptimizer.Core.Helpers
{
    /// <summary>
    /// Sanitizes raw hardware sensor and SMART report values so unavailable or packed
    /// readings are never presented as misleading plain numbers.
    /// </summary>
    public static class SensorValueSanitizer
    {
        public static string FormatSensorValue(string sensorType, float? value, bool treatZeroAsUnavailable)
        {
            if (!value.HasValue || float.IsNaN(value.Value) || float.IsInfinity(value.Value))
            {
                return "N/A";
            }

            if (treatZeroAsUnavailable &&
                (string.Equals(sensorType, "Power", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(sensorType, "Temperature", StringComparison.OrdinalIgnoreCase)) &&
                Math.Abs(value.Value) < 0.0001f)
            {
                return "N/A";
            }

            return value.Value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Redacts serial lines (returns null) and masks packed 48-bit SMART raw values
        /// for attribute IDs 188 (Command Timeout), 190 (Airflow Temp), and 194 (Temperature).
        /// </summary>
        public static string SanitizeSmartReportLine(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return line;
            }

            if (line.IndexOf("Serial", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return null;
            }

            string trimmed = line.Trim();
            string[] parts = trimmed.Split(',');
            if (parts.Length >= 4)
            {
                int id;
                if (int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) &&
                    (id == 188 || id == 190 || id == 194))
                {
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "{0,3}, {1}, (packed raw hidden), {2}",
                        id,
                        parts[1].Trim(),
                        parts[3].Trim());
                }
            }

            return line.TrimEnd();
        }
    }
}
