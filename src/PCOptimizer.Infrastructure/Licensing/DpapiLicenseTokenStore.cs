using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Infrastructure.Licensing
{
    /// <summary>
    /// Stores signed entitlement tokens locally using Windows DPAPI (CurrentUser scope).
    /// Never stores plaintext licence keys on disk.
    /// </summary>
    public sealed class DpapiLicenseTokenStore : ILicenseTokenStore
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("PCOptimizer.Entitlement.v1");
        private readonly string _tokenFilePath;

        public DpapiLicenseTokenStore()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PCOptimizer",
                "license",
                "entitlement.dat"))
        {
        }

        public DpapiLicenseTokenStore(string tokenFilePath)
        {
            if (string.IsNullOrWhiteSpace(tokenFilePath))
            {
                throw new ArgumentException("Token file path is required.", "tokenFilePath");
            }

            _tokenFilePath = tokenFilePath;
        }

        public LicenseEntitlement LoadEntitlement()
        {
            if (!File.Exists(_tokenFilePath))
            {
                return null;
            }

            try
            {
                byte[] encrypted = File.ReadAllBytes(_tokenFilePath);
                byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
                string json = Encoding.UTF8.GetString(plain);

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                return serializer.Deserialize<LicenseEntitlement>(json);
            }
            catch
            {
                return null;
            }
        }

        public void SaveEntitlement(LicenseEntitlement entitlement)
        {
            if (entitlement == null)
            {
                throw new ArgumentNullException("entitlement");
            }

            string dir = Path.GetDirectoryName(_tokenFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(entitlement);
            byte[] plain = Encoding.UTF8.GetBytes(json);
            byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_tokenFilePath, encrypted);
        }

        public void ClearEntitlement()
        {
            if (File.Exists(_tokenFilePath))
            {
                File.Delete(_tokenFilePath);
            }
        }
    }
}
