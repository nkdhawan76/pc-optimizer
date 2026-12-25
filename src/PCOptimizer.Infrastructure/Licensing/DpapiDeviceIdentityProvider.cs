using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PCOptimizer.Core.Interfaces;

namespace PCOptimizer.Infrastructure.Licensing
{
    /// <summary>
    /// Generates and persists a privacy-conscious installation-scoped device ID protected by Windows DPAPI.
    /// Does not rely on MAC addresses or hardware serials that break across normal hardware upgrades.
    /// </summary>
    public sealed class DpapiDeviceIdentityProvider : IDeviceIdentityProvider
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("PCOptimizer.DeviceId.v1");
        private readonly string _deviceFilePath;

        public DpapiDeviceIdentityProvider()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PCOptimizer",
                "license",
                "device.dat"))
        {
        }

        public DpapiDeviceIdentityProvider(string deviceFilePath)
        {
            if (string.IsNullOrWhiteSpace(deviceFilePath))
            {
                throw new ArgumentException("Device file path is required.", "deviceFilePath");
            }

            _deviceFilePath = deviceFilePath;
        }

        public string GetOrCreateDeviceId()
        {
            if (File.Exists(_deviceFilePath))
            {
                try
                {
                    byte[] protectedBytes = File.ReadAllBytes(_deviceFilePath);
                    byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
                    string existing = Encoding.UTF8.GetString(plainBytes).Trim();
                    Guid parsed;
                    if (Guid.TryParse(existing, out parsed))
                    {
                        return parsed.ToString("D");
                    }
                }
                catch
                {
                    // Regenerate if DPAPI decryption fails (e.g., corrupted file).
                }
            }

            string newId = Guid.NewGuid().ToString("D");
            SaveDeviceId(newId);
            return newId;
        }

        public string GetDeviceName()
        {
            return Environment.MachineName;
        }

        public void ResetDeviceId()
        {
            if (File.Exists(_deviceFilePath))
            {
                File.Delete(_deviceFilePath);
            }
        }

        private void SaveDeviceId(string deviceId)
        {
            string dir = Path.GetDirectoryName(_deviceFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            byte[] plainBytes = Encoding.UTF8.GetBytes(deviceId);
            byte[] protectedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_deviceFilePath, protectedBytes);
        }
    }
}
