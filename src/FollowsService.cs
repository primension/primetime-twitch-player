using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;

namespace TwitchBorderless
{
    internal sealed class FollowedChannel
    {
        public string Login = string.Empty;
        public string DisplayName = string.Empty;
        public bool IsLive;
        public long Viewers;
        public string GameName = string.Empty;
    }

    internal sealed class FollowsResult
    {
        public bool NotLoggedIn;
        public string Error;
        public string AccountLogin = string.Empty;
        public List<FollowedChannel> Channels = new List<FollowedChannel>();
    }

    internal sealed class TwitchAuthContext
    {
        public string Token;
        public string DeviceId;
        public string AccountLogin;
    }

    internal sealed class StreamStatus
    {
        public long? Viewers;
        public string Category = string.Empty;
    }

    internal static class FollowsService
    {
        // Public client id/version used by Twitch's own web client. The user's Twitch web session
        // token (auth-token cookie in the app's private WebView2 profile) is sent as OAuth.
        private const string ClientId = "kimne78kx3ncx6brgo4mv6wki5h1ko";
        private const string ClientVersion = "eefcb8d9-8092-4af8-b1ec-23aa5ca5c5a1";
        private const string GqlUrl = "https://gql.twitch.tv/gql";
        private const string SideNavHash = "7984456538921edc68de00b6822e733fb31132d5f2e79818910caf8e7532a85b";
        private const string FallbackDeviceId = "0000000000000000";
        private const int MaxChannels = 100;

        // Legacy query: follows(first: 100) only covers the 100 most recent follows, so it is
        // only used as a fallback if Twitch's SideNav persisted query fails.
        private const string LegacyFollowsQuery =
            "query FollowedChannels($limit: Int!) { user { login follows(first: $limit) { edges { node { login displayName stream { id viewersCount game { name } } } } pageInfo { hasNextPage } } } }";

        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
            }
            HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Client-Id", ClientId);
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
            return client;
        }

        public static async Task<TwitchAuthContext> GetAuthContextAsync(CoreWebView2 core)
        {
            if (core == null)
            {
                return null;
            }
            TwitchAuthContext context = new TwitchAuthContext();
            string[] uris = new string[] { "https://www.twitch.tv", "https://player.twitch.tv", "https://twitch.tv" };
            foreach (string uri in uris)
            {
                try
                {
                    List<CoreWebView2Cookie> cookies = await core.CookieManager.GetCookiesAsync(uri);
                    foreach (CoreWebView2Cookie cookie in cookies)
                    {
                        if (string.IsNullOrEmpty(cookie.Value))
                        {
                            continue;
                        }
                        if (context.Token == null && string.Equals(cookie.Name, "auth-token", StringComparison.OrdinalIgnoreCase))
                        {
                            context.Token = DecodeCookieValue(cookie.Value);
                        }
                        else if (context.DeviceId == null && string.Equals(cookie.Name, "unique_id", StringComparison.OrdinalIgnoreCase))
                        {
                            context.DeviceId = DecodeCookieValue(cookie.Value);
                        }
                        else if (context.AccountLogin == null && string.Equals(cookie.Name, "login", StringComparison.OrdinalIgnoreCase))
                        {
                            context.AccountLogin = DecodeCookieValue(cookie.Value);
                        }
                    }
                }
                catch
                {
                }
                if (context.Token != null && context.DeviceId != null)
                {
                    break;
                }
            }

            if (!string.IsNullOrEmpty(context.Token))
            {
                context.DeviceId = SanitizeDeviceId(context.DeviceId);
                context.AccountLogin = SanitizeLogin(context.AccountLogin);
            }
            return context;
        }

        // Current stream status (viewer count + category/game) for the active channel. Used for
        // the live count in the chat overlay header and the category line in the Following panel.
        // Returns null if not logged in or Twitch does not return stream data.
        public static async Task<StreamStatus> GetStreamStatusAsync(CoreWebView2 core, string channel)
        {
            if (core == null)
            {
                return null;
            }
            string login = SanitizeLogin(channel);
            if (string.IsNullOrEmpty(login))
            {
                return null;
            }
            TwitchAuthContext auth = await GetAuthContextAsync(core);
            if (auth == null || string.IsNullOrEmpty(auth.Token))
            {
                return null;
            }
            string token = auth.Token;
            string deviceId = string.IsNullOrEmpty(auth.DeviceId) ? FallbackDeviceId : auth.DeviceId;
            return await Task.Run(() => FetchStreamStatus(token, deviceId, login));
        }

        public static async Task<long?> GetStreamViewersAsync(CoreWebView2 core, string channel)
        {
            StreamStatus status = await GetStreamStatusAsync(core, channel);
            return status != null ? status.Viewers : null;
        }

        private static StreamStatus FetchStreamStatus(string token, string deviceId, string login)
        {
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["query"] = "query { user(login: \"" + login + "\") { stream { viewersCount game { name } } } }";
                string body = serializer.Serialize(payload);
                HttpStatusCode status;
                string text = SendGql(token, deviceId, body, out status);
                if (status != HttpStatusCode.OK || string.IsNullOrEmpty(text))
                {
                    return null;
                }
                object parsed = serializer.DeserializeObject(text);
                Dictionary<string, object> root = FirstDictionary(parsed);
                if (root == null)
                {
                    return null;
                }
                Dictionary<string, object> data = GetDict(root, "data");
                Dictionary<string, object> user = data != null ? GetDict(data, "user") : null;
                Dictionary<string, object> stream = user != null ? GetDict(user, "stream") : null;
                if (stream == null)
                {
                    return null;
                }
                StreamStatus result = new StreamStatus();
                Dictionary<string, object> game = GetDict(stream, "game");
                if (game != null)
                {
                    result.Category = GetString(game, "name");
                }
                object value = GetValue(stream, "viewersCount");
                if (value != null)
                {
                    if (value is int)
                    {
                        result.Viewers = (int)value;
                    }
                    else if (value is long)
                    {
                        result.Viewers = (long)value;
                    }
                    else
                    {
                        long count;
                        if (long.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                            NumberStyles.Integer, CultureInfo.InvariantCulture, out count))
                        {
                            result.Viewers = count;
                        }
                    }
                }
                return result;
            }
            catch
            {
                return null;
            }
        }

        private static string DecodeCookieValue(string raw)
        {
            string value = (raw ?? string.Empty).Trim();
            try
            {
                value = Uri.UnescapeDataString(value);
            }
            catch
            {
            }
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = value.Substring(1, value.Length - 2);
            }
            return value.Trim();
        }

        private static string SanitizeDeviceId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 64)
            {
                return FallbackDeviceId;
            }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!ok)
                {
                    return FallbackDeviceId;
                }
            }
            return value;
        }

        private static string SanitizeLogin(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 40)
            {
                return string.Empty;
            }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok)
                {
                    return string.Empty;
                }
            }
            return value.ToLowerInvariant();
        }

        // Network call; invoke from a worker thread (Task.Run). Never logs the token.
        public static FollowsResult FetchFollowedChannels(string token, string deviceId)
        {
            FollowsResult result = new FollowsResult();
            if (string.IsNullOrEmpty(token))
            {
                result.NotLoggedIn = true;
                return result;
            }
            if (string.IsNullOrEmpty(deviceId))
            {
                deviceId = FallbackDeviceId;
            }

            string sideNavError = null;
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = 8 * 1024 * 1024;
                string body = serializer.Serialize(BuildSideNavRequest());
                HttpStatusCode status;
                string text = SendGql(token, deviceId, body, out status);
                if (status == HttpStatusCode.Unauthorized || status == HttpStatusCode.Forbidden)
                {
                    result.NotLoggedIn = true;
                    return result;
                }
                if (status != HttpStatusCode.OK)
                {
                    sideNavError = "Twitch returned HTTP " + ((int)status).ToString(CultureInfo.InvariantCulture) + ".";
                }
                else
                {
                    sideNavError = ParseSideNavResponse(text, result);
                }
            }
            catch (TaskCanceledException)
            {
                sideNavError = "The request timed out.";
            }
            catch (OperationCanceledException)
            {
                sideNavError = "The request timed out.";
            }
            catch (HttpRequestException)
            {
                sideNavError = "Could not reach Twitch.";
            }
            catch (Exception ex)
            {
                sideNavError = ex.Message;
            }

            if (result.NotLoggedIn || string.IsNullOrEmpty(sideNavError))
            {
                return result;
            }

            // SideNav failed (for example, Twitch changed its persisted query). Fall back to the
            // legacy follows query so the sidebar still shows live channels from recent follows.
            FollowsResult legacy = FetchLegacyFollows(token, deviceId);
            if (legacy.Error == null)
            {
                return legacy;
            }
            result.Error = sideNavError;
            return result;
        }

        private static object BuildSideNavRequest()
        {
            Dictionary<string, object> rec = new Dictionary<string, object>();
            rec["platform"] = "web";
            rec["clientApp"] = "twilight";
            rec["location"] = "home";
            rec["referrerDomain"] = "player.twitch.tv";
            rec["viewportHeight"] = 452;
            rec["viewportWidth"] = 803;
            rec["channelName"] = null;
            rec["categorySlug"] = null;
            rec["lastChannelName"] = null;
            rec["lastCategorySlug"] = null;
            rec["pageviewContent"] = null;
            rec["pageviewContentType"] = null;
            rec["pageviewLocation"] = "home";
            rec["pageviewMedium"] = null;
            rec["previousPageviewContent"] = null;
            rec["previousPageviewContentType"] = null;
            rec["previousPageviewLocation"] = null;
            rec["previousPageviewMedium"] = null;

            Dictionary<string, object> input = new Dictionary<string, object>();
            input["recommendationContext"] = rec;
            input["followSortOrder"] = "RECS";

            Dictionary<string, object> variables = new Dictionary<string, object>();
            variables["input"] = input;
            variables["creatorAnniversariesFeature"] = true;
            variables["withFreeformTags"] = false;

            Dictionary<string, object> persisted = new Dictionary<string, object>();
            persisted["version"] = 1;
            persisted["sha256Hash"] = SideNavHash;

            Dictionary<string, object> extensions = new Dictionary<string, object>();
            extensions["persistedQuery"] = persisted;

            Dictionary<string, object> op = new Dictionary<string, object>();
            op["operationName"] = "SideNav";
            op["variables"] = variables;
            op["extensions"] = extensions;

            return new object[] { op };
        }

        private static FollowsResult FetchLegacyFollows(string token, string deviceId)
        {
            FollowsResult result = new FollowsResult();
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = 4 * 1024 * 1024;
                Dictionary<string, object> payload = new Dictionary<string, object>();
                payload["query"] = LegacyFollowsQuery;
                Dictionary<string, object> variables = new Dictionary<string, object>();
                variables["limit"] = MaxChannels;
                payload["variables"] = variables;
                string body = serializer.Serialize(payload);
                HttpStatusCode status;
                string text = SendGql(token, deviceId, body, out status);
                if (status == HttpStatusCode.Unauthorized || status == HttpStatusCode.Forbidden)
                {
                    result.NotLoggedIn = true;
                    return result;
                }
                if (status != HttpStatusCode.OK)
                {
                    result.Error = "Twitch returned HTTP " + ((int)status).ToString(CultureInfo.InvariantCulture) + ".";
                    return result;
                }
                ParseLegacyResponse(text, result);
            }
            catch (TaskCanceledException)
            {
                result.Error = "The request timed out.";
            }
            catch (OperationCanceledException)
            {
                result.Error = "The request timed out.";
            }
            catch (HttpRequestException)
            {
                result.Error = "Could not reach Twitch.";
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }
            return result;
        }

        private static string SendGql(string token, string deviceId, string body, out HttpStatusCode status)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, GqlUrl))
            {
                request.Headers.TryAddWithoutValidation("Authorization", "OAuth " + token);
                request.Headers.TryAddWithoutValidation("X-Device-Id", deviceId);
                request.Headers.TryAddWithoutValidation("Client-Version", ClientVersion);
                request.Headers.TryAddWithoutValidation("Referer", "https://www.twitch.tv/");
                request.Headers.TryAddWithoutValidation("Accept-Language", "en-US");
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                using (HttpResponseMessage response = Http.SendAsync(request).GetAwaiter().GetResult())
                {
                    status = response.StatusCode;
                    return response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                }
            }
        }

        private static string ParseSideNavResponse(string text, FollowsResult result)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 8 * 1024 * 1024;
            object parsed = serializer.DeserializeObject(text);
            Dictionary<string, object> root = FirstDictionary(parsed);
            if (root == null)
            {
                return "Twitch returned an empty response.";
            }

            object errorsValue;
            if (root.TryGetValue("errors", out errorsValue))
            {
                string message = ExtractErrorMessage(errorsValue);
                if (message.IndexOf("integrity", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    message = "Twitch rejected the followed-channels request.";
                }
                return string.IsNullOrEmpty(message) ? "Twitch returned an error." : message;
            }

            Dictionary<string, object> data = GetDict(root, "data");
            Dictionary<string, object> sideNav = data != null ? GetDict(data, "sideNav") : null;
            Dictionary<string, object> sections = sideNav != null ? GetDict(sideNav, "sections") : null;
            if (sections == null)
            {
                result.NotLoggedIn = true;
                return null;
            }

            Dictionary<string, object> followedSection = null;
            foreach (object edgeObj in ToList(GetValue(sections, "edges")))
            {
                Dictionary<string, object> edge = edgeObj as Dictionary<string, object>;
                if (edge == null)
                {
                    continue;
                }
                Dictionary<string, object> node = GetDict(edge, "node");
                if (node == null)
                {
                    continue;
                }
                string id = GetString(node, "id").ToLowerInvariant();
                Dictionary<string, object> title = GetDict(node, "title");
                string titleText = title != null ? GetString(title, "fallbackLocalizedTitle").ToLowerInvariant() : string.Empty;
                if (id.IndexOf("followed-channels", StringComparison.Ordinal) >= 0 || titleText.IndexOf("followed", StringComparison.Ordinal) >= 0)
                {
                    followedSection = node;
                    break;
                }
            }

            if (followedSection == null)
            {
                // With a valid logged-in session and X-Device-Id, Twitch returns a Followed
                // Channels section. Its absence means the session is no longer signed in.
                result.NotLoggedIn = true;
                return null;
            }

            Dictionary<string, object> content = GetDict(followedSection, "content");
            List<FollowedChannel> channels = new List<FollowedChannel>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object edgeObj in ToList(content != null ? GetValue(content, "edges") : null))
            {
                Dictionary<string, object> edge = edgeObj as Dictionary<string, object>;
                if (edge == null)
                {
                    continue;
                }
                Dictionary<string, object> node = GetDict(edge, "node");
                if (node == null)
                {
                    continue;
                }
                // In SideNav, live followed channels are Stream nodes with a broadcaster object;
                // offline follows are User nodes and are skipped.
                Dictionary<string, object> broadcaster = GetDict(node, "broadcaster");
                if (broadcaster == null)
                {
                    continue;
                }
                string login = GetString(broadcaster, "login").Trim().ToLowerInvariant();
                if (login.Length == 0 || !seen.Add(login))
                {
                    continue;
                }
                FollowedChannel channel = new FollowedChannel();
                channel.Login = login;
                channel.DisplayName = GetString(broadcaster, "displayName");
                if (channel.DisplayName.Length == 0)
                {
                    channel.DisplayName = login;
                }
                channel.IsLive = true;
                channel.Viewers = GetLong(node, "viewersCount");
                Dictionary<string, object> game = GetDict(node, "game");
                if (game != null)
                {
                    channel.GameName = GetString(game, "name");
                }
                channels.Add(channel);
            }

            SortChannels(channels);
            result.Channels = channels;
            return null;
        }

        private static void ParseLegacyResponse(string text, FollowsResult result)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 4 * 1024 * 1024;
            Dictionary<string, object> root = serializer.DeserializeObject(text) as Dictionary<string, object>;
            if (root == null)
            {
                result.Error = "Twitch returned an empty response.";
                return;
            }

            object errorsValue;
            if (root.TryGetValue("errors", out errorsValue))
            {
                string message = ExtractErrorMessage(errorsValue);
                result.Error = string.IsNullOrEmpty(message) ? "Twitch returned an error." : message;
                return;
            }

            Dictionary<string, object> data = GetDict(root, "data");
            Dictionary<string, object> user = data != null ? GetDict(data, "user") : null;
            if (user == null)
            {
                result.NotLoggedIn = true;
                return;
            }
            result.AccountLogin = GetString(user, "login");

            Dictionary<string, object> follows = GetDict(user, "follows");
            if (follows == null)
            {
                result.Error = "Twitch returned no followed channels.";
                return;
            }

            List<FollowedChannel> channels = new List<FollowedChannel>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (object edgeObj in ToList(GetValue(follows, "edges")))
            {
                Dictionary<string, object> edge = edgeObj as Dictionary<string, object>;
                if (edge == null)
                {
                    continue;
                }
                Dictionary<string, object> node = GetDict(edge, "node");
                if (node == null)
                {
                    continue;
                }
                string login = GetString(node, "login").Trim().ToLowerInvariant();
                if (login.Length == 0 || !seen.Add(login))
                {
                    continue;
                }
                Dictionary<string, object> stream = GetDict(node, "stream");
                if (stream == null)
                {
                    continue;
                }
                FollowedChannel channel = new FollowedChannel();
                channel.Login = login;
                channel.DisplayName = GetString(node, "displayName");
                if (channel.DisplayName.Length == 0)
                {
                    channel.DisplayName = login;
                }
                channel.IsLive = true;
                channel.Viewers = GetLong(stream, "viewersCount");
                Dictionary<string, object> game = GetDict(stream, "game");
                if (game != null)
                {
                    channel.GameName = GetString(game, "name");
                }
                channels.Add(channel);
            }

            SortChannels(channels);
            result.Channels = channels;
        }

        private static void SortChannels(List<FollowedChannel> channels)
        {
            channels.Sort(delegate(FollowedChannel a, FollowedChannel b)
            {
                int viewersCompare = b.Viewers.CompareTo(a.Viewers);
                if (viewersCompare != 0)
                {
                    return viewersCompare;
                }
                return string.Compare(a.DisplayName ?? a.Login, b.DisplayName ?? b.Login, StringComparison.OrdinalIgnoreCase);
            });
        }

        private static Dictionary<string, object> FirstDictionary(object parsed)
        {
            Dictionary<string, object> dict = parsed as Dictionary<string, object>;
            if (dict != null)
            {
                return dict;
            }
            IEnumerable enumerable = parsed as IEnumerable;
            if (enumerable != null && !(parsed is string))
            {
                foreach (object item in enumerable)
                {
                    Dictionary<string, object> first = item as Dictionary<string, object>;
                    if (first != null)
                    {
                        return first;
                    }
                }
            }
            return null;
        }

        private static string ExtractErrorMessage(object errorsValue)
        {
            foreach (object item in ToList(errorsValue))
            {
                Dictionary<string, object> dict = item as Dictionary<string, object>;
                if (dict != null)
                {
                    string message = GetString(dict, "message");
                    if (message.Length > 0)
                    {
                        return message;
                    }
                }
            }
            return string.Empty;
        }

        private static object GetValue(Dictionary<string, object> dict, string key)
        {
            object value;
            if (dict != null && dict.TryGetValue(key, out value))
            {
                return value;
            }
            return null;
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> dict, string key)
        {
            return GetValue(dict, key) as Dictionary<string, object>;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            object value = GetValue(dict, key);
            return value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static long GetLong(Dictionary<string, object> dict, string key)
        {
            object value = GetValue(dict, key);
            if (value == null)
            {
                return 0;
            }
            try
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return 0;
            }
        }

        private static List<object> ToList(object value)
        {
            List<object> list = new List<object>();
            IEnumerable enumerable = value as IEnumerable;
            if (enumerable == null || value is string)
            {
                return list;
            }
            foreach (object item in enumerable)
            {
                list.Add(item);
            }
            return list;
        }
    }
}
