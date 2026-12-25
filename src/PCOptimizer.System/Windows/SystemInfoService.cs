using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Windows
{
    /// <summary>
    /// Reads OS version, build, uptime (GetTickCount64), and 32/64-bit architecture details.
    /// Uses Registry64 view on 64-bit OS so x86 builds report accurate host OS metadata.
    /// </summary>
    public sealed class SystemInfoService : ISystemInfoService
    {
        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public uint BatteryLifeTime;
            public uint BatteryFullLifeTime;
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        public OsArchitectureInfo GetOsArchitectureInfo()
        {
            bool is64Os = Environment.Is64BitOperatingSystem;
            bool is64Proc = Environment.Is64BitProcess;

            string productName = "Windows";
            string buildNumber = Environment.OSVersion.Version.Build.ToString();
            string displayVersion = string.Empty;
            string majorMinorVersion = Environment.OSVersion.Version.ToString();

            try
            {
                RegistryView view = is64Os ? RegistryView.Registry64 : RegistryView.Registry32;
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (RegistryKey key = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        object prodObj = key.GetValue("ProductName");
                        if (prodObj != null)
                        {
                            productName = prodObj.ToString();
                        }

                        object buildObj = key.GetValue("CurrentBuildNumber") ?? key.GetValue("CurrentBuild");
                        if (buildObj != null)
                        {
                            buildNumber = buildObj.ToString();
                        }

                        object dispObj = key.GetValue("DisplayVersion") ?? key.GetValue("ReleaseId");
                        if (dispObj != null)
                        {
                            displayVersion = dispObj.ToString();
                        }

                        object majorObj = key.GetValue("CurrentMajorVersionNumber");
                        object minorObj = key.GetValue("CurrentMinorVersionNumber");
                        if (majorObj != null && minorObj != null)
                        {
                            majorMinorVersion = string.Format("{0}.{1}.{2}", majorObj, minorObj, buildNumber);
                        }
                        else
                        {
                            object curVerObj = key.GetValue("CurrentVersion");
                            if (curVerObj != null)
                            {
                                majorMinorVersion = string.Format("{0}.{1}", curVerObj, buildNumber);
                            }
                        }

                        int numericBuild;
                        if (int.TryParse(buildNumber, out numericBuild) && numericBuild >= 22000 &&
                            productName.StartsWith("Windows 10", StringComparison.OrdinalIgnoreCase))
                        {
                            productName = "Windows 11" + productName.Substring("Windows 10".Length);
                        }
                    }
                }
            }
            catch
            {
                // Fall back to Environment.OSVersion values if registry access fails.
            }

            ulong uptimeMs = GetTickCount64();
            TimeSpan uptime = TimeSpan.FromMilliseconds(uptimeMs);

            bool hasBattery;
            string formFactor;
            string batterySummary;
            DetectPowerAndBattery(out hasBattery, out formFactor, out batterySummary);

            return new OsArchitectureInfo
            {
                WindowsProductName = productName,
                WindowsVersion = majorMinorVersion,
                BuildNumber = buildNumber,
                DisplayVersion = displayVersion,
                Is64BitOperatingSystem = is64Os,
                Is64BitProcess = is64Proc,
                OsArchitectureLabel = is64Os ? "64-bit (x64)" : "32-bit (x86)",
                ProcessArchitectureLabel = is64Proc ? "64-bit (x64)" : "32-bit (x86)",
                MachineName = Environment.MachineName,
                SystemUptime = uptime,
                FormFactor = formFactor,
                HasBattery = hasBattery,
                BatterySummary = batterySummary,
                GpuName = DetectPrimaryGpuName(is64Os)
            };
        }

        private static void DetectPowerAndBattery(out bool hasBattery, out string formFactor, out string batterySummary)
        {
            SYSTEM_POWER_STATUS power;
            if (!GetSystemPowerStatus(out power))
            {
                hasBattery = false;
                formFactor = "Desktop / Unknown";
                batterySummary = "Not available";
                return;
            }

            // BatteryFlag 128 = No system battery; 255 = Unknown status
            if ((power.BatteryFlag & 128) != 0 || power.BatteryFlag == 255)
            {
                hasBattery = false;
                formFactor = "Desktop (AC Power)";
                batterySummary = "No battery detected";
                return;
            }

            hasBattery = true;
            formFactor = "Laptop / Portable";
            string pctText = power.BatteryLifePercent <= 100 ? (power.BatteryLifePercent + "%") : "Unknown";
            string acText = power.ACLineStatus == 1 ? "Plugged in" : "On battery";
            batterySummary = string.Format("{0} ({1})", pctText, acText);
        }

        private static string DetectPrimaryGpuName(bool is64Os)
        {
            try
            {
                RegistryView view = is64Os ? RegistryView.Registry64 : RegistryView.Registry32;
                using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (RegistryKey key = hklm.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}\0000"))
                {
                    if (key != null)
                    {
                        object desc = key.GetValue("DriverDesc");
                        if (desc != null && !string.IsNullOrWhiteSpace(desc.ToString()))
                        {
                            return desc.ToString().Trim();
                        }
                    }
                }
            }
            catch
            {
                // Gracefully fall back if display driver registry key is inaccessible.
            }

            return "Standard Display Adapter";
        }
    }
}
