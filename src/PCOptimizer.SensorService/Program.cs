using System;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Threading;

namespace PCOptimizer.SensorService
{
    internal sealed class SensorWindowsService : ServiceBase
    {
        private LibreHardwareSensorProvider _provider;
        private SensorPipeServer _server;

        public SensorWindowsService()
        {
            ServiceName = "PCOptimizerSensorService";
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = true;
        }

        protected override void OnStart(string[] args)
        {
            _provider = new LibreHardwareSensorProvider();
            _provider.StartBackgroundRefresh();
            _server = new SensorPipeServer(_provider);
            _server.Start();
        }

        protected override void OnStop()
        {
            if (_server != null)
            {
                _server.Dispose();
                _server = null;
            }
            if (_provider != null)
            {
                _provider.Dispose();
                _provider = null;
            }
        }
    }

    internal static class Program
    {
        private const uint LOAD_LIBRARY_SEARCH_APPLICATION_DIR = 0x00000200;
        private const uint LOAD_LIBRARY_SEARCH_SYSTEM32 = 0x00000800;

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetDefaultDllDirectories(uint DirectoryFlags);

        private static int Main(string[] args)
        {
            HardenDllSearchOrder();

            if (args != null && args.Length > 0 && string.Equals(args[0], "--console", StringComparison.OrdinalIgnoreCase))
            {
                using (LibreHardwareSensorProvider provider = new LibreHardwareSensorProvider())
                using (SensorPipeServer server = new SensorPipeServer(
                    SensorPipeServer.DefaultPipeName,
                    provider,
                    PipeSecurityFactory.CreateCurrentUserTestPipeSecurity()))
                {
                    provider.StartBackgroundRefresh();
                    server.Start();
                    Console.WriteLine("PCOptimizer.SensorService running in console mode on pipe: " + SensorPipeServer.DefaultPipeName);
                    Console.WriteLine("Press Ctrl+C or Enter to stop.");
                    ManualResetEvent exitEvent = new ManualResetEvent(false);
                    Console.CancelKeyPress += delegate(object s, ConsoleCancelEventArgs e)
                    {
                        e.Cancel = true;
                        exitEvent.Set();
                    };
                    if (!Console.IsInputRedirected)
                    {
                        Console.ReadLine();
                    }
                    else
                    {
                        exitEvent.WaitOne();
                    }
                }
                return 0;
            }

            ServiceBase.Run(new SensorWindowsService());
            return 0;
        }

        private static void HardenDllSearchOrder()
        {
            try
            {
                SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_APPLICATION_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32);
            }
            catch
            {
                // Safe fallback on unpatched Windows 7 without KB2533623.
            }
        }
    }
}
