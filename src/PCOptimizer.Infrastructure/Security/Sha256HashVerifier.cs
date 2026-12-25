using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using PCOptimizer.Core.Interfaces;

namespace PCOptimizer.Infrastructure.Security
{
    public sealed class Sha256HashVerifier : IHashVerifier
    {
        public string ComputeSha256(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path must be provided.", "filePath");
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("Target file not found for SHA-256 verification.", filePath);
            }

            using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(stream);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public bool VerifySha256(string filePath, string expectedHexHash)
        {
            if (string.IsNullOrWhiteSpace(expectedHexHash))
            {
                return false;
            }

            string actual = ComputeSha256(filePath);
            return string.Equals(actual, expectedHexHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
