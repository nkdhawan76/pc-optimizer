using System;
using System.Globalization;
using System.IO;
using System.Text;
using PCOptimizer.Core.Interfaces;

namespace PCOptimizer.Infrastructure.Logging
{
    /// <summary>
    /// Thread-safe structured local file logger writing daily logs to %LocalAppData%\PCOptimizer\logs.
    /// </summary>
    public sealed class FileAppLogger : IAppLogger
    {
        private readonly object _writeLock = new object();
        private readonly string _logDirectory;

        public FileAppLogger()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PCOptimizer",
                "logs"))
        {
        }

        public FileAppLogger(string logDirectory)
        {
            if (string.IsNullOrWhiteSpace(logDirectory))
            {
                throw new ArgumentException("Log directory must be provided.", "logDirectory");
            }

            _logDirectory = logDirectory;
        }

        public string LogDirectory
        {
            get { return _logDirectory; }
        }

        public void Log(LogLevel level, string category, string message)
        {
            string safeCategory = string.IsNullOrWhiteSpace(category) ? "General" : category;
            string safeMessage = message ?? string.Empty;
            string line = string.Format(
                CultureInfo.InvariantCulture,
                "{0:yyyy-MM-ddTHH:mm:ss.fffZ} [{1}] [{2}] {3}",
                DateTime.UtcNow,
                level.ToString().ToUpperInvariant(),
                safeCategory,
                safeMessage);

            lock (_writeLock)
            {
                try
                {
                    if (!Directory.Exists(_logDirectory))
                    {
                        Directory.CreateDirectory(_logDirectory);
                    }

                    string fileName = string.Format(
                        CultureInfo.InvariantCulture,
                        "pcoptimizer-{0:yyyy-MM-dd}.log",
                        DateTime.UtcNow);
                    string fullPath = Path.Combine(_logDirectory, fileName);

                    File.AppendAllText(fullPath, line + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                    // Logging must never crash the desktop application.
                }
            }
        }

        public void Info(string category, string message)
        {
            Log(LogLevel.Info, category, message);
        }

        public void Warning(string category, string message)
        {
            Log(LogLevel.Warning, category, message);
        }

        public void Error(string category, string message, Exception exception)
        {
            string detail = exception == null
                ? message
                : string.Format(CultureInfo.InvariantCulture, "{0} | {1}: {2}", message, exception.GetType().Name, exception.Message);
            Log(LogLevel.Error, category, detail);
        }
    }
}
