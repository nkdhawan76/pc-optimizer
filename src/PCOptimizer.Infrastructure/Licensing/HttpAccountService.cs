using System;
using System.Collections;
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
    public sealed class HttpAccountService : IAccountService
    {
        private readonly string _baseApiUrl;
        private readonly IDeviceIdentityProvider _deviceProvider;
        private readonly IAccountSessionStore _sessionStore;
        private readonly IAppLogger _logger;
        private AccountSessionState _memorySession;

        public HttpAccountService(
            string baseApiUrl,
            IDeviceIdentityProvider deviceProvider,
            IAccountSessionStore sessionStore,
            IAppLogger logger)
        {
            if (string.IsNullOrWhiteSpace(baseApiUrl)) throw new ArgumentException("Base API URL required.", "baseApiUrl");
            Uri uri;
            if (!Uri.TryCreate(baseApiUrl, UriKind.Absolute, out uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Account API URL must use HTTPS.", "baseApiUrl");
            }
            if (deviceProvider == null) throw new ArgumentNullException("deviceProvider");
            if (sessionStore == null) throw new ArgumentNullException("sessionStore");
            if (logger == null) throw new ArgumentNullException("logger");

            _baseApiUrl = baseApiUrl.TrimEnd('/');
            _deviceProvider = deviceProvider;
            _sessionStore = sessionStore;
            _logger = logger;
            _memorySession = _sessionStore.LoadSession();
        }

        public AccountSessionState GetCurrentSession()
        {
            return _memorySession ?? new AccountSessionState { IsSignedIn = false };
        }

        public Task<AccountOperationResult> RegisterAsync(
            string fullName,
            string email,
            string password,
            string confirmPassword,
            bool acceptTerms,
            CancellationToken ct)
        {
            return Task.Factory.StartNew(delegate
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["fullName"] = fullName;
                    payload["email"] = email;
                    payload["password"] = password;
                    payload["confirmPassword"] = confirmPassword;
                    payload["acceptTerms"] = acceptTerms;

                    Dictionary<string, object> resp = RequestJson("POST", _baseApiUrl + "/api/v1/auth/register", payload, null);
                    string msg = GetString(resp, "message") ?? "Account created.";
                    _logger.Info("AccountService", "Registered new user account.");
                    return new AccountOperationResult { Success = true, Message = msg, Session = GetCurrentSession() };
                }
                catch (Exception ex)
                {
                    _logger.Warning("AccountService", "Account registration failed: " + ex.Message);
                    return new AccountOperationResult { Success = false, Message = ex.Message, Session = GetCurrentSession() };
                }
            }, ct);
        }

        public Task<AccountOperationResult> LoginAsync(string email, string password, bool rememberMe, CancellationToken ct)
        {
            return Task.Factory.StartNew(delegate
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["email"] = email;
                    payload["password"] = password;
                    payload["deviceId"] = _deviceProvider.GetOrCreateDeviceId();

                    Dictionary<string, object> resp = RequestJson("POST", _baseApiUrl + "/api/v1/auth/login", payload, null);
                    string access = GetString(resp, "accessToken");
                    string refresh = GetString(resp, "refreshToken");
                    Dictionary<string, object> userDict = resp != null && resp.ContainsKey("user") ? resp["user"] as Dictionary<string, object> : null;

                    UserAccountProfile profile = ParseProfile(userDict);
                    AccountSessionState state = new AccountSessionState
                    {
                        IsSignedIn = !string.IsNullOrEmpty(access),
                        AccessToken = access,
                        RefreshToken = refresh,
                        RememberMe = rememberMe,
                        User = profile
                    };

                    _memorySession = state;
                    if (rememberMe && state.IsSignedIn)
                    {
                        _sessionStore.SaveSession(state);
                    }
                    else
                    {
                        _sessionStore.ClearSession();
                    }

                    _logger.Info("AccountService", "User signed in (Role=" + (profile != null ? profile.Role : "user") + ").");
                    return new AccountOperationResult { Success = state.IsSignedIn, Message = "Signed in successfully.", Session = state };
                }
                catch (Exception ex)
                {
                    _logger.Warning("AccountService", "Login failed: " + ex.Message);
                    return new AccountOperationResult { Success = false, Message = ex.Message, Session = GetCurrentSession() };
                }
            }, ct);
        }

        public Task LogoutAsync(CancellationToken ct)
        {
            return Task.Factory.StartNew(delegate
            {
                ct.ThrowIfCancellationRequested();
                AccountSessionState current = GetCurrentSession();
                if (current != null && !string.IsNullOrEmpty(current.RefreshToken))
                {
                    try
                    {
                        Dictionary<string, object> payload = new Dictionary<string, object>();
                        payload["refreshToken"] = current.RefreshToken;
                        RequestJson("POST", _baseApiUrl + "/api/v1/auth/logout", payload, null);
                    }
                    catch
                    {
                        // Always clear local session even when offline.
                    }
                }

                _memorySession = new AccountSessionState { IsSignedIn = false };
                _sessionStore.ClearSession();
                _logger.Info("AccountService", "Signed out locally.");
            }, ct);
        }

        public Task<string> ForgotPasswordAsync(string email, CancellationToken ct)
        {
            return Task.Factory.StartNew(delegate
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["email"] = email;
                    Dictionary<string, object> resp = RequestJson("POST", _baseApiUrl + "/api/v1/auth/forgot-password", payload, null);
                    return GetString(resp, "message") ?? "Reset instructions sent if account exists.";
                }
                catch (Exception ex)
                {
                    return "Unable to contact server: " + ex.Message;
                }
            }, ct);
        }

        public Task<IList<SubscriptionPlanInfo>> GetPlansAsync(CancellationToken ct)
        {
            return Task.Factory.StartNew<IList<SubscriptionPlanInfo>>(delegate
            {
                ct.ThrowIfCancellationRequested();
                List<SubscriptionPlanInfo> list = new List<SubscriptionPlanInfo>();
                try
                {
                    Dictionary<string, object> resp = RequestJson("GET", _baseApiUrl + "/api/v1/plans", null, null);
                    if (resp != null && resp.ContainsKey("plans") && resp["plans"] is ArrayList)
                    {
                        ArrayList arr = (ArrayList)resp["plans"];
                        for (int i = 0; i < arr.Count; i++)
                        {
                            Dictionary<string, object> p = arr[i] as Dictionary<string, object>;
                            if (p == null) continue;
                            list.Add(new SubscriptionPlanInfo
                            {
                                Code = GetString(p, "code"),
                                Name = GetString(p, "name"),
                                LicenseType = GetString(p, "licenseType"),
                                PriceUsd = p.ContainsKey("priceUsd") ? Convert.ToDouble(p["priceUsd"], CultureInfo.InvariantCulture) : 0,
                                PriceInr = p.ContainsKey("priceInr") ? Convert.ToDouble(p["priceInr"], CultureInfo.InvariantCulture) : 0,
                                MaxDevices = p.ContainsKey("maxDevices") ? Convert.ToInt32(p["maxDevices"], CultureInfo.InvariantCulture) : 1
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warning("AccountService", "Could not fetch dynamic plans: " + ex.Message);
                }
                return list;
            }, ct);
        }

        public Task<IList<RegisteredDeviceInfo>> GetDevicesAsync(CancellationToken ct)
        {
            return Task.Factory.StartNew<IList<RegisteredDeviceInfo>>(delegate
            {
                ct.ThrowIfCancellationRequested();
                List<RegisteredDeviceInfo> list = new List<RegisteredDeviceInfo>();
                AccountSessionState sess = GetCurrentSession();
                if (!sess.IsSignedIn || string.IsNullOrEmpty(sess.AccessToken)) return list;

                try
                {
                    Dictionary<string, object> resp = RequestJson("GET", _baseApiUrl + "/api/v1/devices", null, sess.AccessToken);
                    if (resp != null && resp.ContainsKey("devices") && resp["devices"] is ArrayList)
                    {
                        ArrayList arr = (ArrayList)resp["devices"];
                        for (int i = 0; i < arr.Count; i++)
                        {
                            Dictionary<string, object> d = arr[i] as Dictionary<string, object>;
                            if (d == null) continue;
                            list.Add(new RegisteredDeviceInfo
                            {
                                ActivationId = GetString(d, "activationId"),
                                DeviceId = GetString(d, "deviceId"),
                                DeviceName = GetString(d, "deviceName"),
                                LicenseType = GetString(d, "licenseType")
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warning("AccountService", "Failed to load devices: " + ex.Message);
                }
                return list;
            }, ct);
        }

        public Task<bool> DeactivateDeviceAsync(string activationOrDeviceId, CancellationToken ct)
        {
            return Task.Factory.StartNew(delegate
            {
                ct.ThrowIfCancellationRequested();
                AccountSessionState sess = GetCurrentSession();
                if (!sess.IsSignedIn || string.IsNullOrEmpty(sess.AccessToken)) return false;

                try
                {
                    RequestJson("DELETE", _baseApiUrl + "/api/v1/devices/" + Uri.EscapeDataString(activationOrDeviceId), null, sess.AccessToken);
                    return true;
                }
                catch
                {
                    return false;
                }
            }, ct);
        }

        private static Dictionary<string, object> RequestJson(string method, string url, Dictionary<string, object> payload, string bearerToken)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            JavaScriptSerializer serializer = new JavaScriptSerializer();

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.UserAgent = "PCOptimizer-Client/0.1";
            req.Timeout = 15000;
            if (!string.IsNullOrEmpty(bearerToken))
            {
                req.Headers.Add("Authorization", "Bearer " + bearerToken);
            }

            if (payload != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(serializer.Serialize(payload));
                req.ContentType = "application/json";
                req.ContentLength = bytes.Length;
                using (Stream rs = req.GetRequestStream()) rs.Write(bytes, 0, bytes.Length);
            }

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream stream = resp.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream))
            {
                return serializer.Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
            }
        }

        private static UserAccountProfile ParseProfile(Dictionary<string, object> dict)
        {
            if (dict == null) return null;
            return new UserAccountProfile
            {
                Id = GetString(dict, "id"),
                FullName = GetString(dict, "fullName"),
                Email = GetString(dict, "email"),
                Role = GetString(dict, "role") ?? "user",
                Status = GetString(dict, "status") ?? "active",
                EmailVerified = dict.ContainsKey("emailVerified") && Convert.ToBoolean(dict["emailVerified"])
            };
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null) return val.ToString();
            return null;
        }
    }
}
