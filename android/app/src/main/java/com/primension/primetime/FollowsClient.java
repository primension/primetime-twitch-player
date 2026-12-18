package com.primension.primetime;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.IOException;
import java.net.URLDecoder;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.TimeUnit;

import okhttp3.MediaType;
import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.RequestBody;
import okhttp3.Response;

/** Twitch GQL helpers: followed live channels, stream status and auth cookies. */
final class FollowsClient {
    private static final String CLIENT_ID = "kimne78kx3ncx6brgo4mv6wki5h1ko";
    private static final String CLIENT_VERSION = "eefcb8d9-8092-4af8-b1ec-23aa5ca5c5a1";
    private static final String GQL_URL = "https://gql.twitch.tv/gql";
    private static final String SIDENAV_HASH = "7984456538921edc68de00b6822e733fb31132d5f2e79818910caf8e7532a85b";
    private static final String FALLBACK_DEVICE_ID = "0000000000000000";
    private static final int MAX_CHANNELS = 100;
    private static final String LEGACY_FOLLOWS_QUERY =
            "query FollowedChannels($limit: Int!) { user { login follows(first: $limit) { edges { node { login displayName stream { id viewersCount game { name } } } } pageInfo { hasNextPage } } } }";
    private static final MediaType JSON = MediaType.parse("application/json; charset=utf-8");

    private static final OkHttpClient HTTP = new OkHttpClient.Builder()
            .connectTimeout(15, TimeUnit.SECONDS)
            .readTimeout(15, TimeUnit.SECONDS)
            .writeTimeout(15, TimeUnit.SECONDS)
            .build();

    private FollowsClient() {
    }

    static final class Auth {
        String token;
        String deviceId;
        String accountLogin;

        boolean isLoggedIn() {
            return token != null && !token.isEmpty();
        }
    }

    static final class Channel {
        String login = "";
        String displayName = "";
        String gameName = "";
        long viewers = 0L;
    }

    static final class FollowsResult {
        boolean notLoggedIn = false;
        String error = null;
        String accountLogin = "";
        List<Channel> channels = new ArrayList<>();
    }

    static final class StreamStatus {
        String displayName = "";
        String category = "";
        Long viewers = null;
        boolean live = false;
    }

    private static final class GqlResponse {
        int code;
        String body;
    }

    // ---------------- cookie parsing ----------------
    static Auth parseCookies(String cookieHeader) {
        Auth auth = new Auth();
        if (cookieHeader != null && !cookieHeader.isEmpty()) {
            String[] parts = cookieHeader.split(";");
            for (String part : parts) {
                String item = part.trim();
                int eq = item.indexOf('=');
                if (eq <= 0) {
                    continue;
                }
                String name = item.substring(0, eq).trim().toLowerCase(Locale.US);
                String value = item.substring(eq + 1).trim();
                if (value.isEmpty()) {
                    continue;
                }
                if (auth.token == null && name.equals("auth-token")) {
                    auth.token = decodeCookieValue(value);
                } else if (auth.deviceId == null && name.equals("unique_id")) {
                    auth.deviceId = decodeCookieValue(value);
                } else if (auth.accountLogin == null && name.equals("login")) {
                    auth.accountLogin = decodeCookieValue(value);
                }
            }
        }
        if (auth.token != null && !auth.token.isEmpty()) {
            auth.deviceId = sanitizeDeviceId(auth.deviceId);
            auth.accountLogin = sanitizeLogin(auth.accountLogin);
        } else {
            auth.token = null;
            auth.deviceId = null;
            auth.accountLogin = null;
        }
        return auth;
    }

    private static String decodeCookieValue(String raw) {
        String value = raw == null ? "" : raw.trim();
        try {
            value = URLDecoder.decode(value, "UTF-8");
        } catch (Exception ignored) {
        }
        if (value.length() >= 2 && value.startsWith("\"") && value.endsWith("\"")) {
            value = value.substring(1, value.length() - 1);
        }
        return value.trim();
    }

    static String sanitizeDeviceId(String value) {
        if (value == null || value.isEmpty() || value.length() > 64) {
            return FALLBACK_DEVICE_ID;
        }
        for (int i = 0; i < value.length(); i++) {
            char c = value.charAt(i);
            boolean ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
            if (!ok) {
                return FALLBACK_DEVICE_ID;
            }
        }
        return value;
    }

    static String sanitizeLogin(String value) {
        if (value == null || value.isEmpty() || value.length() > 40) {
            return "";
        }
        for (int i = 0; i < value.length(); i++) {
            char c = value.charAt(i);
            boolean ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
            if (!ok) {
                return "";
            }
        }
        return value.toLowerCase(Locale.US);
    }

    // ---------------- GQL transport ----------------
    private static GqlResponse sendGql(Auth auth, String body) throws IOException {
        Request.Builder rb = new Request.Builder()
                .url(GQL_URL)
                .post(RequestBody.create(body, JSON))
                .header("Client-Id", CLIENT_ID)
                .header("Client-Version", CLIENT_VERSION)
                .header("Accept", "application/json")
                .header("Referer", "https://www.twitch.tv/")
                .header("Accept-Language", "en-US");
        if (auth != null && auth.token != null && !auth.token.isEmpty()) {
            rb.header("Authorization", "OAuth " + auth.token);
            rb.header("X-Device-Id", sanitizeDeviceId(auth.deviceId));
        }
        try (Response response = HTTP.newCall(rb.build()).execute()) {
            GqlResponse out = new GqlResponse();
            out.code = response.code();
            out.body = response.body() != null ? response.body().string() : "";
            return out;
        }
    }

    // ---------------- stream status (viewers + category) ----------------
    static StreamStatus fetchStreamStatus(Auth auth, String channel) {
        String login = sanitizeLogin(channel);
        if (login.isEmpty()) {
            return null;
        }
        JSONObject payload = new JSONObject();
        try {
            payload.put("query", "query { user(login: \"" + login + "\") { displayName stream { viewersCount game { name } } } }");
        } catch (Exception e) {
            return null;
        }
        String body = payload.toString();
        StreamStatus status = fetchStreamStatusWithAuth(auth, body, login);
        if (status == null && auth != null && auth.isLoggedIn()) {
            // Public GQL still returns viewers/category if the session token is stale.
            status = fetchStreamStatusWithAuth(null, body, login);
        }
        return status;
    }

    private static StreamStatus fetchStreamStatusWithAuth(Auth auth, String body, String login) {
        for (int attempt = 0; attempt < 2; attempt++) {
            try {
                GqlResponse resp = sendGql(auth, body);
                if (resp.code != 200 || resp.body == null || resp.body.isEmpty()) {
                    if (resp.code == 401 || resp.code == 403) {
                        return null;
                    }
                    continue;
                }
                JSONObject root = new JSONObject(resp.body);
                if (root.has("errors")) {
                    continue;
                }
                JSONObject data = root.optJSONObject("data");
                JSONObject user = data != null ? data.optJSONObject("user") : null;
                if (user == null) {
                    continue;
                }
                StreamStatus st = new StreamStatus();
                st.displayName = user.optString("displayName", login);
                if (st.displayName == null || st.displayName.isEmpty()) {
                    st.displayName = login;
                }
                JSONObject stream = user.optJSONObject("stream");
                if (stream != null) {
                    st.live = true;
                    st.viewers = stream.optLong("viewersCount", 0L);
                    JSONObject game = stream.optJSONObject("game");
                    st.category = game != null ? game.optString("name", "") : "";
                }
                return st;
            } catch (Exception ignored) {
            }
        }
        return null;
    }

    // ---------------- followed live channels ----------------
    static FollowsResult fetchFollowedChannels(Auth auth) {
        FollowsResult result = new FollowsResult();
        if (auth == null || !auth.isLoggedIn()) {
            result.notLoggedIn = true;
            return result;
        }
        result.accountLogin = auth.accountLogin == null ? "" : auth.accountLogin;

        String sideError;
        try {
            String body = buildSideNavRequest();
            GqlResponse resp = sendGql(auth, body);
            if (resp.code == 401 || resp.code == 403) {
                result.notLoggedIn = true;
                return result;
            }
            if (resp.code != 200) {
                sideError = "Twitch returned HTTP " + resp.code + ".";
            } else {
                sideError = parseSideNavResponse(resp.body, result);
            }
        } catch (Exception e) {
            sideError = "Could not reach Twitch.";
        }

        if (result.notLoggedIn || sideError == null) {
            return result;
        }

        FollowsResult legacy = fetchLegacyFollows(auth);
        if (legacy.error == null) {
            if (result.accountLogin != null && !result.accountLogin.isEmpty()) {
                legacy.accountLogin = result.accountLogin;
            }
            return legacy;
        }
        result.error = sideError;
        return result;
    }

    private static String buildSideNavRequest() throws Exception {
        JSONObject rec = new JSONObject();
        rec.put("platform", "web");
        rec.put("clientApp", "twilight");
        rec.put("location", "home");
        rec.put("referrerDomain", "player.twitch.tv");
        rec.put("viewportHeight", 452);
        rec.put("viewportWidth", 803);
        String[] nulls = new String[] {
                "channelName", "categorySlug", "lastChannelName", "lastCategorySlug",
                "pageviewContent", "pageviewContentType", "pageviewLocation", "pageviewMedium",
                "previousPageviewContent", "previousPageviewContentType", "previousPageviewLocation",
                "previousPageviewMedium"
        };
        for (String key : nulls) {
            rec.put(key, JSONObject.NULL);
        }
        JSONObject input = new JSONObject();
        input.put("recommendationContext", rec);
        input.put("followSortOrder", "RECS");

        JSONObject variables = new JSONObject();
        variables.put("input", input);
        variables.put("creatorAnniversariesFeature", true);
        variables.put("withFreeformTags", false);

        JSONObject persisted = new JSONObject();
        persisted.put("version", 1);
        persisted.put("sha256Hash", SIDENAV_HASH);
        JSONObject extensions = new JSONObject();
        extensions.put("persistedQuery", persisted);

        JSONObject op = new JSONObject();
        op.put("operationName", "SideNav");
        op.put("variables", variables);
        op.put("extensions", extensions);

        JSONArray arr = new JSONArray();
        arr.put(op);
        return arr.toString();
    }

    private static String parseSideNavResponse(String text, FollowsResult result) {
        try {
            JSONArray root = new JSONArray(text);
            JSONObject first = root.optJSONObject(0);
            if (first == null) {
                return "Twitch returned an empty response.";
            }
            if (first.has("errors")) {
                String message = extractErrorMessage(first.opt("errors"));
                if (message.toLowerCase(Locale.US).contains("integrity")) {
                    message = "Twitch rejected the followed-channels request.";
                }
                return message.isEmpty() ? "Twitch returned an error." : message;
            }
            JSONObject data = first.optJSONObject("data");
            JSONObject sideNav = data != null ? data.optJSONObject("sideNav") : null;
            JSONObject sections = sideNav != null ? sideNav.optJSONObject("sections") : null;
            if (sections == null) {
                result.notLoggedIn = true;
                return null;
            }
            JSONObject followedSection = null;
            JSONArray secEdges = sections.optJSONArray("edges");
            if (secEdges != null) {
                for (int i = 0; i < secEdges.length(); i++) {
                    JSONObject edge = secEdges.optJSONObject(i);
                    JSONObject node = edge != null ? edge.optJSONObject("node") : null;
                    if (node == null) {
                        continue;
                    }
                    String id = node.optString("id", "").toLowerCase(Locale.US);
                    JSONObject title = node.optJSONObject("title");
                    String titleText = title != null ? title.optString("fallbackLocalizedTitle", "").toLowerCase(Locale.US) : "";
                    if (id.contains("followed-channels") || titleText.contains("followed")) {
                        followedSection = node;
                        break;
                    }
                }
            }
            if (followedSection == null) {
                result.notLoggedIn = true;
                return null;
            }
            List<Channel> channels = new ArrayList<>();
            HashSet<String> seen = new HashSet<>();
            JSONObject content = followedSection.optJSONObject("content");
            JSONArray edges = content != null ? content.optJSONArray("edges") : null;
            if (edges != null) {
                for (int i = 0; i < edges.length(); i++) {
                    JSONObject edge = edges.optJSONObject(i);
                    JSONObject node = edge != null ? edge.optJSONObject("node") : null;
                    if (node == null) {
                        continue;
                    }
                    JSONObject broadcaster = node.optJSONObject("broadcaster");
                    if (broadcaster == null) {
                        continue;
                    }
                    String login = broadcaster.optString("login", "").trim().toLowerCase(Locale.US);
                    if (login.isEmpty() || !seen.add(login)) {
                        continue;
                    }
                    Channel ch = new Channel();
                    ch.login = login;
                    ch.displayName = broadcaster.optString("displayName", "");
                    if (ch.displayName.isEmpty()) {
                        ch.displayName = login;
                    }
                    ch.viewers = node.optLong("viewersCount", 0L);
                    JSONObject game = node.optJSONObject("game");
                    ch.gameName = game != null ? game.optString("name", "") : "";
                    channels.add(ch);
                }
            }
            sortChannels(channels);
            result.channels = channels;
            return null;
        } catch (Exception e) {
            return "Twitch returned an invalid response.";
        }
    }

    private static FollowsResult fetchLegacyFollows(Auth auth) {
        FollowsResult result = new FollowsResult();
        try {
            JSONObject payload = new JSONObject();
            payload.put("query", LEGACY_FOLLOWS_QUERY);
            JSONObject variables = new JSONObject();
            variables.put("limit", MAX_CHANNELS);
            payload.put("variables", variables);
            GqlResponse resp = sendGql(auth, payload.toString());
            if (resp.code == 401 || resp.code == 403) {
                result.notLoggedIn = true;
                return result;
            }
            if (resp.code != 200) {
                result.error = "Twitch returned HTTP " + resp.code + ".";
                return result;
            }
            JSONObject root = new JSONObject(resp.body);
            if (root.has("errors")) {
                String message = extractErrorMessage(root.opt("errors"));
                result.error = message.isEmpty() ? "Twitch returned an error." : message;
                return result;
            }
            JSONObject data = root.optJSONObject("data");
            JSONObject user = data != null ? data.optJSONObject("user") : null;
            JSONObject follows = user != null ? user.optJSONObject("follows") : null;
            if (follows == null) {
                result.notLoggedIn = true;
                return result;
            }
            List<Channel> channels = new ArrayList<>();
            HashSet<String> seen = new HashSet<>();
            JSONArray edges = follows.optJSONArray("edges");
            if (edges != null) {
                for (int i = 0; i < edges.length(); i++) {
                    JSONObject edge = edges.optJSONObject(i);
                    JSONObject node = edge != null ? edge.optJSONObject("node") : null;
                    if (node == null) {
                        continue;
                    }
                    JSONObject stream = node.optJSONObject("stream");
                    if (stream == null) {
                        continue;
                    }
                    String login = node.optString("login", "").trim().toLowerCase(Locale.US);
                    if (login.isEmpty() || !seen.add(login)) {
                        continue;
                    }
                    Channel ch = new Channel();
                    ch.login = login;
                    ch.displayName = node.optString("displayName", login);
                    ch.viewers = stream.optLong("viewersCount", 0L);
                    JSONObject game = stream.optJSONObject("game");
                    ch.gameName = game != null ? game.optString("name", "") : "";
                    channels.add(ch);
                }
            }
            sortChannels(channels);
            result.channels = channels;
            result.accountLogin = user != null ? user.optString("login", "") : "";
        } catch (Exception e) {
            result.error = "Could not reach Twitch.";
        }
        return result;
    }

    private static String extractErrorMessage(Object errorsValue) {
        if (errorsValue instanceof JSONArray) {
            JSONArray arr = (JSONArray) errorsValue;
            if (arr.length() > 0) {
                JSONObject first = arr.optJSONObject(0);
                if (first != null) {
                    String msg = first.optString("message", "");
                    if (!msg.isEmpty()) {
                        return msg;
                    }
                }
            }
        }
        return "Twitch returned an error.";
    }

    private static void sortChannels(List<Channel> channels) {
        Collections.sort(channels, new Comparator<Channel>() {
            @Override
            public int compare(Channel a, Channel b) {
                int c = Long.compare(b.viewers, a.viewers);
                if (c != 0) {
                    return c;
                }
                return a.displayName.compareToIgnoreCase(b.displayName);
            }
        });
    }
}
