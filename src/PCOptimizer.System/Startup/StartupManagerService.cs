using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Startup
{
    public sealed class StartupManagerService : IStartupManagerService
    {
        private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedRunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        private readonly IAppLogger _logger;

        public StartupManagerService(IAppLogger logger)
        {
            if (logger == null) throw new ArgumentNullException("logger");
            _logger = logger;
        }

        public IList<StartupEntryItem> GetStartupEntries()
        {
            List<StartupEntryItem> entries = new List<StartupEntryItem>();

            ReadRegistryRunKey(entries, RegistryHive.CurrentUser, RegistryView.Default, true, false, "HKCU Run");
            if (Environment.Is64BitOperatingSystem)
            {
                ReadRegistryRunKey(entries, RegistryHive.LocalMachine, RegistryView.Registry64, false, true, "HKLM Run (64-bit)");
                ReadRegistryRunKey(entries, RegistryHive.LocalMachine, RegistryView.Registry32, false, false, "HKLM Run (32-bit)");
            }
            else
            {
                ReadRegistryRunKey(entries, RegistryHive.LocalMachine, RegistryView.Registry32, false, false, "HKLM Run");
            }

            ReadStartupFolder(entries, Environment.SpecialFolder.Startup, "User Startup Folder");

            entries.Sort(delegate(StartupEntryItem a, StartupEntryItem b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            return entries;
        }

        public bool SetStartupEntryEnabled(StartupEntryItem entry, bool enabled, out string errorMessage)
        {
            errorMessage = null;
            if (entry == null)
            {
                errorMessage = "No startup entry selected.";
                return false;
            }

            if (entry.IsSystemOrSecurity && !enabled)
            {
                errorMessage = "System or security startup entries cannot be disabled.";
                return false;
            }

            if (string.IsNullOrEmpty(entry.RegistrySubKey))
            {
                errorMessage = "Startup folder shortcuts must be managed via Explorer.";
                return false;
            }

            try
            {
                RegistryHive hive = entry.IsUserScope ? RegistryHive.CurrentUser : RegistryHive.LocalMachine;
                RegistryView view = entry.IsUserScope
                    ? RegistryView.Default
                    : (entry.IsRegistry64 ? RegistryView.Registry64 : RegistryView.Registry32);

                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey approvedKey = baseKey.CreateSubKey(ApprovedRunSubKey))
                {
                    if (approvedKey == null)
                    {
                        errorMessage = "Unable to open StartupApproved registry key.";
                        return false;
                    }

                    // Windows StartupApproved format: 12 bytes; byte[0] == 2 (enabled), 3 (disabled)
                    byte[] data = new byte[12];
                    data[0] = enabled ? (byte)2 : (byte)3;
                    approvedKey.SetValue(entry.Name, data, RegistryValueKind.Binary);
                }

                entry.IsEnabled = enabled;
                _logger.Info("StartupManager", string.Format("{0} startup entry '{1}' ({2}).", enabled ? "Enabled" : "Disabled", entry.Name, entry.SourceLocation));
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                errorMessage = "Administrator permission is required to modify system-wide (HKLM) startup entries.";
                return false;
            }
            catch (Exception ex)
            {
                _logger.Error("StartupManager", "Failed to update startup entry '" + entry.Name + "'.", ex);
                errorMessage = ex.Message;
                return false;
            }
        }

        private static void ReadRegistryRunKey(
            IList<StartupEntryItem> list,
            RegistryHive hive,
            RegistryView view,
            bool isUserScope,
            bool isReg64,
            string sourceLabel)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey runKey = baseKey.OpenSubKey(RunSubKey, false))
                {
                    if (runKey == null) return;

                    RegistryKey approvedKey = baseKey.OpenSubKey(ApprovedRunSubKey, false);
                    try
                    {
                        string[] names = runKey.GetValueNames();
                        for (int i = 0; i < names.Length; i++)
                        {
                            string name = names[i];
                            object rawVal = runKey.GetValue(name);
                            if (rawVal == null) continue;

                            string command = rawVal.ToString();
                            string exePath = ExtractExecutablePath(command);
                            string publisher = ReadPublisher(exePath);
                            bool isEnabled = IsApprovedEnabled(approvedKey, name);

                            list.Add(new StartupEntryItem
                            {
                                Name = name,
                                Command = command,
                                ExecutablePath = exePath,
                                Publisher = publisher,
                                SourceLocation = sourceLabel,
                                RegistrySubKey = RunSubKey,
                                IsRegistry64 = isReg64,
                                IsUserScope = isUserScope,
                                IsEnabled = isEnabled,
                                IsSystemOrSecurity = IsSecurityOrSystemEntry(name, publisher, exePath)
                            });
                        }
                    }
                    finally
                    {
                        if (approvedKey != null) approvedKey.Dispose();
                    }
                }
            }
            catch
            {
                // Skip inaccessible registry hives gracefully.
            }
        }

        private static void ReadStartupFolder(IList<StartupEntryItem> list, Environment.SpecialFolder folder, string sourceLabel)
        {
            try
            {
                string dir = Environment.GetFolderPath(folder);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

                string[] files = Directory.GetFiles(dir);
                for (int i = 0; i < files.Length; i++)
                {
                    string f = files[i];
                    if (Path.GetFileName(f).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;

                    list.Add(new StartupEntryItem
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        Command = f,
                        ExecutablePath = f,
                        Publisher = "Startup Shortcut",
                        SourceLocation = sourceLabel,
                        IsUserScope = true,
                        IsEnabled = true,
                        IsSystemOrSecurity = false
                    });
                }
            }
            catch
            {
                // Ignore inaccessible startup folder.
            }
        }

        private static bool IsApprovedEnabled(RegistryKey approvedKey, string name)
        {
            if (approvedKey == null) return true;
            try
            {
                byte[] bytes = approvedKey.GetValue(name) as byte[];
                if (bytes != null && bytes.Length >= 1)
                {
                    // Odd numbers (e.g. 3, 7) indicate disabled in Windows StartupApproved
                    return (bytes[0] % 2) == 0;
                }
            }
            catch
            {
                // Default to enabled if unreadable.
            }
            return true;
        }

        private static string ExtractExecutablePath(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return string.Empty;
            string trimmed = command.Trim();
            if (trimmed.StartsWith("\""))
            {
                int endQuote = trimmed.IndexOf('"', 1);
                if (endQuote > 1) return trimmed.Substring(1, endQuote - 1);
            }
            int exeIdx = trimmed.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIdx > 0) return trimmed.Substring(0, exeIdx + 4);
            return trimmed;
        }

        private static string ReadPublisher(string exePath)
        {
            try
            {
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    FileVersionInfo info = FileVersionInfo.GetVersionInfo(exePath);
                    if (!string.IsNullOrWhiteSpace(info.CompanyName))
                    {
                        return info.CompanyName.Trim();
                    }
                }
            }
            catch
            {
                // Ignore if version info cannot be read.
            }
            return "Unknown Publisher";
        }

        private static bool IsSecurityOrSystemEntry(string name, string publisher, string exePath)
        {
            string combined = string.Format("{0} {1} {2}", name, publisher, exePath).ToLowerInvariant();
            return combined.Contains("securityhealth") ||
                   combined.Contains("windows defender") ||
                   combined.Contains("msmpeng") ||
                   combined.Contains("avast") ||
                   combined.Contains("avg") ||
                   combined.Contains("bitdefender");
        }
    }
}
