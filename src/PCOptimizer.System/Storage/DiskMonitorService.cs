using System;
using System.Collections.Generic;
using System.IO;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.System.Storage
{
    public sealed class DiskMonitorService : IDiskMonitorService
    {
        public IList<DiskInfo> GetFixedDisks()
        {
            List<DiskInfo> result = new List<DiskInfo>();
            DriveInfo[] drives = DriveInfo.GetDrives();

            for (int i = 0; i < drives.Length; i++)
            {
                DriveInfo drive = drives[i];
                if (drive.DriveType != DriveType.Fixed)
                {
                    continue;
                }

                try
                {
                    if (!drive.IsReady)
                    {
                        continue;
                    }

                    long total = drive.TotalSize;
                    long available = drive.AvailableFreeSpace;
                    long used = total >= available ? total - available : 0;
                    double percent = total > 0 ? Math.Round((double)used / total * 100.0, 1) : 0.0;

                    result.Add(new DiskInfo
                    {
                        Name = drive.Name,
                        VolumeLabel = string.IsNullOrEmpty(drive.VolumeLabel) ? "Local Disk" : drive.VolumeLabel,
                        DriveFormat = drive.DriveFormat,
                        TotalSizeBytes = total,
                        AvailableFreeSpaceBytes = available,
                        UsedSpaceBytes = used,
                        UsagePercent = percent
                    });
                }
                catch (IOException)
                {
                    // Skip temporarily unavailable drives.
                }
                catch (UnauthorizedAccessException)
                {
                    // Skip inaccessible drives.
                }
            }

            return result;
        }
    }
}
