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
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0 && string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase))
            {
                RunUninstall();
                return;
            }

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

            IDeviceIdentityProvider deviceProvider = new DpapiDeviceIdentityProvider();
            ILicenseTokenStore tokenStore = new DpapiLicenseTokenStore();
            IAccountSessionStore sessionStore = new DpapiAccountSessionStore();

            ILicenseService licenseService = new HttpLicenseService(
                "https://licensing.pcoptimizer.local",
                deviceProvider,
                tokenStore,
                logger,
                7);

            IAccountService accountService = new HttpAccountService(
                "https://licensing.pcoptimizer.local",
                deviceProvider,
                sessionStore,
                logger);

            IFeatureEntitlementService entitlementService = new FeatureEntitlementService(licenseService, sessionStore);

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
                accountService,
                entitlementService,
                logger))
            {
                Application.Run(mainForm);
            }

            logger.Info("Shutdown", "PC Optimizer exited cleanly.");
        }

        private static void RunUninstall()
        {
            DialogResult confirm = MessageBox.Show(
                "Uninstall PC Optimizer from this computer?\r\n\r\nYour personal files will not be touched.",
                "Uninstall PC Optimizer",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                string desktopLink = global::System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "PC Optimizer.lnk");
                if (global::System.IO.File.Exists(desktopLink)) global::System.IO.File.Delete(desktopLink);

                string startMenuDir = global::System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    "PC Optimizer");
                if (global::System.IO.Directory.Exists(startMenuDir)) global::System.IO.Directory.Delete(startMenuDir, true);

                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
                {
                    if (key != null) key.DeleteSubKeyTree("PCOptimizer", false);
                }

                string localDataDir = global::System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PCOptimizer");
                if (global::System.IO.Directory.Exists(localDataDir))
                {
                    DialogResult removeData = MessageBox.Show(
                        "Do you also want to delete your local PC Optimizer logs and settings?\r\n\r\n" + localDataDir + "\r\n\r\nChoose 'No' to keep your settings for future reinstallation.",
                        "Optional: Remove Local App Data",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);
                    if (removeData == DialogResult.Yes)
                    {
                        global::System.IO.Directory.Delete(localDataDir, true);
                    }
                }

                string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                string cmd = string.Format("/c timeout /t 2 /nobreak > nul & rmdir /s /q \"{0}\"", appDir);
                global::System.Diagnostics.Process.Start(new global::System.Diagnostics.ProcessStartInfo("cmd.exe", cmd)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });

                MessageBox.Show("PC Optimizer has been uninstalled.", "Uninstall Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uninstall encountered an error: " + ex.Message, "Uninstall PC Optimizer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
