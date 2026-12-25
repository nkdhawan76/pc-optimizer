using System;
using System.Runtime.InteropServices;

namespace PCOptimizer.System.Memory
{
    /// <summary>
    /// Native Win32 memory status interop via kernel32!GlobalMemoryStatusEx.
    /// Supported on Windows 7 SP1 through Windows 11 (x86 and x64).
    /// </summary>
    internal static class NativeMemoryApi
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        internal struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        internal static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        internal static MEMORYSTATUSEX QueryMemoryStatus()
        {
            MEMORYSTATUSEX status = new MEMORYSTATUSEX();
            status.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));

            if (!GlobalMemoryStatusEx(ref status))
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException("GlobalMemoryStatusEx failed with Win32 error " + err + ".");
            }

            return status;
        }
    }
}
