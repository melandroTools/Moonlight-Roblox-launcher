// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - Roblox account connection.
//
// Sign-in uses Roblox's official OAuth 2.0 authorization-code flow with PKCE (a public client, no
// client secret). The user signs in on roblox.com in their own browser; Moonlight only receives a
// short-lived authorization code on a loopback address and exchanges it for tokens. Moonlight never
// sees the password and never reads browser or Roblox-client cookies or ".ROBLOSECURITY" values.
// Tokens are stored encrypted with Windows DPAPI (current user only) and can be revoked on sign-out.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace MoonlightLauncher
{
    internal sealed class AccountSession
    {
        public string UserId = "";
        public string UserName = "";
        public string DisplayName = "";
        public string CreatedAt = "";
        public string AccessToken = "";
        public string RefreshToken = "";
        public long ExpiresUtcTicks;

        public bool IsSignedIn { get { return UserId.Length > 0 && RefreshToken.Length > 0; } }
        public bool AccessExpired { get { return DateTime.UtcNow.Ticks >= ExpiresUtcTicks - TimeSpan.FromSeconds(30).Ticks; } }
    }

    internal sealed class PublicProfile
    {
        public string UserId = "";
        public string UserName = "";
        public string DisplayName = "";
        public string Created = "";
        public int Friends = -1;
        public int Followers = -1;
        public int Following = -1;
        public Bitmap Avatar;
    }

    internal static class RobloxHttp
    {
        private static readonly string[] AllowedHosts = new string[] { "apis.roblox.com", "users.roblox.com", "friends.roblox.com", "thumbnails.roblox.com" };

        private static bool HostAllowed(Uri uri)
        {
            if (uri.Scheme != Uri.UriSchemeHttps) return false;
            string host = uri.Host.ToLowerInvariant();
            foreach (string allowed in AllowedHosts) if (host == allowed) return true;
            return host.EndsWith(".rbxcdn.com", StringComparison.Ordinal);
        }

        private static HttpWebRequest Create(string url, string method, string bearer)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || !HostAllowed(uri)) throw new InvalidOperationException("Blocked a request to an unexpected address.");
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = method;
            request.UserAgent = "MoonlightLauncher/2.2 (Windows; unofficial)";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.AllowAutoRedirect = false;
            if (!String.IsNullOrEmpty(bearer)) request.Headers["Authorization"] = "Bearer " + bearer;
            return request;
        }

        private static string Read(HttpWebRequest request)
        {
            try
            {
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    return reader.ReadToEnd();
            }
            catch (WebException ex)
            {
                string body = "";
                try
                {
                    if (ex.Response != null)
                        using (StreamReader reader = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8)) body = reader.ReadToEnd();
                }
                catch { }
                HttpWebResponse bad = ex.Response as HttpWebResponse;
                throw new WebException((bad != null ? (int)bad.StatusCode + " " : "") + Summarize(body, ex.Message), ex);
            }
        }

        private static string Summarize(string body, string fallback)
        {
            try
            {
                Dictionary<string, object> json = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
                object value;
                if (json != null && json.TryGetValue("error_description", out value) && value != null) return Convert.ToString(value);
                if (json != null && json.TryGetValue("error", out value) && value != null) return Convert.ToString(value);
                if (json != null && json.TryGetValue("message", out value) && value != null) return Convert.ToString(value);
            }
            catch { }
            return fallback;
        }

        public static string Get(string url, string bearer)
        {
            return Read(Create(url, "GET", bearer));
        }

        public static string PostForm(string url, Dictionary<string, string> form)
        {
            HttpWebRequest request = Create(url, "POST", null);
            StringBuilder body = new StringBuilder();
            foreach (KeyValuePair<string, string> pair in form)
            {
                if (body.Length > 0) body.Append('&');
                body.Append(Uri.EscapeDataString(pair.Key)).Append('=').Append(Uri.EscapeDataString(pair.Value));
            }
            byte[] bytes = Encoding.UTF8.GetBytes(body.ToString());
            request.ContentType = "application/x-www-form-urlencoded";
            request.ContentLength = bytes.Length;
            using (Stream stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            return Read(request);
        }

        public static string PostJson(string url, string json)
        {
            HttpWebRequest request = Create(url, "POST", null);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            request.ContentType = "application/json";
            request.ContentLength = bytes.Length;
            using (Stream stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
            return Read(request);
        }

        public static byte[] GetBytes(string url)
        {
            HttpWebRequest request = Create(url, "GET", null);
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (MemoryStream memory = new MemoryStream())
            {
                byte[] buffer = new byte[8192];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    memory.Write(buffer, 0, read);
                    if (memory.Length > 2 * 1024 * 1024) throw new InvalidDataException("Image was unexpectedly large.");
                }
                return memory.ToArray();
            }
        }

        public static Dictionary<string, object> Json(string text)
        {
            return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text) ?? new Dictionary<string, object>();
        }
    }

    internal static class TokenVault
    {
        private static readonly string FilePath = Path.Combine(DataPaths.Root, "account.dat");
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Moonlight.Account.v2");

        public static void Save(AccountSession session)
        {
            try
            {
                Directory.CreateDirectory(DataPaths.Root);
                string json = new JavaScriptSerializer().Serialize(session);
                byte[] sealedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(json), Entropy, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(FilePath, sealedBytes);
            }
            catch (Exception ex) { Diagnostics.Write("Could not store the account session securely: " + ex.Message); }
        }

        public static AccountSession Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                byte[] clear = ProtectedData.Unprotect(File.ReadAllBytes(FilePath), Entropy, DataProtectionScope.CurrentUser);
                AccountSession session = new JavaScriptSerializer().Deserialize<AccountSession>(Encoding.UTF8.GetString(clear));
                return session != null && session.IsSignedIn ? session : null;
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Stored account session was unreadable: " + ex.Message);
                return null;
            }
        }

        public static void Clear()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception ex) { Diagnostics.Write("Could not remove the stored session: " + ex.Message); }
        }
    }

    internal static class RobloxOAuth
    {
        public const int Port = 53682;
        public const string RedirectUri = "http://localhost:53682/callback";
        private const string AuthorizeUrl = "https://apis.roblox.com/oauth/v1/authorize";
        private const string TokenUrl = "https://apis.roblox.com/oauth/v1/token";
        private const string UserInfoUrl = "https://apis.roblox.com/oauth/v1/userinfo";
        private const string RevokeUrl = "https://apis.roblox.com/oauth/v1/token/revoke";

        private static HttpListener activeListener;
        private static readonly object Gate = new object();

        private static string Base64Url(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static string RandomToken(int bytes)
        {
            byte[] data = new byte[bytes];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(data);
            return Base64Url(data);
        }

        public static void Cancel()
        {
            lock (Gate)
            {
                if (activeListener != null)
                {
                    try { activeListener.Abort(); } catch { }
                    activeListener = null;
                }
            }
        }

        // Blocking: run on a worker thread. Opens the user's browser to the official Roblox consent page.
        public static AccountSession SignIn(string clientId)
        {
            string verifier = RandomToken(48);
            string challenge;
            using (SHA256 sha = SHA256.Create()) challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            string state = RandomToken(24);

            string url = AuthorizeUrl
                + "?client_id=" + Uri.EscapeDataString(clientId)
                + "&redirect_uri=" + Uri.EscapeDataString(RedirectUri)
                + "&scope=" + Uri.EscapeDataString("openid profile")
                + "&response_type=code"
                + "&code_challenge=" + challenge
                + "&code_challenge_method=S256"
                + "&state=" + state;

            HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:" + Port + "/callback/");
            try { listener.Start(); }
            catch (HttpListenerException ex) { throw new InvalidOperationException("Port " + Port + " is busy or blocked (" + ex.Message + "). Close other sign-in windows and try again."); }
            lock (Gate) { activeListener = listener; }

            string code = null;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                IAsyncResult pending = listener.BeginGetContext(null, null);
                if (!pending.AsyncWaitHandle.WaitOne(TimeSpan.FromMinutes(3))) throw new TimeoutException("Sign-in timed out after 3 minutes.");
                HttpListenerContext context = listener.EndGetContext(pending);
                string error = context.Request.QueryString["error"];
                string returnedState = context.Request.QueryString["state"];
                code = context.Request.QueryString["code"];
                bool good = String.IsNullOrEmpty(error) && !String.IsNullOrEmpty(code) && returnedState == state;
                Respond(context, good);
                if (!String.IsNullOrEmpty(error)) throw new InvalidOperationException("Roblox returned: " + error);
                if (returnedState != state) throw new InvalidOperationException("The sign-in response didn't match this request, so it was ignored.");
                if (String.IsNullOrEmpty(code)) throw new InvalidOperationException("Roblox didn't return an authorization code.");
            }
            finally
            {
                lock (Gate) { activeListener = null; }
                try { listener.Close(); } catch { }
            }

            Dictionary<string, string> form = new Dictionary<string, string>();
            form["grant_type"] = "authorization_code";
            form["code"] = code;
            form["redirect_uri"] = RedirectUri;
            form["client_id"] = clientId;
            form["code_verifier"] = verifier;
            AccountSession session = ReadTokens(RobloxHttp.PostForm(TokenUrl, form), null);
            FillProfile(session);
            return session;
        }

        public static bool Refresh(AccountSession session, string clientId)
        {
            if (session == null || session.RefreshToken.Length == 0 || String.IsNullOrEmpty(clientId)) return false;
            Dictionary<string, string> form = new Dictionary<string, string>();
            form["grant_type"] = "refresh_token";
            form["refresh_token"] = session.RefreshToken;
            form["client_id"] = clientId;
            ReadTokens(RobloxHttp.PostForm(TokenUrl, form), session);
            return true;
        }

        public static void Revoke(AccountSession session, string clientId)
        {
            if (session == null || String.IsNullOrEmpty(session.RefreshToken) || String.IsNullOrEmpty(clientId)) return;
            Dictionary<string, string> form = new Dictionary<string, string>();
            form["token"] = session.RefreshToken;
            form["token_type_hint"] = "refresh_token";
            form["client_id"] = clientId;
            RobloxHttp.PostForm(RevokeUrl, form);
        }

        private static AccountSession ReadTokens(string json, AccountSession into)
        {
            Dictionary<string, object> values = RobloxHttp.Json(json);
            object access, refresh, expires;
            if (!values.TryGetValue("access_token", out access) || access == null) throw new InvalidOperationException("Roblox didn't return an access token.");
            AccountSession session = into ?? new AccountSession();
            session.AccessToken = Convert.ToString(access);
            if (values.TryGetValue("refresh_token", out refresh) && refresh != null) session.RefreshToken = Convert.ToString(refresh);
            double seconds = 900;
            if (values.TryGetValue("expires_in", out expires) && expires != null) Double.TryParse(Convert.ToString(expires, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
            session.ExpiresUtcTicks = DateTime.UtcNow.AddSeconds(seconds).Ticks;
            return session;
        }

        public static void FillProfile(AccountSession session)
        {
            Dictionary<string, object> info = RobloxHttp.Json(RobloxHttp.Get(UserInfoUrl, session.AccessToken));
            object value;
            if (info.TryGetValue("sub", out value) && value != null) session.UserId = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (info.TryGetValue("preferred_username", out value) && value != null) session.UserName = Convert.ToString(value);
            if (info.TryGetValue("nickname", out value) && value != null) session.DisplayName = Convert.ToString(value);
            else if (info.TryGetValue("name", out value) && value != null) session.DisplayName = Convert.ToString(value);
            if (info.TryGetValue("created_at", out value) && value != null) session.CreatedAt = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (session.UserName.Length == 0) session.UserName = session.DisplayName;
            if (!Regex.IsMatch(session.UserId, "^\\d{1,20}$")) throw new InvalidOperationException("Roblox returned an unexpected user ID.");
        }

        private static void Respond(HttpListenerContext context, bool success)
        {
            string accent = success ? "#8b7cff" : "#ff8092";
            string title = success ? "You're connected" : "Sign-in didn't finish";
            string body = success ? "You can close this tab and go back to Moonlight." : "Return to Moonlight and try again.";
            string html = "<!doctype html><meta charset=utf-8><title>Moonlight</title><body style=\"margin:0;height:100vh;display:grid;place-items:center;background:radial-gradient(circle at 30% 20%,#2a2460,#070914 60%);font-family:Segoe UI,sans-serif;color:#f6f8ff\">"
                + "<div style=\"text-align:center;padding:40px 56px;border-radius:28px;background:rgba(255,255,255,.07);border:1px solid rgba(255,255,255,.25);backdrop-filter:blur(24px)\">"
                + "<div style=\"font-size:46px;color:" + accent + "\">&#9790;</div><h1 style=\"margin:8px 0\">" + title + "</h1><p style=\"color:#bdc7de\">" + body + "</p></div>";
            byte[] bytes = Encoding.UTF8.GetBytes(html);
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = bytes.Length;
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.OutputStream.Close();
        }
    }

    // Public, unauthenticated Roblox lookups (the same data anyone can see on a profile page).
    internal static class PublicRoblox
    {
        public static bool ValidUsername(string name) { return Regex.IsMatch(name ?? "", "^[A-Za-z0-9_]{3,20}$"); }

        public static string ResolveUserId(string username)
        {
            if (!ValidUsername(username)) throw new ArgumentException("Roblox usernames are 3-20 letters, numbers or underscores.");
            string json = "{\"usernames\":[\"" + username + "\"],\"excludeBannedUsers\":true}";
            Dictionary<string, object> result = RobloxHttp.Json(RobloxHttp.PostJson("https://users.roblox.com/v1/usernames/users", json));
            object data;
            System.Collections.ArrayList list = result.TryGetValue("data", out data) ? data as System.Collections.ArrayList : null;
            if (list == null || list.Count == 0) throw new InvalidOperationException("No Roblox user with that name.");
            Dictionary<string, object> first = list[0] as Dictionary<string, object>;
            object id;
            if (first == null || !first.TryGetValue("id", out id)) throw new InvalidOperationException("No Roblox user with that name.");
            return Convert.ToString(id, CultureInfo.InvariantCulture);
        }

        private static int Count(string url)
        {
            try
            {
                object value;
                Dictionary<string, object> json = RobloxHttp.Json(RobloxHttp.Get(url, null));
                if (json.TryGetValue("count", out value) && value != null) return Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            catch (Exception ex) { Diagnostics.Write("Count lookup failed: " + ex.Message); }
            return -1;
        }

        public static PublicProfile Fetch(string userId)
        {
            if (!Regex.IsMatch(userId ?? "", "^\\d{1,20}$")) throw new ArgumentException("Invalid user ID.");
            PublicProfile profile = new PublicProfile();
            profile.UserId = userId;
            Dictionary<string, object> user = RobloxHttp.Json(RobloxHttp.Get("https://users.roblox.com/v1/users/" + userId, null));
            object value;
            if (user.TryGetValue("name", out value) && value != null) profile.UserName = Convert.ToString(value);
            if (user.TryGetValue("displayName", out value) && value != null) profile.DisplayName = Convert.ToString(value);
            if (user.TryGetValue("created", out value) && value != null) profile.Created = Convert.ToString(value, CultureInfo.InvariantCulture);
            profile.Friends = Count("https://friends.roblox.com/v1/users/" + userId + "/friends/count");
            profile.Followers = Count("https://friends.roblox.com/v1/users/" + userId + "/followers/count");
            profile.Following = Count("https://friends.roblox.com/v1/users/" + userId + "/followings/count");
            try { profile.Avatar = Headshot(userId); }
            catch (Exception ex) { Diagnostics.Write("Avatar lookup failed: " + ex.Message); }
            return profile;
        }

        private static Bitmap Headshot(string userId)
        {
            string json = RobloxHttp.Get("https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds=" + userId + "&size=150x150&format=Png&isCircular=false", null);
            Dictionary<string, object> result = RobloxHttp.Json(json);
            object data;
            System.Collections.ArrayList list = result.TryGetValue("data", out data) ? data as System.Collections.ArrayList : null;
            if (list == null || list.Count == 0) return null;
            Dictionary<string, object> first = list[0] as Dictionary<string, object>;
            object url;
            if (first == null || !first.TryGetValue("imageUrl", out url) || url == null) return null;
            byte[] bytes = RobloxHttp.GetBytes(Convert.ToString(url));
            using (MemoryStream stream = new MemoryStream(bytes))
            using (Bitmap source = new Bitmap(stream)) return new Bitmap(source);
        }
    }
}
