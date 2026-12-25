using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Memory
{
    public sealed class RamOptimizerService : IRamOptimizerService
    {
        private static readonly HashSet<string> ProtectedProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Idle", "System", "Registry", "smss", "csrss", "wininit", "services",
            "lsass", "svchost", "winlogon", "dwm", "Memory Compression", "MsMpEng",
            "NisSrv", "SecurityHealthService"
        };

        private readonly IMemoryMonitorService _memoryMonitor;
        private readonly IAppLogger _logger;

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        public RamOptimizerService(IMemoryMonitorService memoryMonitor, IAppLogger logger)
        {
            if (memoryMonitor == null) throw new ArgumentNullException("memoryMonitor");
            if (logger == null) throw new ArgumentNullException("logger");

            _memoryMonitor = memoryMonitor;
            _logger = logger;
        }

        public RamSnapshot CaptureRamSnapshot(int maxProcesses)
        {
            MemoryInfo memory = _memoryMonitor.GetMemoryInfo();
            List<ProcessMemoryItem> items = new List<ProcessMemoryItem>();
            Process[] processes = Process.GetProcesses();

            for (int i = 0; i < processes.Length; i++)
            {
                Process p = processes[i];
                try
                {
                    if (p.Id <= 4) continue;
                    items.Add(new ProcessMemoryItem
                    {
                        ProcessId = p.Id,
                        ProcessName = p.ProcessName,
                        WorkingSetBytes = p.WorkingSet64,
                        PrivateMemoryBytes = p.PrivateMemorySize64,
                        IsProtectedSystemProcess = ProtectedProcessNames.Contains(p.ProcessName)
                    });
                }
                catch
                {
                    // Skip processes whose handle cannot be queried due to permissions.
                }
                finally
                {
                    p.Dispose();
                }
            }

            items.Sort(delegate(ProcessMemoryItem a, ProcessMemoryItem b)
            {
                return b.WorkingSetBytes.CompareTo(a.WorkingSetBytes);
            });

            if (maxProcesses > 0 && items.Count > maxProcesses)
            {
                items.RemoveRange(maxProcesses, items.Count - maxProcesses);
            }

            return new RamSnapshot
            {
                Memory = memory,
                TopProcesses = items
            };
        }

        public Task<RamTrimResult> TrimWorkingSetsAsync(CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                MemoryInfo before = _memoryMonitor.GetMemoryInfo();
                int trimmed = 0;
                int currentPid = Process.GetCurrentProcess().Id;
                Process[] processes = Process.GetProcesses();

                for (int i = 0; i < processes.Length; i++)
                {
                    Process p = processes[i];
                    try
                    {
                        if (cancellationToken.IsCancellationRequested) break;
                        if (p.Id <= 4 || p.Id == currentPid || ProtectedProcessNames.Contains(p.ProcessName))
                        {
                            continue;
                        }

                        if (EmptyWorkingSet(p.Handle))
                        {
                            trimmed++;
                        }
                    }
                    catch
                    {
                        // Skip protected or elevated processes gracefully.
                    }
                    finally
                    {
                        p.Dispose();
                    }
                }

                MemoryInfo after = _memoryMonitor.GetMemoryInfo();
                _logger.Info("RamOptimizer", string.Format("Optional working-set trim completed on {0} user processes.", trimmed));

                return new RamTrimResult
                {
                    TrimmedProcessCount = trimmed,
                    MemoryBeforeAvailableBytes = before.AvailablePhysicalBytes,
                    MemoryAfterAvailableBytes = after.AvailablePhysicalBytes,
                    SummaryMessage = string.Format(
                        "Trimmed working sets for {0} non-system processes. Note: this does not increase physical RAM.",
                        trimmed)
                };
            }, cancellationToken);
        }
    }
}
