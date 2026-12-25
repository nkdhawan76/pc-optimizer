using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Diagnostics
{
    /// <summary>
    /// Non-destructive One-Click PC Health Check with transparent, documented scoring criteria.
    /// Never modifies files or Windows settings during a scan.
    /// </summary>
    public sealed class HealthCheckService : IHealthCheckService
    {
        private readonly ICpuMonitorService _cpuMonitor;
        private readonly IMemoryMonitorService _memoryMonitor;
        private readonly IDiskMonitorService _diskMonitor;
        private readonly IJunkCleanerService _junkCleaner;
        private readonly IAppLogger _logger;

        public HealthCheckService(
            ICpuMonitorService cpuMonitor,
            IMemoryMonitorService memoryMonitor,
            IDiskMonitorService diskMonitor,
            IJunkCleanerService junkCleaner,
            IAppLogger logger)
        {
            if (cpuMonitor == null) throw new ArgumentNullException("cpuMonitor");
            if (memoryMonitor == null) throw new ArgumentNullException("memoryMonitor");
            if (diskMonitor == null) throw new ArgumentNullException("diskMonitor");
            if (junkCleaner == null) throw new ArgumentNullException("junkCleaner");
            if (logger == null) throw new ArgumentNullException("logger");

            _cpuMonitor = cpuMonitor;
            _memoryMonitor = memoryMonitor;
            _diskMonitor = diskMonitor;
            _junkCleaner = junkCleaner;
            _logger = logger;
        }

        public Task<HealthCheckReport> RunHealthCheckAsync(IProgress<string> progress, CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                List<HealthFinding> findings = new List<HealthFinding>();
                int score = 100;

                if (progress != null) progress.Report("Checking CPU load...");
                cancellationToken.ThrowIfCancellationRequested();
                CpuInfo cpu = _cpuMonitor.GetCpuInfo();
                if (cpu.UsagePercent >= 85.0)
                {
                    score -= 15;
                    findings.Add(new HealthFinding
                    {
                        Category = "Performance",
                        Title = "High CPU Utilization",
                        Description = string.Format(CultureInfo.InvariantCulture, "CPU usage is currently {0:0.0}%.", cpu.UsagePercent),
                        Severity = HealthSeverity.Warning,
                        RecommendedAction = "Review active applications if the system feels sluggish."
                    });
                }
                else
                {
                    findings.Add(new HealthFinding
                    {
                        Category = "Performance",
                        Title = "CPU Load Normal",
                        Description = string.Format(CultureInfo.InvariantCulture, "CPU usage is {0:0.0}% across {1} logical cores.", cpu.UsagePercent, cpu.LogicalProcessorCount),
                        Severity = HealthSeverity.Healthy,
                        RecommendedAction = "No action required."
                    });
                }

                if (progress != null) progress.Report("Checking memory pressure...");
                cancellationToken.ThrowIfCancellationRequested();
                MemoryInfo mem = _memoryMonitor.GetMemoryInfo();
                if (mem.UsagePercent >= 90.0)
                {
                    score -= 20;
                    findings.Add(new HealthFinding
                    {
                        Category = "Memory",
                        Title = "High Memory Pressure",
                        Description = string.Format(CultureInfo.InvariantCulture, "RAM usage is {0:0.0}% ({1} available).", mem.UsagePercent, ByteFormatter.FormatBytes(mem.AvailablePhysicalBytes)),
                        Severity = HealthSeverity.Critical,
                        RecommendedAction = "Close unused memory-intensive applications."
                    });
                }
                else if (mem.UsagePercent >= 78.0)
                {
                    score -= 10;
                    findings.Add(new HealthFinding
                    {
                        Category = "Memory",
                        Title = "Elevated Memory Usage",
                        Description = string.Format(CultureInfo.InvariantCulture, "RAM usage is {0:0.0}% ({1} available).", mem.UsagePercent, ByteFormatter.FormatBytes(mem.AvailablePhysicalBytes)),
                        Severity = HealthSeverity.Warning,
                        RecommendedAction = "Monitor open applications in RAM Manager."
                    });
                }
                else
                {
                    findings.Add(new HealthFinding
                    {
                        Category = "Memory",
                        Title = "Memory Available",
                        Description = string.Format(CultureInfo.InvariantCulture, "{0} physical RAM available ({1:0.0}% used).", ByteFormatter.FormatBytes(mem.AvailablePhysicalBytes), mem.UsagePercent),
                        Severity = HealthSeverity.Healthy,
                        RecommendedAction = "No action required."
                    });
                }

                if (progress != null) progress.Report("Checking fixed drive capacity...");
                cancellationToken.ThrowIfCancellationRequested();
                IList<DiskInfo> disks = _diskMonitor.GetFixedDisks();
                bool lowDiskFound = false;
                for (int i = 0; i < disks.Count; i++)
                {
                    DiskInfo d = disks[i];
                    if (d.UsagePercent >= 92.0)
                    {
                        score -= 20;
                        lowDiskFound = true;
                        findings.Add(new HealthFinding
                        {
                            Category = "Storage",
                            Title = "Critically Low Disk Space (" + d.Name + ")",
                            Description = string.Format(CultureInfo.InvariantCulture, "Drive {0} is {1:0.0}% full ({2} free).", d.Name, d.UsagePercent, ByteFormatter.FormatBytes(d.AvailableFreeSpaceBytes)),
                            Severity = HealthSeverity.Critical,
                            RecommendedAction = "Run Junk Cleaner or move large files off this drive."
                        });
                    }
                    else if (d.UsagePercent >= 82.0)
                    {
                        score -= 10;
                        lowDiskFound = true;
                        findings.Add(new HealthFinding
                        {
                            Category = "Storage",
                            Title = "Low Disk Space (" + d.Name + ")",
                            Description = string.Format(CultureInfo.InvariantCulture, "Drive {0} is {1:0.0}% full ({2} free).", d.Name, d.UsagePercent, ByteFormatter.FormatBytes(d.AvailableFreeSpaceBytes)),
                            Severity = HealthSeverity.Warning,
                            RecommendedAction = "Review temporary files and storage usage."
                        });
                    }
                }

                if (!lowDiskFound)
                {
                    findings.Add(new HealthFinding
                    {
                        Category = "Storage",
                        Title = "Drive Space Healthy",
                        Description = string.Format(CultureInfo.InvariantCulture, "All {0} fixed drive(s) have adequate free capacity.", disks.Count),
                        Severity = HealthSeverity.Healthy,
                        RecommendedAction = "No action required."
                    });
                }

                if (progress != null) progress.Report("Scanning temporary files...");
                JunkScanReport junkReport = _junkCleaner.ScanAsync(progress, cancellationToken).Result;
                if (junkReport.TotalBytes >= 1024L * 1024L * 1024L) // >= 1 GB
                {
                    score -= 15;
                    findings.Add(new HealthFinding
                    {
                        Category = "Cleanup",
                        Title = "Significant Temporary Files Found",
                        Description = string.Format(CultureInfo.InvariantCulture, "{0} across {1} temporary files can be reviewed for cleanup.", ByteFormatter.FormatBytes(junkReport.TotalBytes), junkReport.TotalFileCount),
                        Severity = HealthSeverity.Recommendation,
                        RecommendedAction = "Open Junk Cleaner to preview and clean eligible files."
                    });
                }
                else if (junkReport.TotalBytes >= 150L * 1024L * 1024L) // >= 150 MB
                {
                    score -= 5;
                    findings.Add(new HealthFinding
                    {
                        Category = "Cleanup",
                        Title = "Temporary Files Available to Clean",
                        Description = string.Format(CultureInfo.InvariantCulture, "{0} across {1} temporary files detected.", ByteFormatter.FormatBytes(junkReport.TotalBytes), junkReport.TotalFileCount),
                        Severity = HealthSeverity.Recommendation,
                        RecommendedAction = "Optionally review in Junk Cleaner."
                    });
                }
                else
                {
                    findings.Add(new HealthFinding
                    {
                        Category = "Cleanup",
                        Title = "Temporary Folders Clean",
                        Description = string.Format(CultureInfo.InvariantCulture, "Only {0} of temporary files detected.", ByteFormatter.FormatBytes(junkReport.TotalBytes)),
                        Severity = HealthSeverity.Healthy,
                        RecommendedAction = "No cleanup needed."
                    });
                }

                if (score < 0) score = 0;
                string label = score >= 85 ? "Healthy" : (score >= 65 ? "Fair" : "Needs Attention");
                _logger.Info("HealthCheck", string.Format("Completed PC Health Check: score={0}/100 ({1}).", score, label));

                return new HealthCheckReport
                {
                    ScannedAtUtc = DateTime.UtcNow,
                    Score = score,
                    ScoreLabel = label,
                    ScoringCriteriaNote = "Score starts at 100 and deducts points only for measured CPU load (>=85%), RAM pressure (>=78%/90%), low disk space (>=82%/92%), and >=150 MB/1 GB temporary files.",
                    Findings = findings
                };
            }, cancellationToken);
        }
    }
}
