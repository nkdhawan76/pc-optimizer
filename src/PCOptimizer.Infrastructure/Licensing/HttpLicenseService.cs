using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using PCOptimizer.Core.Interfaces;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Infrastructure.Licensing
{
    /// <summary>
    /// HTTPS client for the separate PC Optimizer licensing API.
    /// Contains zero embedded API secrets, enforces TLS 1.2, supports configurable offline grace periods
    /// for cached signed entitlements, and always preserves Free edition functionality.
    /// </summary>
    public sealed class HttpLicenseService : ILicenseService
    {
        private readonly string _baseApiUrl;
        private readonly IDeviceIdentityProvider _deviceProvider;
        private readonly ILicenseTokenStore _tokenStore;
        private readonly IAppLogger _logger;
        private readonly int _defaultOfflineGraceDays;

        public HttpLicenseService(
            string baseApiUrl,
            IDeviceIdentityProvider deviceProvider,
            ILicenseTokenStore tokenStore,
            IAppLogger logger,
            int defaultOfflineGraceDays)
        {
            if (string.IsNullOrWhiteSpace(baseApiUrl)) throw new ArgumentException("Base API URL is required.", "baseApiUrl");
            Uri parsed;
            if (!Uri.TryCreate(baseApiUrl, UriKind.Absolute, out parsed) ||
                !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Licensing API URL must use HTTPS.", "baseApiUrl");
            }
            if (deviceProvider == null) throw new ArgumentNullException("deviceProvider");
            if (tokenStore == null) throw new ArgumentNullException("tokenStore");
            if (logger == null) throw new ArgumentNullException("logger");

            _baseApiUrl = baseApiUrl.TrimEnd('/');
            _deviceProvider = deviceProvider;
            _tokenStore = tokenStore;
            _logger = logger;
            _defaultOfflineGraceDays = defaultOfflineGraceDays > 0 ? defaultOfflineGraceDays : 7;
        }

        public LicenseEntitlement GetCurrentEntitlement()
        {
            string deviceId = _deviceProvider.GetOrCreateDeviceId();
            string deviceName = _deviceProvider.GetDeviceName();

            LicenseEntitlement cached = _tokenStore.LoadEntitlement();
            if (cached == null || string.IsNullOrWhiteSpace(cached.SignedToken))
            {
                return CreateFreeEntitlement(deviceId, deviceName, "Free edition active (offline-ready).");
            }

            if (cached.Status == LicenseStatus.Revoked)
            {
                return CreateFreeEntitlement(deviceId, deviceName, "Cached Pro licence was revoked. Reverted to Free edition.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            if (cached.ExpiresAtUtc.HasValue && cached.ExpiresAtUtc.Value <= nowUtc)
            {
                return new LicenseEntitlement
                {
                    Edition = "Free",
                    LicenseType = cached.LicenseType,
                    Status = LicenseStatus.Expired,
                    ActivatedAtUtc = cached.ActivatedAtUtc,
                    ExpiresAtUtc = cached.ExpiresAtUtc,
                    LastVerifiedUtc = cached.LastVerifiedUtc,
                    DeviceId = deviceId,
                    DeviceName = deviceName,
                    OfflineGraceDays = cached.OfflineGraceDays,
                    Message = "Pro licence expired. Free edition features remain available."
                };
            }

            int graceDays = cached.OfflineGraceDays > 0 ? cached.OfflineGraceDays : _defaultOfflineGraceDays;
            if (cached.LastVerifiedUtc.HasValue && cached.LastVerifiedUtc.Value.AddDays(graceDays) < nowUtc)
            {
                return new LicenseEntitlement
                {
                    Edition = "Free",
                    LicenseType = cached.LicenseType,
                    Status = LicenseStatus.Expired,
                    ActivatedAtUtc = cached.ActivatedAtUtc,
                    ExpiresAtUtc = cached.ExpiresAtUtc,
                    LastVerifiedUtc = cached.LastVerifiedUtc,
                    DeviceId = deviceId,
                    DeviceName = deviceName,
                    OfflineGraceDays = graceDays,
                    Message = "Offline grace period ended. Connect to the internet and validate to resume Pro."
                };
            }

            cached.DeviceId = deviceId;
            cached.DeviceName = deviceName;
            cached.Edition = "Pro";
            return cached;
        }

        public Task<LicenseOperationResult> ActivateAsync(string licenseKey, CancellationToken cancellationToken)
        {
            return SendLicenseRequestAsync("activate", licenseKey, cancellationToken, true);
        }

        public Task<LicenseOperationResult> RestoreAsync(string licenseKey, CancellationToken cancellationToken)
        {
            return SendLicenseRequestAsync("restore", licenseKey, cancellationToken, true);
        }

        public Task<LicenseOperationResult> ValidateAsync(CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                cancellationToken.ThrowIfCancellationRequested();
                LicenseEntitlement current = _tokenStore.LoadEntitlement();
                if (current == null || string.IsNullOrWhiteSpace(current.SignedToken))
                {
                    LicenseEntitlement free = GetCurrentEntitlement();
                    return new LicenseOperationResult { Success = true, Entitlement = free, Message = free.Message };
                }

                try
                {
                    string deviceId = _deviceProvider.GetOrCreateDeviceId();
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["deviceId"] = deviceId;
                    payload["token"] = current.SignedToken;

                    Dictionary<string, object> response = PostJson(_baseApiUrl + "/api/v1/license/validate", payload);
                    LicenseEntitlement updated = ParseEntitlement(response, deviceId, _deviceProvider.GetDeviceName());
                    if (updated.IsProActive)
                    {
                        _tokenStore.SaveEntitlement(updated);
                    }
                    else
                    {
                        _tokenStore.ClearEntitlement();
                    }

                    return new LicenseOperationResult
                    {
                        Success = updated.IsProActive,
                        Entitlement = updated,
                        Message = updated.Message
                    };
                }
                catch (Exception ex)
                {
                    _logger.Warning("Licensing", "Online validation failed; using cached entitlement policy: " + ex.Message);
                    LicenseEntitlement fallback = GetCurrentEntitlement();
                    if (fallback.IsProActive)
                    {
                        fallback.Status = LicenseStatus.OfflineGrace;
                        fallback.Message = "Offline mode: using cached Pro entitlement within grace period.";
                    }
                    return new LicenseOperationResult
                    {
                        Success = fallback.IsProActive,
                        Entitlement = fallback,
                        Message = fallback.Message
                    };
                }
            }, cancellationToken);
        }

        public Task<LicenseOperationResult> DeactivateAsync(CancellationToken cancellationToken)
        {
            return Task.Factory.StartNew(delegate
            {
                cancellationToken.ThrowIfCancellationRequested();
                string deviceId = _deviceProvider.GetOrCreateDeviceId();
                string deviceName = _deviceProvider.GetDeviceName();
                LicenseEntitlement current = _tokenStore.LoadEntitlement();

                if (current != null && !string.IsNullOrWhiteSpace(current.SignedToken))
                {
                    try
                    {
                        Dictionary<string, object> payload = new Dictionary<string, object>();
                        payload["deviceId"] = deviceId;
                        payload["token"] = current.SignedToken;
                        PostJson(_baseApiUrl + "/api/v1/license/deactivate", payload);
                    }
                    catch (Exception ex)
                    {
                        _logger.Warning("Licensing", "Server deactivation request failed (clearing local token anyway): " + ex.Message);
                    }
                }

                _tokenStore.ClearEntitlement();
                LicenseEntitlement free = CreateFreeEntitlement(deviceId, deviceName, "Device deactivated. Free edition active.");
                _logger.Info("Licensing", "Device deactivated locally.");

                return new LicenseOperationResult
                {
                    Success = true,
                    Entitlement = free,
                    Message = free.Message
                };
            }, cancellationToken);
        }

        private Task<LicenseOperationResult> SendLicenseRequestAsync(
            string endpoint,
            string licenseKey,
            CancellationToken cancellationToken,
            bool saveOnSuccess)
        {
            return Task.Factory.StartNew(delegate
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(licenseKey))
                {
                    return new LicenseOperationResult
                    {
                        Success = false,
                        Entitlement = GetCurrentEntitlement(),
                        Message = "Please enter a valid licence key."
                    };
                }

                string deviceId = _deviceProvider.GetOrCreateDeviceId();
                string deviceName = _deviceProvider.GetDeviceName();

                try
                {
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["licenseKey"] = licenseKey.Trim();
                    payload["deviceId"] = deviceId;
                    payload["deviceName"] = deviceName;
                    payload["nonce"] = Guid.NewGuid().ToString("N");
                    payload["timestampUtc"] = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

                    Dictionary<string, object> response = PostJson(_baseApiUrl + "/api/v1/license/" + endpoint, payload);
                    LicenseEntitlement entitlement = ParseEntitlement(response, deviceId, deviceName);

                    if (saveOnSuccess && entitlement.IsProActive && !string.IsNullOrWhiteSpace(entitlement.SignedToken))
                    {
                        _tokenStore.SaveEntitlement(entitlement);
                        _logger.Info("Licensing", "Licence " + endpoint + " succeeded (" + entitlement.LicenseType + ").");
                    }

                    return new LicenseOperationResult
                    {
                        Success = entitlement.IsProActive,
                        Entitlement = entitlement,
                        Message = entitlement.Message
                    };
                }
                catch (Exception ex)
                {
                    _logger.Error("Licensing", "Licence " + endpoint + " failed.", ex);
                    return new LicenseOperationResult
                    {
                        Success = false,
                        Entitlement = GetCurrentEntitlement(),
                        Message = "Licence server unavailable or request rejected (" + ex.Message + "). Free edition remains active."
                    };
                }
            }, cancellationToken);
        }

        private static Dictionary<string, object> PostJson(string url, Dictionary<string, object> payload)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(payload);
            byte[] bodyBytes = Encoding.UTF8.GetBytes(json);

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/json";
            req.ContentLength = bodyBytes.Length;
            req.UserAgent = "PCOptimizer-Client/0.1";
            req.Timeout = 15000;

            using (Stream reqStream = req.GetRequestStream())
            {
                reqStream.Write(bodyBytes, 0, bodyBytes.Length);
            }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream respStream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(respStream))
            {
                string respText = reader.ReadToEnd();
                return serializer.Deserialize<Dictionary<string, object>>(respText);
            }
        }

        private LicenseEntitlement ParseEntitlement(Dictionary<string, object> response, string deviceId, string deviceName)
        {
            if (response == null)
            {
                return CreateFreeEntitlement(deviceId, deviceName, "Invalid server response.");
            }

            string statusStr = GetString(response, "status");
            string typeStr = GetString(response, "licenseType");
            string token = GetString(response, "signedToken");
            string message = GetString(response, "message");
            string activationId = GetString(response, "activationId");

            LicenseType lType = ParseLicenseType(typeStr);
            LicenseStatus lStatus = ParseLicenseStatus(statusStr);

            DateTime? activatedAt = ParseNullableDate(GetString(response, "activatedAtUtc"));
            DateTime? expiresAt = ParseNullableDate(GetString(response, "expiresAtUtc"));
            int graceDays = _defaultOfflineGraceDays;
            if (response.ContainsKey("offlineGraceDays") && response["offlineGraceDays"] != null)
            {
                int parsedGrace;
                if (int.TryParse(response["offlineGraceDays"].ToString(), out parsedGrace) && parsedGrace > 0)
                {
                    graceDays = parsedGrace;
                }
            }

            return new LicenseEntitlement
            {
                Edition = (lStatus == LicenseStatus.Active || lStatus == LicenseStatus.OfflineGrace) ? "Pro" : "Free",
                LicenseType = lType,
                Status = lStatus,
                ActivatedAtUtc = activatedAt,
                ExpiresAtUtc = expiresAt,
                LastVerifiedUtc = DateTime.UtcNow,
                DeviceId = deviceId,
                DeviceName = deviceName,
                ActivationId = activationId,
                SignedToken = token,
                OfflineGraceDays = graceDays,
                Message = message ?? "Status updated."
            };
        }

        private LicenseEntitlement CreateFreeEntitlement(string deviceId, string deviceName, string message)
        {
            return new LicenseEntitlement
            {
                Edition = "Free",
                LicenseType = LicenseType.Free,
                Status = LicenseStatus.Free,
                DeviceId = deviceId,
                DeviceName = deviceName,
                OfflineGraceDays = _defaultOfflineGraceDays,
                Message = message
            };
        }

        private static LicenseType ParseLicenseType(string text)
        {
            if (string.Equals(text, "ProMonthly", StringComparison.OrdinalIgnoreCase)) return LicenseType.ProMonthly;
            if (string.Equals(text, "ProYearly", StringComparison.OrdinalIgnoreCase)) return LicenseType.ProYearly;
            if (string.Equals(text, "ProLifetime", StringComparison.OrdinalIgnoreCase)) return LicenseType.ProLifetime;
            return LicenseType.Free;
        }

        private static LicenseStatus ParseLicenseStatus(string text)
        {
            if (string.Equals(text, "Active", StringComparison.OrdinalIgnoreCase)) return LicenseStatus.Active;
            if (string.Equals(text, "OfflineGrace", StringComparison.OrdinalIgnoreCase)) return LicenseStatus.OfflineGrace;
            if (string.Equals(text, "Expired", StringComparison.OrdinalIgnoreCase)) return LicenseStatus.Expired;
            if (string.Equals(text, "Revoked", StringComparison.OrdinalIgnoreCase)) return LicenseStatus.Revoked;
            return LicenseStatus.Free;
        }

        private static DateTime? ParseNullableDate(string text)
        {
            DateTime dt;
            if (!string.IsNullOrWhiteSpace(text) &&
                DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out dt))
            {
                return dt;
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
