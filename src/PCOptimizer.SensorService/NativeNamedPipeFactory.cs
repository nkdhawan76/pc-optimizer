using System;
using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PCOptimizer.SensorService
{
    /// <summary>
    /// Creates named pipe instances via Win32 CreateNamedPipeW so FILE_FLAG_FIRST_PIPE_INSTANCE
    /// and PIPE_REJECT_REMOTE_CLIENTS can be enforced in .NET Framework 4.8.
    /// </summary>
    public static class NativeNamedPipeFactory
    {
        private const uint PIPE_ACCESS_DUPLEX = 0x00000003;
        private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        private const uint FILE_FLAG_FIRST_PIPE_INSTANCE = 0x00080000;

        private const uint PIPE_TYPE_BYTE = 0x00000000;
        private const uint PIPE_READMODE_BYTE = 0x00000000;
        private const uint PIPE_WAIT = 0x00000000;
        private const uint PIPE_REJECT_REMOTE_CLIENTS = 0x00000008;

        private const int ERROR_INVALID_PARAMETER = 87;

        [StructLayout(LayoutKind.Sequential)]
        private struct SECURITY_ATTRIBUTES
        {
            public int nLength;
            public IntPtr lpSecurityDescriptor;
            [MarshalAs(UnmanagedType.Bool)]
            public bool bInheritHandle;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafePipeHandle CreateNamedPipeW(
            string lpName,
            uint dwOpenMode,
            uint dwPipeMode,
            uint nMaxInstances,
            uint nOutBufferSize,
            uint nInBufferSize,
            uint nDefaultTimeOut,
            ref SECURITY_ATTRIBUTES lpSecurityAttributes);

        public static NamedPipeServerStream CreateServerInstance(
            string pipeName,
            int maxInstances,
            bool isFirstInstance,
            PipeSecurity security)
        {
            if (string.IsNullOrWhiteSpace(pipeName)) throw new ArgumentNullException("pipeName");
            if (security == null) throw new ArgumentNullException("security");

            string fullName = @"\\.\pipe\" + pipeName;
            uint openMode = PIPE_ACCESS_DUPLEX | FILE_FLAG_OVERLAPPED;
            if (isFirstInstance)
            {
                openMode |= FILE_FLAG_FIRST_PIPE_INSTANCE;
            }

            uint pipeMode = PIPE_TYPE_BYTE | PIPE_READMODE_BYTE | PIPE_WAIT | PIPE_REJECT_REMOTE_CLIENTS;
            byte[] sdBytes = security.GetSecurityDescriptorBinaryForm();
            GCHandle pinnedSd = GCHandle.Alloc(sdBytes, GCHandleType.Pinned);
            try
            {
                SECURITY_ATTRIBUTES sa = new SECURITY_ATTRIBUTES
                {
                    nLength = Marshal.SizeOf(typeof(SECURITY_ATTRIBUTES)),
                    lpSecurityDescriptor = pinnedSd.AddrOfPinnedObject(),
                    bInheritHandle = false
                };

                SafePipeHandle handle = CreateNamedPipeW(
                    fullName,
                    openMode,
                    pipeMode,
                    (uint)maxInstances,
                    65536,
                    4096,
                    0,
                    ref sa);

                if (handle.IsInvalid)
                {
                    int err = Marshal.GetLastWin32Error();
                    handle.Dispose();
                    if (err == ERROR_INVALID_PARAMETER)
                    {
                        // Safe fallback for legacy OS builds without PIPE_REJECT_REMOTE_CLIENTS;
                        // explicit Deny NETWORK DACL still blocks remote SMB clients.
                        uint fallbackMode = PIPE_TYPE_BYTE | PIPE_READMODE_BYTE | PIPE_WAIT;
                        handle = CreateNamedPipeW(
                            fullName,
                            openMode,
                            fallbackMode,
                            (uint)maxInstances,
                            65536,
                            4096,
                            0,
                            ref sa);
                        if (handle.IsInvalid)
                        {
                            int fallbackErr = Marshal.GetLastWin32Error();
                            handle.Dispose();
                            throw new Win32Exception(fallbackErr);
                        }
                    }
                    else
                    {
                        throw new Win32Exception(err);
                    }
                }

                return new NamedPipeServerStream(PipeDirection.InOut, true, false, handle);
            }
            finally
            {
                pinnedSd.Free();
            }
        }
    }
}
