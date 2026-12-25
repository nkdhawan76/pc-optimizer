using System;
using System.Windows.Forms;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Services;
using PCOptimizer.Infrastructure.Licensing;
using PCOptimizer.Infrastructure.Logging;
using PCOptimizer.Infrastructure.Reports;
using PCOptimizer.Infrastructure.Security;
using PCOptimizer.Infrastructure.Updates;
using PCOptimizer.System.Cleanup;
using PCOptimizer.System.Diagnostics;
using PCOptimizer.System.Memory;
using PCOptimizer.System.Processes;
using PCOptimizer.System.Startup;
using PCOptimizer.System.Storage;
using PCOptimizer.System.Windows;
using PCOptimizer.UI.Forms;

namespace PCOptimizer.UI
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            IAppLogger logger = new FileAppLogger();
            logger.Info("Startup", string.Format(
                "PC Optimizer v0.1.0 starting (Process={0}, OS64={1}).",
                Environment.Is64BitProcess ? "x64" : "x86",
                Environment.Is64BitOperatingSystem));

            Application.ThreadException += delegate(object sender, global::System.Threading.ThreadExceptionEventArgs e)
            {
                logger.Error("UI", "Unhandled UI thread exception.", e.Exception);
                MessageBox.Show(
                    "An unexpected error occurred. Details have been written to the local log.",
                    "PC Optimizer",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                logger.Error("Runtime", "Unhandled domain exception.", ex);
            };

            ICpuMonitorService cpuMonitor = new CpuMonitorService();
            IMemoryMonitorService memoryMonitor = new MemoryMonitorService();
            IDiskMonitorService diskMonitor = new DiskMonitorService();
            ISystemInfoService systemInfo = new SystemInfoService();
            ICleanupHistoryStore cleanupHistory = new CleanupHistoryStore();

            IDashboardService dashboardService = new DashboardService(
                cpuMonitor,
                memoryMonitor,
                diskMonitor,
                systemInfo,
                cleanupHistory,
                logger);

            IJunkCleanerService junkCleanerService = new JunkCleanerService(cleanupHistory, logger);
            IHealthCheckService healthCheckService = new HealthCheckService(
                cpuMonitor,
                memoryMonitor,
                diskMonitor,
                junkCleanerService,
                logger);

            IRamOptimizerService ramOptimizerService = new RamOptimizerService(memoryMonitor, logger);
            IStartupManagerService startupManagerService = new StartupManagerService(logger);
            IDiskAnalyzerService diskAnalyzerService = new DiskAnalyzerService(logger);
            ISystemToolsService systemToolsService = new SystemToolsService(logger);

            IUpdateService updateService = new GitHubReleaseUpdateService(
                "0.1.0",
                new Sha256HashVerifier(),
                new AuthenticodeSignatureVerifier(),
                logger);

            ILicenseService licenseService = new HttpLicenseService(
                "https://licensing.pcoptimizer.local",
                new DpapiDeviceIdentityProvider(),
                new DpapiLicenseTokenStore(),
                logger,
                7);

            using (MainForm mainForm = new MainForm(
                dashboardService,
                healthCheckService,
                junkCleanerService,
                ramOptimizerService,
                startupManagerService,
                diskAnalyzerService,
                diskMonitor,
                systemToolsService,
                updateService,
                licenseService,
                logger))
            {
                Application.Run(mainForm);
            }

            logger.Info("Shutdown", "PC Optimizer exited cleanly.");
        }
    }
}
