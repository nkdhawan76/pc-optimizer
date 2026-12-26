using System;
using System.Globalization;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Threading;
using LibreHardwareMonitor.Hardware;
using PCOptimizer.Core.Helpers;

namespace SensorSpike
{
    internal sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer)
        {
            computer.Traverse(this);
        }

        public void VisitHardware(IHardware hardware)
        {
            try
            {
                hardware.Update();
                foreach (IHardware sub in hardware.SubHardware)
                {
                    try
                    {
                        sub.Update();
                    }
                    catch
                    {
                        // Ignore subhardware update errors in read-only probe.
                    }
                }
            }
            catch
            {
                // Ignore hardware update errors when driver/admin is unavailable.
            }
        }

        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }

    internal static class Program
    {
        private static int Main(string[] args)
        {
            string outPath = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--out", StringComparison.OrdinalIgnoreCase))
                {
                    outPath = args[i + 1];
                }
            }

            StringBuilder sb = new StringBuilder();
            bool isAdmin = IsAdministrator();
            sb.AppendLine("=== PC Optimizer SensorSpike (LibreHardwareMonitorLib 0.9.6) ===");
            sb.AppendLine("Timestamp (UTC): " + DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            sb.AppendLine("Process Arch: " + (Environment.Is64BitProcess ? "x64" : "x86"));
            sb.AppendLine("Is Administrator: " + isAdmin);
            sb.AppendLine("OS Version: " + Environment.OSVersion.VersionString);
            sb.AppendLine();

            Computer computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMemoryEnabled = true,
                IsMotherboardEnabled = true,
                IsStorageEnabled = true
            };

            try
            {
                computer.Open();
                UpdateVisitor visitor = new UpdateVisitor();
                computer.Accept(visitor);
                Thread.Sleep(1000);
                computer.Accept(visitor);

                foreach (IHardware hw in computer.Hardware)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "[Hardware] {0} (Type={1})", hw.Name, hw.HardwareType));
                    DumpSensors(sb, hw.Sensors, "  ", !isAdmin);

                    foreach (IHardware sub in hw.SubHardware)
                    {
                        sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  [SubHardware] {0} (Type={1})", sub.Name, sub.HardwareType));
                        DumpSensors(sb, sub.Sensors, "    ", !isAdmin);
                    }

                    if (hw.HardwareType == HardwareType.Storage)
                    {
                        DumpStorageSmartInfo(sb, hw);
                    }
                    sb.AppendLine();
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("[ERROR] Computer probe failed: " + ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                try
                {
                    computer.Close();
                }
                catch
                {
                    // Best-effort close.
                }
            }

            string report = sb.ToString();
            Console.WriteLine(report);

            if (!string.IsNullOrWhiteSpace(outPath))
            {
                string dir = Path.GetDirectoryName(outPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(outPath, report, Encoding.UTF8);
                Console.WriteLine("Saved output to: " + outPath);
            }

            return 0;
        }

        private static void DumpSensors(StringBuilder sb, ISensor[] sensors, string indent, bool treatZeroAsUnavailable)
        {
            if (sensors == null || sensors.Length == 0)
            {
                sb.AppendLine(indent + "(No sensors exposed)");
                return;
            }

            for (int i = 0; i < sensors.Length; i++)
            {
                ISensor s = sensors[i];
                string valText = SensorValueSanitizer.FormatSensorValue(
                    s.SensorType.ToString(),
                    s.Value,
                    treatZeroAsUnavailable || s.SensorType == SensorType.Power);
                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}- {1} [{2}]: {3}",
                    indent,
                    s.Name,
                    s.SensorType,
                    valText));
            }
        }

        private static void DumpStorageSmartInfo(StringBuilder sb, IHardware storageHw)
        {
            try
            {
                string fullReport = storageHw.GetReport();
                if (string.IsNullOrWhiteSpace(fullReport))
                {
                    sb.AppendLine("  [SMART] N/A");
                    return;
                }

                string[] lines = fullReport.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                sb.AppendLine("  [Storage Report / SMART Summary (Serials Redacted)]");
                int printed = 0;
                for (int i = 0; i < lines.Length && printed < 20; i++)
                {
                    string sanitized = SensorValueSanitizer.SanitizeSmartReportLine(lines[i]);
                    if (sanitized == null)
                    {
                        continue;
                    }
                    sb.AppendLine("    " + sanitized);
                    printed++;
                }
            }
            catch
            {
                sb.AppendLine("  [SMART] N/A");
            }
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
