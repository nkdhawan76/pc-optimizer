using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Processes
{
    /// <summary>
    /// Samples system-wide CPU utilization using Win32 kernel32!GetSystemTimes.
    /// Avoids PerformanceCounter registry corruption issues on older Windows installations.
    /// </summary>
    public sealed class CpuMonitorService : ICpuMonitorService
    {
        private readonly object _syncLock = new object();
        private ulong _prevIdle;
        private ulong _prevKernel;
        private ulong _prevUser;
        private bool _hasBaseline;
        private string _cachedProcessorName;

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint dwLowDateTime;
            public uint dwHighDateTime;
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(
            out FILETIME lpIdleTime,
            out FILETIME lpKernelTime,
            out FILETIME lpUserTime);

        public CpuInfo GetCpuInfo()
        {
            double usagePercent;

            lock (_syncLock)
            {
                if (!_hasBaseline)
                {
                    ReadSystemTimes(out _prevIdle, out _prevKernel, out _prevUser);
                    _hasBaseline = true;
                    Thread.Sleep(120);
                }

                ulong idle, kernel, user;
                ReadSystemTimes(out idle, out kernel, out user);

                ulong idleDelta = idle >= _prevIdle ? idle - _prevIdle : 0;
                ulong kernelDelta = kernel >= _prevKernel ? kernel - _prevKernel : 0;
                ulong userDelta = user >= _prevUser ? user - _prevUser : 0;

                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;

                // kernel time includes idle time on Windows.
                ulong totalSystem = kernelDelta + userDelta;
                if (totalSystem > 0 && totalSystem >= idleDelta)
                {
                    double busy = totalSystem - idleDelta;
                    usagePercent = Math.Round(busy / totalSystem * 100.0, 1);
                    if (usagePercent < 0.0) usagePercent = 0.0;
                    if (usagePercent > 100.0) usagePercent = 100.0;
                }
                else
                {
                    usagePercent = 0.0;
                }
            }

            return new CpuInfo
            {
                UsagePercent = usagePercent,
                LogicalProcessorCount = Environment.ProcessorCount,
                ProcessorName = GetProcessorName(),
                SampledAtUtc = DateTime.UtcNow
            };
        }

        private static void ReadSystemTimes(out ulong idle, out ulong kernel, out ulong user)
        {
            FILETIME idleFt, kernelFt, userFt;
            if (!GetSystemTimes(out idleFt, out kernelFt, out userFt))
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException("GetSystemTimes failed with Win32 error " + err + ".");
            }

            idle = ToUInt64(idleFt);
            kernel = ToUInt64(kernelFt);
            user = ToUInt64(userFt);
        }

        private static ulong ToUInt64(FILETIME ft)
        {
            return ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;
        }

        private string GetProcessorName()
        {
            if (_cachedProcessorName != null)
            {
                return _cachedProcessorName;
            }

            try
            {
                RegistryView view = Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32;
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (RegistryKey key = hklm.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("ProcessorNameString");
                        if (value != null)
                        {
                            _cachedProcessorName = value.ToString().Trim();
                            return _cachedProcessorName;
                        }
                    }
                }
            }
            catch
            {
                // Fallback below if registry read is restricted.
            }

            _cachedProcessorName = "Unknown Processor";
            return _cachedProcessorName;
        }
    }
}
