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
    /// Stores authenticated user session tokens locally using Windows DPAPI (CurrentUser scope).
    /// </summary>
    public sealed class DpapiAccountSessionStore : IAccountSessionStore
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("PCOptimizer.AccountSession.v1");
        private readonly string _sessionFilePath;

        public DpapiAccountSessionStore()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PCOptimizer",
                "license",
                "session.dat"))
        {
        }

        public DpapiAccountSessionStore(string sessionFilePath)
        {
            if (string.IsNullOrWhiteSpace(sessionFilePath))
            {
                throw new ArgumentException("Session file path is required.", "sessionFilePath");
            }
            _sessionFilePath = sessionFilePath;
        }

        public AccountSessionState LoadSession()
        {
            if (!File.Exists(_sessionFilePath))
            {
                return new AccountSessionState { IsSignedIn = false };
            }

            try
            {
                byte[] encrypted = File.ReadAllBytes(_sessionFilePath);
                byte[] plain = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
                string json = Encoding.UTF8.GetString(plain);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                AccountSessionState state = serializer.Deserialize<AccountSessionState>(json);
                return state ?? new AccountSessionState { IsSignedIn = false };
            }
            catch
            {
                return new AccountSessionState { IsSignedIn = false };
            }
        }

        public void SaveSession(AccountSessionState session)
        {
            if (session == null) throw new ArgumentNullException("session");

            string dir = Path.GetDirectoryName(_sessionFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(session);
            byte[] plain = Encoding.UTF8.GetBytes(json);
            byte[] encrypted = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_sessionFilePath, encrypted);
        }

        public void ClearSession()
        {
            if (File.Exists(_sessionFilePath))
            {
                File.Delete(_sessionFilePath);
            }
        }
    }
}
