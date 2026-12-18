package com.primension.primetime;

import android.graphics.Color;
import android.os.Handler;
import android.os.Looper;

import java.util.Locale;
import java.util.Random;
import java.util.concurrent.TimeUnit;

import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.Response;
import okhttp3.WebSocket;
import okhttp3.WebSocketListener;

/** Reads and sends Twitch chat over the IRC WebSocket (anonymous read or OAuth login). */
final class ChatClient {
    interface Listener {
        void onChatMessage(ChatMessage message);
        void onChatState(String status, boolean connected, boolean authenticated);
    }

    static final class ChatMessage {
        String user;
        String text;
        int color;
        String time;
    }

    private static final String IRC_URL = "wss://irc-ws.chat.twitch.tv:443";
    private final OkHttpClient http = new OkHttpClient.Builder()
            .connectTimeout(10, TimeUnit.SECONDS)
            .readTimeout(0, TimeUnit.SECONDS)
            .pingInterval(20, TimeUnit.SECONDS)
            .build();
    private final Handler main = new Handler(Looper.getMainLooper());
    private final Random random = new Random();
    private final Listener listener;

    private WebSocket socket;
    private String channel = "";
    private String token = null;
    private String login = null;
    private boolean manualClose = false;
    private boolean joined = false;
    private boolean authRetryDone = false;
    private int reconnectAttempt = 0;
    private Runnable reconnectTask;

    ChatClient(Listener listener) {
        this.listener = listener;
    }

    boolean isAuthenticated() {
        return token != null && !token.isEmpty() && login != null && !login.isEmpty();
    }

    void connect(String newChannel, FollowsClient.Auth auth) {
        String ch = newChannel == null ? "" : newChannel.trim().toLowerCase(Locale.US);
        cancelReconnect();
        manualClose = true;
        closeSocket();
        manualClose = false;
        channel = ch;
        token = null;
        login = null;
        if (auth != null && auth.isLoggedIn() && auth.accountLogin != null && !auth.accountLogin.isEmpty()) {
            token = cleanToken(auth.token);
            login = auth.accountLogin.trim().toLowerCase(Locale.US);
        }
        authRetryDone = false;
        reconnectAttempt = 0;
        joined = false;
        if (!channel.isEmpty()) {
            openSocket();
        }
    }

    void close() {
        manualClose = true;
        cancelReconnect();
        closeSocket();
        joined = false;
    }

    boolean sendMessage(String text) {
        String message = sanitizeMessage(text);
        if (message.isEmpty() || channel.isEmpty()) {
            return false;
        }
        WebSocket ws = socket;
        if (ws == null || !joined || token == null || login == null) {
            return false;
        }
        boolean ok = ws.send("PRIVMSG #" + channel + " :" + message);
        if (!ok) {
            scheduleReconnect();
        }
        return ok;
    }

    private static String cleanToken(String raw) {
        String t = raw == null ? "" : raw.trim();
        if (t.toLowerCase(Locale.US).startsWith("oauth:")) {
            t = t.substring(6);
        }
        return t;
    }

    private static String sanitizeMessage(String raw) {
        if (raw == null) {
            return "";
        }
        String msg = raw.replace('\r', ' ').replace('\n', ' ').trim();
        if (msg.length() > 500) {
            msg = msg.substring(0, 500);
        }
        return msg;
    }

    private void closeSocket() {
        WebSocket ws = socket;
        socket = null;
        if (ws != null) {
            try {
                ws.close(1000, "bye");
            } catch (Exception ignored) {
            }
        }
    }

    private void cancelReconnect() {
        if (reconnectTask != null) {
            main.removeCallbacks(reconnectTask);
            reconnectTask = null;
        }
    }

    private void reconnectNow(long delayMs) {
        cancelReconnect();
        joined = false;
        socket = null;
        final Runnable task = new Runnable() {
            @Override
            public void run() {
                openSocket();
            }
        };
        reconnectTask = task;
        main.postDelayed(new Runnable() {
            @Override
            public void run() {
                if (reconnectTask == task) {
                    reconnectTask = null;
                    openSocket();
                }
            }
        }, Math.max(0L, delayMs));
    }

    private void scheduleReconnect() {
        if (manualClose || channel.isEmpty()) {
            return;
        }
        long delay = Math.min(15000L, 1500L * (1L << Math.min(reconnectAttempt, 3)));
        reconnectAttempt++;
        notifyState("Reconnecting to chat...", false, isAuthenticated());
        reconnectNow(delay);
    }

    private void openSocket() {
        if (manualClose || channel.isEmpty()) {
            return;
        }
        final String ch = channel;
        final String authToken = token;
        final String authLogin = login;
        final WebSocket[] holder = new WebSocket[1];
        Request request = new Request.Builder().url(IRC_URL).build();
        WebSocket ws = http.newWebSocket(request, new WebSocketListener() {
            @Override
            public void onOpen(WebSocket webSocket, Response response) {
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        if (socket != webSocket) {
                            return;
                        }
                        sendRaw(webSocket, "CAP REQ :twitch.tv/tags twitch.tv/commands");
                        if (authToken != null && authLogin != null) {
                            sendRaw(webSocket, "PASS oauth:" + authToken);
                            sendRaw(webSocket, "NICK " + authLogin);
                        } else {
                            sendRaw(webSocket, "NICK justinfan" + (10000 + random.nextInt(80000)));
                        }
                        sendRaw(webSocket, "JOIN #" + ch);
                    }
                });
            }

            @Override
            public void onMessage(WebSocket webSocket, String text) {
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        if (socket != webSocket) {
                            return;
                        }
                        handleText(webSocket, text);
                    }
                });
            }

            @Override
            public void onClosing(WebSocket webSocket, int code, String reason) {
                try {
                    webSocket.close(1000, null);
                } catch (Exception ignored) {
                }
            }

            @Override
            public void onClosed(WebSocket webSocket, int code, String reason) {
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        if (socket != webSocket || manualClose) {
                            return;
                        }
                        socket = null;
                        joined = false;
                        scheduleReconnect();
                    }
                });
            }

            @Override
            public void onFailure(WebSocket webSocket, Throwable t, Response response) {
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        if (socket != webSocket || manualClose) {
                            return;
                        }
                        socket = null;
                        joined = false;
                        scheduleReconnect();
                    }
                });
            }
        });
        socket = ws;
        notifyState("Connecting to chat...", false, isAuthenticated());
    }

    private void sendRaw(WebSocket ws, String line) {
        try {
            ws.send(line);
        } catch (Exception ignored) {
        }
    }

    private void handleText(WebSocket ws, String payload) {
        if (payload == null) {
            return;
        }
        String[] lines = payload.split("\r\n");
        for (String line : lines) {
            if (line.isEmpty()) {
                continue;
            }
            if (line.startsWith("PING")) {
                sendRaw(ws, "PONG :tmi.twitch.tv");
                continue;
            }
            String lower = line.toLowerCase(Locale.US);
            if (lower.contains("login authentication failed") || lower.contains("improperly formatted auth")) {
                if (token != null && !authRetryDone) {
                    authRetryDone = true;
                    token = null;
                    login = null;
                    joined = false;
                    socket = null;
                    try {
                        ws.close(1000, "auth");
                    } catch (Exception ignored) {
                    }
                    notifyState("Chat login failed - reading anonymously", false, false);
                    reconnectNow(600);
                }
                continue;
            }
            if (line.startsWith("RECONNECT") || lower.contains(" reconnect")) {
                reconnectNow(900);
                return;
            }
            if (line.contains(" JOIN #")) {
                joined = true;
                reconnectAttempt = 0;
                notifyState("", true, isAuthenticated());
                continue;
            }
            if (line.contains(" PRIVMSG ")) {
                ChatMessage msg = parsePrivmsg(line);
                if (msg != null) {
                    listener.onChatMessage(msg);
                }
            }
        }
    }

    private static ChatMessage parsePrivmsg(String line) {
        String tagsPart = null;
        String rest = line;
        if (rest.startsWith("@")) {
            int sp = rest.indexOf(' ');
            if (sp < 0) {
                return null;
            }
            tagsPart = rest.substring(1, sp);
            rest = rest.substring(sp + 1);
        }
        String displayName = null;
        Integer color = null;
        if (tagsPart != null) {
            String[] tags = tagsPart.split(";");
            for (String tag : tags) {
                int eq = tag.indexOf('=');
                if (eq <= 0) {
                    continue;
                }
                String key = tag.substring(0, eq);
                String value = tag.substring(eq + 1);
                if (key.equals("display-name") && !value.isEmpty()) {
                    displayName = value.replace("\\s", " ");
                } else if (key.equals("color") && value.startsWith("#")) {
                    try {
                        color = Color.parseColor(value);
                    } catch (Exception ignored) {
                    }
                }
            }
        }
        int marker = rest.indexOf(" PRIVMSG ");
        if (marker < 0) {
            return null;
        }
        String prefix = rest.startsWith(":") ? rest.substring(1, marker) : rest.substring(0, marker);
        String nick = prefix;
        int bang = prefix.indexOf('!');
        if (bang > 0) {
            nick = prefix.substring(0, bang);
        }
        int colon = rest.indexOf(" :", marker);
        if (colon < 0) {
            return null;
        }
        String text = rest.substring(colon + 2);
        String user = (displayName != null && !displayName.isEmpty()) ? displayName : nick;
        if (user == null || user.isEmpty() || text.isEmpty()) {
            return null;
        }
        ChatMessage msg = new ChatMessage();
        msg.user = user;
        msg.text = text;
        msg.color = color != null ? color : UiKit.colorForUser(user);
        msg.time = UiKit.currentTime();
        return msg;
    }

    private void notifyState(final String status, final boolean connected, final boolean authenticated) {
        main.post(new Runnable() {
            @Override
            public void run() {
                listener.onChatState(status, connected, authenticated);
            }
        });
    }
}
