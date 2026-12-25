using System;
using System.Globalization;
using System.IO;
using System.Text;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Infrastructure.Reports
{
    public sealed class CleanupHistoryStore : ICleanupHistoryStore
    {
        private readonly string _reportFilePath;

        public CleanupHistoryStore()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PCOptimizer",
                "reports",
                "last-cleanup.txt"))
        {
        }

        public CleanupHistoryStore(string reportFilePath)
        {
            if (string.IsNullOrWhiteSpace(reportFilePath))
            {
                throw new ArgumentException("Report file path must be provided.", "reportFilePath");
            }

            _reportFilePath = reportFilePath;
        }

        public CleanupReportSummary GetLastCleanupSummary()
        {
            if (!File.Exists(_reportFilePath))
            {
                return new CleanupReportSummary { HasRun = false };
            }

            try
            {
                string[] lines = File.ReadAllLines(_reportFilePath, Encoding.UTF8);
                CleanupReportSummary summary = new CleanupReportSummary { HasRun = false };

                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    int sep = line.IndexOf('=');
                    if (sep <= 0) continue;

                    string key = line.Substring(0, sep).Trim();
                    string val = line.Substring(sep + 1).Trim();

                    if (key == "LastCleanupUtc")
                    {
                        DateTime dt;
                        if (DateTime.TryParse(val, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out dt))
                        {
                            summary.LastCleanupUtc = dt;
                            summary.HasRun = true;
                        }
                    }
                    else if (key == "RecoveredBytes")
                    {
                        long bytes;
                        if (long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out bytes))
                        {
                            summary.RecoveredBytes = bytes;
                        }
                    }
                    else if (key == "DeletedFilesCount")
                    {
                        int count;
                        if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out count))
                        {
                            summary.DeletedFilesCount = count;
                        }
                    }
                    else if (key == "SkippedFilesCount")
                    {
                        int skipped;
                        if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out skipped))
                        {
                            summary.SkippedFilesCount = skipped;
                        }
                    }
                }

                return summary;
            }
            catch
            {
                return new CleanupReportSummary { HasRun = false };
            }
        }

        public void SaveLastCleanupSummary(CleanupReportSummary summary)
        {
            if (summary == null)
            {
                throw new ArgumentNullException("summary");
            }

            string dir = Path.GetDirectoryName(_reportFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string content = string.Format(
                CultureInfo.InvariantCulture,
                "LastCleanupUtc={0:o}{1}RecoveredBytes={2}{1}DeletedFilesCount={3}{1}SkippedFilesCount={4}{1}",
                summary.LastCleanupUtc ?? DateTime.UtcNow,
                Environment.NewLine,
                summary.RecoveredBytes,
                summary.DeletedFilesCount,
                summary.SkippedFilesCount);

            File.WriteAllText(_reportFilePath, content, Encoding.UTF8);
        }
    }
}
