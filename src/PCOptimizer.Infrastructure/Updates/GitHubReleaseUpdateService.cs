using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using PCOptimizer.Core.Helpers;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Infrastructure.Updates
{
    /// <summary>
    /// User-initiated GitHub Releases update client.
    /// Enforces HTTPS, official repository asset URLs, downgrade protection, SHA-256 verification, and Authenticode verification.
    /// </summary>
    public sealed class GitHubReleaseUpdateService : IUpdateService
    {
        private const string LatestReleaseApiUrl = "https://api.github.com/repos/nkdhawan76/pc-optimizer/releases/latest";
        private static readonly string[] AllowedDownloadHosts =
        {
            "github.com",
            "objects.githubusercontent.com",
            "release-assets.githubusercontent.com"
        };

        private readonly string _currentVersion;
        private readonly IHashVerifier _hashVerifier;
        private readonly ISignatureVerifier _signatureVerifier;
        private readonly IAppLogger _logger;

        public GitHubReleaseUpdateService(
            string currentVersion,
            IHashVerifier hashVerifier,
            ISignatureVerifier signatureVerifier,
            IAppLogger logger)
        {
            if (string.IsNullOrWhiteSpace(currentVersion)) throw new ArgumentException("Current version is required.", "currentVersion");
            if (hashVerifier == null) throw new ArgumentNullException("hashVerifier");
            if (signatureVerifier == null) throw new ArgumentNullException("signatureVerifier");
            if (logger == null) throw new ArgumentNullException("logger");

            _currentVersion = currentVersion;
            _hashVerifier = hashVerifier;
            _signatureVerifier = signatureVerifier;
            _logger = logger;
        }

        public string CurrentVersion
        {
            get { return _currentVersion; }
        }

        public static bool IsTrustedHttpsAssetUrl(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                return false;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            for (int i = 0; i < AllowedDownloadHosts.Length; i++)
            {
                if (string.Equals(uri.Host, AllowedDownloadHosts[i], StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
                    {
                        return uri.AbsolutePath.StartsWith("/nkdhawan76/pc-optimizer/", StringComparison.OrdinalIgnoreCase);
                    }
                    return true;
                }
            }

            return false;
        }

        public Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                cancellationToken.ThrowIfCancellationRequested();
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                _logger.Info("UpdateService", "Checking GitHub Releases for latest stable version.");
                string json;
                try
                {
                    json = DownloadString(LatestReleaseApiUrl);
                }
                catch (WebException wex)
                {
                    HttpWebResponse httpResp = wex.Response as HttpWebResponse;
                    if (httpResp != null && httpResp.StatusCode == HttpStatusCode.NotFound)
                    {
                        return new UpdateCheckResult
                        {
                            CurrentVersion = _currentVersion,
                            IsUpdateAvailable = false,
                            Message = "No published releases found on GitHub yet. You are running v" + _currentVersion + "."
                        };
                    }
                    throw;
                }
                UpdateReleaseInfo release = ParseLatestRelease(json);

                if (release == null || string.IsNullOrWhiteSpace(release.Version))
                {
                    return new UpdateCheckResult
                    {
                        CurrentVersion = _currentVersion,
                        IsUpdateAvailable = false,
                        Message = "No published release found."
                    };
                }

                int cmp = SemanticVersionComparer.Compare(release.Version, _currentVersion);
                if (cmp < 0)
                {
                    _logger.Warning("UpdateService", "Blocked downgrade from " + _currentVersion + " to " + release.Version);
                    return new UpdateCheckResult
                    {
                        CurrentVersion = _currentVersion,
                        IsUpdateAvailable = false,
                        IsDowngradeBlocked = true,
                        LatestRelease = release,
                        Message = "Latest release (" + release.Version + ") is older than installed version (" + _currentVersion + "). Downgrade blocked."
                    };
                }

                if (cmp == 0)
                {
                    return new UpdateCheckResult
                    {
                        CurrentVersion = _currentVersion,
                        IsUpdateAvailable = false,
                        LatestRelease = release,
                        Message = "You are running the latest version (" + _currentVersion + ")."
                    };
                }

                return new UpdateCheckResult
                {
                    CurrentVersion = _currentVersion,
                    IsUpdateAvailable = true,
                    LatestRelease = release,
                    Message = "Update available: " + release.Version
                };
            }, cancellationToken);
        }

        public Task<string> DownloadAndVerifyUpdateAsync(
            UpdateReleaseInfo release,
            string destinationDirectory,
            string expectedPublisherSubstring,
            IProgress<int> progress,
            CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                if (release == null) throw new ArgumentNullException("release");
                if (string.IsNullOrWhiteSpace(destinationDirectory)) throw new ArgumentException("Destination directory required.", "destinationDirectory");
                if (!IsTrustedHttpsAssetUrl(release.InstallerDownloadUrl))
                {
                    throw new InvalidOperationException("Rejected untrusted installer download URL.");
                }

                if (!Directory.Exists(destinationDirectory))
                {
                    Directory.CreateDirectory(destinationDirectory);
                }

                string safeName = Path.GetFileName(release.InstallerFileName);
                string targetPath = Path.Combine(destinationDirectory, safeName);
                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                }

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                _logger.Info("UpdateService", "Downloading update package: " + safeName);

                DownloadFileWithProgress(release.InstallerDownloadUrl, targetPath, progress, cancellationToken);

                string expectedSha = release.ExpectedSha256;
                if (string.IsNullOrWhiteSpace(expectedSha) && !string.IsNullOrWhiteSpace(release.ChecksumsDownloadUrl))
                {
                    if (!IsTrustedHttpsAssetUrl(release.ChecksumsDownloadUrl))
                    {
                        File.Delete(targetPath);
                        throw new InvalidOperationException("Rejected untrusted checksums URL.");
                    }

                    string checksumsText = DownloadString(release.ChecksumsDownloadUrl);
                    expectedSha = ExtractSha256ForFile(checksumsText, safeName);
                }

                if (string.IsNullOrWhiteSpace(expectedSha) || !_hashVerifier.VerifySha256(targetPath, expectedSha))
                {
                    File.Delete(targetPath);
                    throw new InvalidOperationException("SHA-256 verification failed for downloaded update package.");
                }

                SignatureVerificationResult sig = _signatureVerifier.VerifyFileSignature(targetPath, expectedPublisherSubstring);
                if (!sig.IsValid)
                {
                    File.Delete(targetPath);
                    throw new InvalidOperationException("Digital signature verification failed: " + sig.ErrorMessage);
                }

                _logger.Info("UpdateService", "Update package verified (SHA-256 + Authenticode): " + safeName);
                return targetPath;
            }, cancellationToken);
        }

        private static string DownloadString(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "PCOptimizer-Updater/0.1";
            req.Accept = "application/vnd.github+json";
            req.Timeout = 15000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }

        private static void DownloadFileWithProgress(string url, string destinationPath, IProgress<int> progress, CancellationToken ct)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "PCOptimizer-Updater/0.1";
            req.Timeout = 30000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream responseStream = resp.GetResponseStream())
            using (FileStream fileStream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                long total = resp.ContentLength;
                byte[] buffer = new byte[16384];
                long received = 0;
                int read;

                while ((read = responseStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    fileStream.Write(buffer, 0, read);
                    received += read;
                    if (progress != null && total > 0)
                    {
                        int pct = (int)Math.Min(100L, (received * 100L) / total);
                        progress.Report(pct);
                    }
                }
            }
        }

        private static UpdateReleaseInfo ParseLatestRelease(string json)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
            if (root == null) return null;

            string tag = GetString(root, "tag_name");
            string body = GetString(root, "body");
            string archToken = Environment.Is64BitOperatingSystem ? "x64" : "x86";
            string installerUrl = null;
            string installerName = null;
            string checksumsUrl = null;

            if (root.ContainsKey("assets") && root["assets"] is ArrayList)
            {
                ArrayList assets = (ArrayList)root["assets"];
                for (int i = 0; i < assets.Count; i++)
                {
                    Dictionary<string, object> asset = assets[i] as Dictionary<string, object>;
                    if (asset == null) continue;

                    string name = GetString(asset, "name");
                    string url = GetString(asset, "browser_download_url");
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(url)) continue;

                    if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                    {
                        checksumsUrl = url;
                    }
                    else if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                             name.IndexOf(archToken, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        installerName = name;
                        installerUrl = url;
                    }
                }
            }

            DateTime publishedUtc = DateTime.UtcNow;
            string publishedStr = GetString(root, "published_at");
            DateTime parsedDate;
            if (DateTime.TryParse(publishedStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out parsedDate))
            {
                publishedUtc = parsedDate;
            }

            return new UpdateReleaseInfo
            {
                TagName = tag,
                Version = tag != null ? tag.TrimStart('v', 'V') : string.Empty,
                ReleaseNotes = body ?? string.Empty,
                InstallerFileName = installerName,
                InstallerDownloadUrl = installerUrl,
                ChecksumsDownloadUrl = checksumsUrl,
                PublishedAtUtc = publishedUtc,
                IsPrerelease = root.ContainsKey("prerelease") && Convert.ToBoolean(root["prerelease"])
            };
        }

        private static string ExtractSha256ForFile(string checksumsText, string fileName)
        {
            if (string.IsNullOrWhiteSpace(checksumsText) || string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            string[] lines = checksumsText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                {
                    int space = line.IndexOf(' ');
                    if (space > 0)
                    {
                        return line.Substring(0, space).Trim();
                    }
                }
            }

            return null;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                return val.ToString();
            }
            return null;
        }
    }
}
