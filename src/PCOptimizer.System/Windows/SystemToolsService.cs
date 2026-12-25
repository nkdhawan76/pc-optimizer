using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Windows
{
    public sealed class SystemToolsService : ISystemToolsService
    {
        private const string UninstallSubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private readonly IAppLogger _logger;

        public SystemToolsService(IAppLogger logger)
        {
            if (logger == null) throw new ArgumentNullException("logger");
            _logger = logger;
        }

        public IList<InstalledAppItem> GetInstalledApplications()
        {
            Dictionary<string, InstalledAppItem> unique = new Dictionary<string, InstalledAppItem>(StringComparer.OrdinalIgnoreCase);

            ReadUninstallKey(unique, RegistryHive.CurrentUser, RegistryView.Default);
            if (Environment.Is64BitOperatingSystem)
            {
                ReadUninstallKey(unique, RegistryHive.LocalMachine, RegistryView.Registry64);
                ReadUninstallKey(unique, RegistryHive.LocalMachine, RegistryView.Registry32);
            }
            else
            {
                ReadUninstallKey(unique, RegistryHive.LocalMachine, RegistryView.Registry32);
            }

            List<InstalledAppItem> list = new List<InstalledAppItem>(unique.Values);
            list.Sort(delegate(InstalledAppItem a, InstalledAppItem b)
            {
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        public IList<NetworkAdapterItem> GetNetworkAdapters()
        {
            List<NetworkAdapterItem> list = new List<NetworkAdapterItem>();
            NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();

            for (int i = 0; i < nics.Length; i++)
            {
                NetworkInterface nic = nics[i];
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                List<string> ips = new List<string>();
                List<string> dns = new List<string>();

                try
                {
                    IPInterfaceProperties props = nic.GetIPProperties();
                    for (int j = 0; j < props.UnicastAddresses.Count; j++)
                    {
                        if (props.UnicastAddresses[j].Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            ips.Add(props.UnicastAddresses[j].Address.ToString());
                        }
                    }
                    for (int j = 0; j < props.DnsAddresses.Count; j++)
                    {
                        if (props.DnsAddresses[j].AddressFamily == AddressFamily.InterNetwork)
                        {
                            dns.Add(props.DnsAddresses[j].ToString());
                        }
                    }
                }
                catch
                {
                    // Ignore unreadable IP properties.
                }

                string speed = nic.Speed > 0 ? string.Format("{0} Mbps", nic.Speed / 1000000) : "N/A";
                list.Add(new NetworkAdapterItem
                {
                    Name = nic.Name,
                    AdapterType = nic.NetworkInterfaceType.ToString(),
                    Status = nic.OperationalStatus.ToString(),
                    SpeedLabel = speed,
                    IpAddresses = ips.Count > 0 ? string.Join(", ", ips.ToArray()) : "None",
                    DnsServers = dns.Count > 0 ? string.Join(", ", dns.ToArray()) : "None"
                });
            }

            return list;
        }

        public string FlushDnsCache()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("ipconfig.exe", "/flushdns");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process p = Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    string error = p.StandardError.ReadToEnd();
                    p.WaitForExit(10000);
                    _logger.Info("SystemTools", "Executed ipconfig /flushdns.");
                    return string.IsNullOrWhiteSpace(output) ? error : output.Trim();
                }
            }
            catch (Exception ex)
            {
                _logger.Error("SystemTools", "Failed to flush DNS cache.", ex);
                return "Failed to flush DNS cache: " + ex.Message;
            }
        }

        private static void ReadUninstallKey(
            Dictionary<string, InstalledAppItem> target,
            RegistryHive hive,
            RegistryView view)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey key = baseKey.OpenSubKey(UninstallSubKey, false))
                {
                    if (key == null) return;
                    string[] subNames = key.GetSubKeyNames();
                    for (int i = 0; i < subNames.Length; i++)
                    {
                        using (RegistryKey appKey = key.OpenSubKey(subNames[i], false))
                        {
                            if (appKey == null) continue;
                            object sysComp = appKey.GetValue("SystemComponent");
                            if (sysComp is int && (int)sysComp == 1) continue;

                            string name = appKey.GetValue("DisplayName") as string;
                            if (string.IsNullOrWhiteSpace(name)) continue;

                            string version = appKey.GetValue("DisplayVersion") as string ?? string.Empty;
                            string uniqueKey = name.Trim() + "|" + version.Trim();
                            if (target.ContainsKey(uniqueKey)) continue;

                            target[uniqueKey] = new InstalledAppItem
                            {
                                DisplayName = name.Trim(),
                                Publisher = (appKey.GetValue("Publisher") as string ?? "Unknown").Trim(),
                                Version = string.IsNullOrWhiteSpace(version) ? "--" : version.Trim(),
                                InstallDate = (appKey.GetValue("InstallDate") as string ?? "--").Trim(),
                                UninstallString = appKey.GetValue("UninstallString") as string ?? string.Empty
                            };
                        }
                    }
                }
            }
            catch
            {
                // Ignore inaccessible registry hives.
            }
        }
    }
}
