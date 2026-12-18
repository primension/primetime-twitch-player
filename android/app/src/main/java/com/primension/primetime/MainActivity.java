package com.primension.primetime;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.DialogInterface;
import android.content.SharedPreferences;
import android.content.res.Configuration;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.text.InputType;
import android.text.SpannableStringBuilder;
import android.text.Spanned;
import android.text.style.ForegroundColorSpan;
import android.text.style.RelativeSizeSpan;
import android.text.style.StyleSpan;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.view.inputmethod.EditorInfo;
import android.webkit.CookieManager;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.ImageButton;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Space;
import android.widget.TextView;
import android.widget.Toast;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Fullscreen-only Android port of Primetime Twitch Player.
 * Landscape immersive WebView player with native CHAT / FOLLOWING overlays and a compact type box.
 */
public class MainActivity extends Activity implements ChatClient.Listener {
    private static final String PREFS = "ptp";
    private static final String PREF_CHANNEL = "channel";
    private static final String DEFAULT_CHANNEL = "summit1g";
    private static final String PLAYER_URL_PREFIX = "https://player.twitch.tv/?channel=";
    private static final String PLAYER_URL_SUFFIX = "&enableExtensions=false&muted=false&parent=twitch.tv&player=popout&quality=auto&volume=1";
    private static final String LOGIN_URL = "https://www.twitch.tv/login";
    private static final int MIN_DESKTOP_CHROME_MAJOR = 159;
    private static final int COLOR_TEXT = 0xFFF2F2F5;
    private static final int COLOR_MUTED = 0xFF9999A8;
    private static final int COLOR_RED = 0xFFFF4D6D;
    private static final int COLOR_PURPLE = 0xFF9146FF;
    private static final int COLOR_ROW_ACTIVE = 0xFF16142B;
    private static final int MAX_CHAT_ROWS = 180;

    private FrameLayout root;
    private WebView webView;
    private View outsideCloser;
    private LinearLayout followingPanel;
    private LinearLayout chatPanel;
    private TextView followingLive;
    private TextView followingCategory;
    private ScrollView followingScroll;
    private LinearLayout followingList;
    private LinearLayout followingState;
    private TextView followingStateText;
    private TextView followingLoginButton;
    private TextView watchOtherButton;
    private TextView chatLive;
    private ScrollView chatScroll;
    private LinearLayout chatList;
    private TextView chatPlaceholder;
    private LinearLayout compactBar;
    private EditText compactInput;
    private ImageButton compactSend;
    private LinearLayout pillBar;
    private TextView loginBar;
    private LinearLayout errorOverlay;
    private TextView errorDetail;
    private TextView retryButton;
    private PillView chatPill;
    private PillView followingPill;

    private ChatClient chatClient;
    private final Handler mainHandler = new Handler(Looper.getMainLooper());
    private final ExecutorService io = Executors.newCachedThreadPool();
    private final List<ChatClient.ChatMessage> chatMessages = new ArrayList<>();

    private String cleanupJs = "";
    private String currentChannel = DEFAULT_CHANNEL;
    private String activeDisplayName = DEFAULT_CHANNEL;
    private String activeCategory = "";
    private boolean activeLive = false;
    private Long activeViewers = null;

    private boolean chatOpen = false;
    private boolean followingOpen = false;
    private boolean loginMode = false;
    private boolean loginFinishScheduled = false;
    private Runnable pendingLoginFinish;
    private Runnable loginPollTask;
    private String preLoginAuthToken;
    private String defaultUserAgent = "";
    private String desktopUserAgent = "";
    private boolean loggedIn = false;
    private boolean chatConnected = false;
    private boolean chatAutoScroll = true;
    private boolean followsLoading = false;
    private int followsSeq = 0;
    private int lastRootWidth = 0;
    private int imeInsetPx = 0;
    private FollowsClient.FollowsResult followsResult;

    private final Runnable statusTicker = new Runnable() {
        @Override
        public void run() {
            refreshStreamStatus();
            mainHandler.postDelayed(this, 30000L);
        }
    };

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        setContentView(R.layout.activity_main);
        enterImmersive();
        bindViews();
        cleanupJs = readRawResource(R.raw.player_cleanup);
        SharedPreferences prefs = getSharedPreferences(PREFS, MODE_PRIVATE);
        String saved = UiKit.sanitizeChannel(prefs.getString(PREF_CHANNEL, DEFAULT_CHANNEL));
        currentChannel = saved.isEmpty() ? DEFAULT_CHANNEL : saved;
        activeDisplayName = currentChannel;
        followingCategory.setText(currentChannel + " - ...");

        setupPills();
        setupPanels();
        setupCompactBar();
        setupLayoutMetrics();
        setupWebView();

        FollowsClient.Auth initialAuth = readAuth();
        loggedIn = initialAuth.isLoggedIn();
        chatClient = new ChatClient(this);
        chatClient.connect(currentChannel, initialAuth);
        chatPlaceholder.setText("Connecting to chat...");
        chatList.addView(chatPlaceholder);
        updateCompactHint();

        loadPlayerUrl();
        refreshStreamStatus();
        mainHandler.postDelayed(statusTicker, 30000L);
    }

    // ---------------- view binding & setup ----------------
    private void bindViews() {
        root = findViewById(R.id.root);
        webView = findViewById(R.id.webView);
        outsideCloser = findViewById(R.id.outsideCloser);
        followingPanel = findViewById(R.id.followingPanel);
        followingLive = findViewById(R.id.followingLive);
        followingCategory = findViewById(R.id.followingCategory);
        followingScroll = findViewById(R.id.followingScroll);
        followingList = findViewById(R.id.followingList);
        followingState = findViewById(R.id.followingState);
        followingStateText = findViewById(R.id.followingStateText);
        followingLoginButton = findViewById(R.id.followingLoginButton);
        watchOtherButton = findViewById(R.id.watchOtherButton);
        chatPanel = findViewById(R.id.chatPanel);
        chatLive = findViewById(R.id.chatLive);
        chatScroll = findViewById(R.id.chatScroll);
        chatList = findViewById(R.id.chatList);
        compactBar = findViewById(R.id.compactBar);
        compactInput = findViewById(R.id.compactInput);
        compactSend = findViewById(R.id.compactSend);
        pillBar = findViewById(R.id.pillBar);
        loginBar = findViewById(R.id.loginBar);
        errorOverlay = findViewById(R.id.errorOverlay);
        errorDetail = findViewById(R.id.errorDetail);
        retryButton = findViewById(R.id.retryButton);
    }

    private String readRawResource(int resId) {
        try (InputStream is = getResources().openRawResource(resId);
             ByteArrayOutputStream out = new ByteArrayOutputStream()) {
            byte[] buf = new byte[4096];
            int n;
            while ((n = is.read(buf)) > 0) {
                out.write(buf, 0, n);
            }
            return new String(out.toByteArray(), StandardCharsets.UTF_8);
        } catch (Exception e) {
            return "";
        }
    }

    private void setupPills() {
        chatPill = new PillView(this);
        chatPill.configure("CHAT", 112);
        followingPill = new PillView(this);
        followingPill.configure("FOLLOWING", 132);
        int pillWidth = UiKit.dpi(this, 44);
        pillBar.addView(chatPill, new LinearLayout.LayoutParams(pillWidth, UiKit.dpi(this, 112)));
        Space gap = new Space(this);
        pillBar.addView(gap, new LinearLayout.LayoutParams(pillWidth, UiKit.dpi(this, 8)));
        pillBar.addView(followingPill, new LinearLayout.LayoutParams(pillWidth, UiKit.dpi(this, 132)));
        chatPill.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                toggleChat();
            }
        });
        followingPill.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                toggleFollowing();
            }
        });
    }

    private void setupPanels() {
        outsideCloser.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                closePanels();
            }
        });
        chatPlaceholder = new TextView(this);
        chatPlaceholder.setTextColor(COLOR_MUTED);
        chatPlaceholder.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13f);
        chatPlaceholder.setPadding(UiKit.dpi(this, 16), UiKit.dpi(this, 14), UiKit.dpi(this, 16), UiKit.dpi(this, 14));
        chatPlaceholder.setText("Connecting to chat...");

        chatScroll.setOnScrollChangeListener(new View.OnScrollChangeListener() {
            @Override
            public void onScrollChange(View v, int scrollX, int scrollY, int oldScrollX, int oldScrollY) {
                if (chatScroll.getChildCount() > 0) {
                    View child = chatScroll.getChildAt(0);
                    int max = child.getHeight() - (chatScroll.getHeight() - chatScroll.getPaddingTop() - chatScroll.getPaddingBottom());
                    chatAutoScroll = scrollY >= max - UiKit.dpi(MainActivity.this, 56);
                }
            }
        });

        followingLoginButton.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                if (loginMode) {
                    return;
                }
                FollowsClient.Auth auth = readAuth();
                if (auth.isLoggedIn()) {
                    loggedIn = true;
                    loadFollows(auth);
                } else {
                    startLogin();
                }
            }
        });
        watchOtherButton.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                showChannelDialog();
            }
        });
        loginBar.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                finishLogin();
            }
        });
        retryButton.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                errorOverlay.setVisibility(View.GONE);
                if (loginMode) {
                    webView.loadUrl(LOGIN_URL);
                } else {
                    loadPlayerUrl();
                }
            }
        });
    }

    private void setupCompactBar() {
        compactInput.setOnEditorActionListener(new TextView.OnEditorActionListener() {
            @Override
            public boolean onEditorAction(TextView v, int actionId, KeyEvent event) {
                if (actionId == EditorInfo.IME_ACTION_SEND
                        || actionId == EditorInfo.IME_ACTION_DONE
                        || (event != null && event.getKeyCode() == KeyEvent.KEYCODE_ENTER && event.getAction() == KeyEvent.ACTION_DOWN)) {
                    attemptSendChat();
                    return true;
                }
                return false;
            }
        });
        compactSend.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                attemptSendChat();
            }
        });
        compactInput.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                if (!chatClient.isAuthenticated()) {
                    Toast.makeText(MainActivity.this, "Log in with Twitch to send chat messages.", Toast.LENGTH_SHORT).show();
                }
            }
        });
    }

    private void setupLayoutMetrics() {
        root.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() {
            @Override
            public WindowInsets onApplyWindowInsets(View v, WindowInsets insets) {
                int ime;
                if (Build.VERSION.SDK_INT >= 30) {
                    ime = insets.getInsets(WindowInsets.Type.ime()).bottom;
                } else {
                    ime = insets.getSystemWindowInsetBottom();
                }
                applyImeInset(ime);
                return insets;
            }
        });
        root.addOnLayoutChangeListener(new View.OnLayoutChangeListener() {
            @Override
            public void onLayoutChange(View v, int left, int top, int right, int bottom, int oldLeft, int oldTop, int oldRight, int oldBottom) {
                int w = right - left;
                if (w > 0 && w != lastRootWidth) {
                    lastRootWidth = w;
                    applyMetrics(w);
                }
            }
        });
        root.post(new Runnable() {
            @Override
            public void run() {
                int w = root.getWidth();
                if (w > 0 && w != lastRootWidth) {
                    lastRootWidth = w;
                    applyMetrics(w);
                }
                root.requestApplyInsets();
            }
        });
    }

    private void applyImeInset(int imePx) {
        if (imePx == imeInsetPx) {
            return;
        }
        imeInsetPx = Math.max(0, imePx);
        int bottom = UiKit.dpi(this, 12) + imeInsetPx;
        FrameLayout.LayoutParams flp = (FrameLayout.LayoutParams) followingPanel.getLayoutParams();
        flp.bottomMargin = bottom;
        followingPanel.setLayoutParams(flp);
        FrameLayout.LayoutParams clp = (FrameLayout.LayoutParams) chatPanel.getLayoutParams();
        clp.bottomMargin = bottom;
        chatPanel.setLayoutParams(clp);
        FrameLayout.LayoutParams ilp = (FrameLayout.LayoutParams) compactBar.getLayoutParams();
        ilp.bottomMargin = bottom;
        compactBar.setLayoutParams(ilp);
        if (pillBar != null && !loginMode) {
            pillBar.setVisibility(imeInsetPx > 0 ? View.INVISIBLE : View.VISIBLE);
        }
    }

    private void applyMetrics(int widthPx) {
        int panelWidth = Math.min(UiKit.dpi(this, 360), Math.round(widthPx * 0.44f));
        int panelMarginEnd = UiKit.dpi(this, 6 + 44 + 8); // pill bar right margin + pill width + gap
        FrameLayout.LayoutParams panelLp = (FrameLayout.LayoutParams) followingPanel.getLayoutParams();
        panelLp.width = panelWidth;
        panelLp.rightMargin = panelMarginEnd;
        followingPanel.setLayoutParams(panelLp);
        FrameLayout.LayoutParams chatLp = (FrameLayout.LayoutParams) chatPanel.getLayoutParams();
        chatLp.width = panelWidth;
        chatLp.rightMargin = panelMarginEnd;
        chatPanel.setLayoutParams(chatLp);

        int videoAreaWidth = Math.max(UiKit.dpi(this, 200), widthPx - panelMarginEnd - panelWidth);
        int inputWidth = Math.min(UiKit.dpi(this, 360), Math.max(UiKit.dpi(this, 180), videoAreaWidth - UiKit.dpi(this, 24)));
        int inputLeft = Math.max(UiKit.dpi(this, 12), (videoAreaWidth - inputWidth) / 2);
        FrameLayout.LayoutParams inputLp = (FrameLayout.LayoutParams) compactBar.getLayoutParams();
        inputLp.width = inputWidth;
        inputLp.leftMargin = inputLeft;
        inputLp.bottomMargin = UiKit.dpi(this, 12) + imeInsetPx;
        compactBar.setLayoutParams(inputLp);
    }

    // ---------------- immersive fullscreen ----------------
    private void enterImmersive() {
        Window window = getWindow();
        window.getDecorView();
        if (Build.VERSION.SDK_INT >= 30) {
            window.setDecorFitsSystemWindows(false);
            WindowInsetsController controller = window.getInsetsController();
            if (controller != null) {
                controller.hide(WindowInsets.Type.statusBars() | WindowInsets.Type.navigationBars());
                controller.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
            }
        } else {
            window.getDecorView().setSystemUiVisibility(
                    View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
                            | View.SYSTEM_UI_FLAG_FULLSCREEN
                            | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                            | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                            | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION
                            | View.SYSTEM_UI_FLAG_LAYOUT_STABLE);
        }
        if (Build.VERSION.SDK_INT >= 28) {
            WindowManager.LayoutParams lp = window.getAttributes();
            lp.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
            window.setAttributes(lp);
        }
    }

    @Override
    public void onWindowFocusChanged(boolean hasFocus) {
        super.onWindowFocusChanged(hasFocus);
        if (hasFocus) {
            enterImmersive();
        }
    }

    @Override
    public void onConfigurationChanged(Configuration newConfig) {
        super.onConfigurationChanged(newConfig);
        enterImmersive();
        root.post(new Runnable() {
            @Override
            public void run() {
                int w = root.getWidth();
                if (w > 0) {
                    lastRootWidth = w;
                    applyMetrics(w);
                }
            }
        });
    }

    // ---------------- WebView ----------------
    private void setupWebView() {
        WebSettings s = webView.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setDatabaseEnabled(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setLoadWithOverviewMode(true);
        s.setUseWideViewPort(true);
        s.setSupportZoom(false);
        s.setBuiltInZoomControls(false);
        s.setDisplayZoomControls(false);
        s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        defaultUserAgent = s.getUserAgentString();
        desktopUserAgent = buildDesktopUserAgent(defaultUserAgent);
        s.setUserAgentString(desktopUserAgent);

        CookieManager cookies = CookieManager.getInstance();
        cookies.setAcceptCookie(true);
        cookies.setAcceptThirdPartyCookies(webView, true);

        webView.setBackgroundColor(Color.BLACK);
        webView.setLongClickable(false);
        webView.setHapticFeedbackEnabled(false);
        webView.setOnLongClickListener(new View.OnLongClickListener() {
            @Override
            public boolean onLongClick(View v) {
                return true;
            }
        });
        webView.setWebChromeClient(new WebChromeClient());
        webView.setWebViewClient(new WebViewClient() {
            @Override
            public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                String url = request.getUrl() != null ? request.getUrl().toString() : "";
                if (loginMode) {
                    return !(url.startsWith("http://") || url.startsWith("https://"));
                }
                // Stay inside the embedded player; block navigation away from it.
                return !(url.startsWith("https://player.twitch.tv/") || url.startsWith("https://www.twitch.tv/embed/"));
            }

            @Override
            public void onPageStarted(WebView view, String url, android.graphics.Bitmap favicon) {
                if (loginMode) {
                    return;
                }
                if (url != null && url.contains("player.twitch.tv")) {
                    errorOverlay.setVisibility(View.GONE);
                }
            }

            @Override
            public void onPageFinished(WebView view, String url) {
                if (loginMode) {
                    handleLoginPageFinished(url);
                    return;
                }
                if (url != null && url.contains("player.twitch.tv") && !cleanupJs.isEmpty()) {
                    view.evaluateJavascript(cleanupJs, null);
                }
            }

            @Override
            public void onReceivedError(WebView view, WebResourceRequest request, WebResourceError error) {
                if (loginMode || request == null || !request.isForMainFrame()) {
                    return;
                }
                String detail = "Check your internet connection and try again.";
                if (error != null && error.getDescription() != null) {
                    detail = detail + "\n" + error.getDescription();
                }
                showError(detail);
            }
        });
    }

    private static String buildDesktopUserAgent(String defaultUa) {
        int major = MIN_DESKTOP_CHROME_MAJOR;
        if (defaultUa != null) {
            java.util.regex.Matcher m = java.util.regex.Pattern.compile("Chrome/(\\d+)").matcher(defaultUa);
            if (m.find()) {
                try {
                    major = Math.max(major, Integer.parseInt(m.group(1)));
                } catch (NumberFormatException ignored) {
                }
            }
        }
        return "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/" + major + ".0.0.0 Safari/537.36";
    }

    private String buildPlayerUrl(String channel) {
        return PLAYER_URL_PREFIX + channel + PLAYER_URL_SUFFIX;
    }

    private void loadPlayerUrl() {
        errorOverlay.setVisibility(View.GONE);
        webView.getSettings().setUserAgentString(desktopUserAgent);
        webView.loadUrl(buildPlayerUrl(currentChannel));
    }

    private void showError(String detail) {
        errorDetail.setText(detail);
        errorOverlay.setVisibility(View.VISIBLE);
    }

    // ---------------- auth / channel / status ----------------
    private FollowsClient.Auth readAuth() {
        try {
            CookieManager cm = CookieManager.getInstance();
            StringBuilder sb = new StringBuilder();
            String[] urls = new String[] {
                    "https://www.twitch.tv", "https://player.twitch.tv", "https://twitch.tv", "https://gql.twitch.tv"
            };
            for (String url : urls) {
                String c = cm.getCookie(url);
                if (c != null && !c.isEmpty()) {
                    sb.append(c).append("; ");
                }
            }
            return FollowsClient.parseCookies(sb.toString());
        } catch (Exception e) {
            return new FollowsClient.Auth();
        }
    }

    private void refreshAuthAndContent() {
        FollowsClient.Auth auth = readAuth();
        boolean wasLoggedIn = loggedIn;
        loggedIn = auth.isLoggedIn();
        if (loggedIn != wasLoggedIn) {
            chatClient.connect(currentChannel, auth);
        }
        updateCompactHint();
        refreshStreamStatus();
        if (followingOpen) {
            if (loggedIn) {
                loadFollows(auth);
            } else {
                FollowsClient.FollowsResult r = new FollowsClient.FollowsResult();
                r.notLoggedIn = true;
                followsResult = r;
                followsLoading = false;
                renderFollowing();
            }
        }
    }

    private void refreshStreamStatus() {
        final String ch = currentChannel;
        final FollowsClient.Auth auth = readAuth();
        io.execute(new Runnable() {
            @Override
            public void run() {
                final FollowsClient.StreamStatus st = FollowsClient.fetchStreamStatus(auth, ch);
                runOnUiThread(new Runnable() {
                    @Override
                    public void run() {
                        if (isFinishing() || isDestroyed()) {
                            return;
                        }
                        if (!ch.equals(currentChannel)) {
                            return;
                        }
                        applyStreamStatus(st);
                    }
                });
            }
        });
    }

    private void applyStreamStatus(FollowsClient.StreamStatus st) {
        if (st == null) {
            if (activeCategory.isEmpty()) {
                followingCategory.setText(activeDisplayName + " - ...");
            }
            return;
        }
        if (st.displayName != null && !st.displayName.isEmpty()) {
            activeDisplayName = st.displayName;
        }
        activeLive = st.live;
        activeCategory = st.category == null ? "" : st.category;
        activeViewers = st.live ? st.viewers : null;
        String categoryText = activeDisplayName + " - " + (st.live ? (activeCategory.isEmpty() ? "Live" : activeCategory) : "Offline");
        followingCategory.setText(categoryText);
        followingCategory.setTextColor(COLOR_MUTED);
        if (st.live) {
            if (st.viewers != null && st.viewers > 0) {
                chatLive.setText(st.viewers + " LIVE");
            } else {
                chatLive.setText("LIVE");
            }
            chatLive.setTextColor(COLOR_RED);
        } else {
            chatLive.setText("OFFLINE");
            chatLive.setTextColor(COLOR_MUTED);
        }
    }

    private void loadChannel(String channel, boolean fromUser) {
        String ch = UiKit.sanitizeChannel(channel);
        if (ch.isEmpty()) {
            Toast.makeText(this, "Enter a valid Twitch channel name.", Toast.LENGTH_SHORT).show();
            return;
        }
        currentChannel = ch;
        getSharedPreferences(PREFS, MODE_PRIVATE).edit().putString(PREF_CHANNEL, ch).apply();
        activeDisplayName = ch;
        activeCategory = "";
        activeLive = false;
        activeViewers = null;
        followingCategory.setText(ch + " - ...");
        chatLive.setText("LIVE");
        chatLive.setTextColor(COLOR_RED);
        cancelPendingLoginFinish();
        cancelLoginPolling();
        preLoginAuthToken = null;
        loginMode = false;
        errorOverlay.setVisibility(View.GONE);
        closePanels();
        loginBar.setVisibility(View.GONE);
        pillBar.setVisibility(View.VISIBLE);
        FollowsClient.Auth auth = readAuth();
        loggedIn = auth.isLoggedIn();
        clearChat();
        chatClient.connect(ch, auth);
        loadPlayerUrl();
        refreshStreamStatus();
        if (followingOpen) {
            loadFollows(auth);
        }
    }

    private void showChannelDialog() {
        final EditText input = new EditText(this);
        input.setSingleLine(true);
        input.setHint("twitch channel name");
        input.setText(currentChannel);
        input.setSelectAllOnFocus(true);
        input.setTextColor(Color.WHITE);
        input.setHintTextColor(0xFF7C7C88);
        input.setTextSize(TypedValue.COMPLEX_UNIT_SP, 15f);
        input.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD);
        input.setImeOptions(EditorInfo.IME_ACTION_GO | EditorInfo.IME_FLAG_NO_EXTRACT_UI);
        input.setBackground(UiKit.roundBg(0xFF08080C, 12f, 0xFF2A2A35, 1f, this));
        int pad = UiKit.dpi(this, 20);
        FrameLayout wrap = new FrameLayout(this);
        wrap.setPadding(pad, UiKit.dpi(this, 8), pad, 0);
        wrap.addView(input, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dpi(this, 48)));

        final AlertDialog dialog = new AlertDialog.Builder(this)
                .setTitle("Watch channel")
                .setView(wrap)
                .setPositiveButton("Watch", new DialogInterface.OnClickListener() {
                    @Override
                    public void onClick(DialogInterface d, int which) {
                        String ch = UiKit.sanitizeChannel(input.getText().toString());
                        if (ch.isEmpty()) {
                            Toast.makeText(MainActivity.this, "Enter a valid Twitch channel name.", Toast.LENGTH_SHORT).show();
                        } else {
                            loadChannel(ch, true);
                        }
                    }
                })
                .setNegativeButton("Cancel", null)
                .create();
        input.setOnEditorActionListener(new TextView.OnEditorActionListener() {
            @Override
            public boolean onEditorAction(TextView v, int actionId, KeyEvent event) {
                if (actionId == EditorInfo.IME_ACTION_GO) {
                    String ch = UiKit.sanitizeChannel(input.getText().toString());
                    if (!ch.isEmpty()) {
                        dialog.dismiss();
                        loadChannel(ch, true);
                    }
                    return true;
                }
                return false;
            }
        });
        dialog.getWindow();
        dialog.setOnShowListener(new DialogInterface.OnShowListener() {
            @Override
            public void onShow(DialogInterface d) {
                input.requestFocus();
                if (dialog.getWindow() != null) {
                    dialog.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_STATE_ALWAYS_VISIBLE);
                }
            }
        });
        dialog.show();
    }

    // ---------------- followed channels ----------------
    private void loadFollows(FollowsClient.Auth auth) {
        if (auth == null || !auth.isLoggedIn()) {
            followsLoading = false;
            FollowsClient.FollowsResult r = new FollowsClient.FollowsResult();
            r.notLoggedIn = true;
            followsResult = r;
            renderFollowing();
            return;
        }
        followsLoading = true;
        final int seq = ++followsSeq;
        if (followsResult == null || followsResult.channels.isEmpty()) {
            renderFollowing();
        }
        io.execute(new Runnable() {
            @Override
            public void run() {
                final FollowsClient.FollowsResult r = FollowsClient.fetchFollowedChannels(auth);
                runOnUiThread(new Runnable() {
                    @Override
                    public void run() {
                        if (isFinishing() || isDestroyed() || seq != followsSeq) {
                            return;
                        }
                        followsLoading = false;
                        followsResult = r;
                        if (r.notLoggedIn) {
                            loggedIn = false;
                        }
                        renderFollowing();
                    }
                });
            }
        });
    }

    private void renderFollowing() {
        boolean hasChannels = followsResult != null && followsResult.channels != null && !followsResult.channels.isEmpty();
        if (followsLoading && !hasChannels) {
            showFollowingState("Loading followed channels...", null, false);
            return;
        }
        if (followsResult == null || followsResult.notLoggedIn) {
            showFollowingState("Log in with Twitch to see the channels you follow.", "Log in with Twitch", true);
            return;
        }
        if (followsResult.error != null && !hasChannels) {
            showFollowingState("Couldn't load followed channels.\n" + followsResult.error, "Try again", true);
            return;
        }
        followingState.setVisibility(View.GONE);
        followingScroll.setVisibility(View.VISIBLE);
        followingLive.setText(followsResult.channels.size() + " LIVE");
        followingLive.setTextColor(COLOR_RED);
        followingList.removeAllViews();
        View activeRow = null;
        for (int i = 0; i < followsResult.channels.size(); i++) {
            FollowsClient.Channel ch = followsResult.channels.get(i);
            boolean active = ch.login.equalsIgnoreCase(currentChannel);
            View row = buildFollowingRow(ch, active);
            followingList.addView(row);
            if (active) {
                activeRow = row;
            }
        }
        final View scrollTarget = activeRow;
        if (scrollTarget != null) {
            followingScroll.post(new Runnable() {
                @Override
                public void run() {
                    if (scrollTarget.getParent() != null) {
                        followingScroll.smoothScrollTo(0, Math.max(0, scrollTarget.getTop() - UiKit.dpi(MainActivity.this, 10)));
                    }
                }
            });
        } else {
            followingScroll.post(new Runnable() {
                @Override
                public void run() {
                    followingScroll.scrollTo(0, 0);
                }
            });
        }
    }

    private void showFollowingState(String text, String buttonText, boolean showButton) {
        followingScroll.setVisibility(View.GONE);
        followingState.setVisibility(View.VISIBLE);
        followingStateText.setText(text);
        if (showButton && buttonText != null) {
            followingLoginButton.setVisibility(View.VISIBLE);
            followingLoginButton.setText(buttonText);
            followingLive.setText(followsResult != null && followsResult.notLoggedIn ? "NOT LOGGED IN" : "LIVE");
            followingLive.setTextColor(followsResult != null && followsResult.notLoggedIn ? COLOR_MUTED : COLOR_RED);
        } else {
            followingLoginButton.setVisibility(View.GONE);
            followingLive.setText("LIVE");
            followingLive.setTextColor(COLOR_RED);
        }
    }

    private View buildFollowingRow(final FollowsClient.Channel ch, boolean active) {
        LinearLayout row = new LinearLayout(this);
        row.setOrientation(LinearLayout.HORIZONTAL);
        row.setGravity(Gravity.CENTER_VERTICAL);
        row.setLayoutParams(new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        row.setPadding(UiKit.dpi(this, 8), 0, UiKit.dpi(this, 10), 0);
        row.setMinimumHeight(UiKit.dpi(this, 44));
        row.setClickable(true);
        row.setFocusable(true);
        if (active) {
            GradientDrawable bg = UiKit.roundBg(COLOR_ROW_ACTIVE, 8f, 0xFF2A2750, 1f, this);
            row.setBackground(bg);
        } else {
            TypedValue out = new TypedValue();
            getTheme().resolveAttribute(android.R.attr.selectableItemBackground, out, true);
            row.setBackgroundResource(out.resourceId);
        }

        View bar = new View(this);
        LinearLayout.LayoutParams barLp = new LinearLayout.LayoutParams(UiKit.dpi(this, 3), UiKit.dpi(this, 24));
        bar.setLayoutParams(barLp);
        bar.setBackground(UiKit.roundBg(COLOR_PURPLE, 2f, 0, 0, this));
        bar.setVisibility(active ? View.VISIBLE : View.INVISIBLE);
        row.addView(bar);

        View dot = new View(this);
        LinearLayout.LayoutParams dotLp = new LinearLayout.LayoutParams(UiKit.dpi(this, 8), UiKit.dpi(this, 8));
        dotLp.leftMargin = UiKit.dpi(this, 8);
        dot.setLayoutParams(dotLp);
        dot.setBackground(UiKit.roundBg(COLOR_RED, 4f, 0, 0, this));
        row.addView(dot);

        TextView name = new TextView(this);
        LinearLayout.LayoutParams nameLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        nameLp.leftMargin = UiKit.dpi(this, 10);
        name.setLayoutParams(nameLp);
        name.setText(ch.displayName);
        name.setTextColor(active ? Color.WHITE : 0xFFE8E8EE);
        name.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14f);
        name.setSingleLine(true);
        name.setEllipsize(android.text.TextUtils.TruncateAt.END);
        name.setTypeface(Typeface.create("sans-serif", active ? Typeface.BOLD : Typeface.NORMAL));
        row.addView(name);

        TextView viewers = new TextView(this);
        viewers.setLayoutParams(new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        viewers.setText(UiKit.formatViewers(ch.viewers));
        viewers.setTextColor(COLOR_MUTED);
        viewers.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13f);
        viewers.setTypeface(Typeface.create("sans-serif", active ? Typeface.BOLD : Typeface.NORMAL));
        row.addView(viewers);

        row.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                loadChannel(ch.login, true);
            }
        });
        return row;
    }

    // ---------------- chat ----------------
    private void clearChat() {
        chatMessages.clear();
        chatList.removeAllViews();
        chatPlaceholder.setText("Connecting to chat...");
        chatList.addView(chatPlaceholder);
        chatAutoScroll = true;
    }

    private void updateCompactHint() {
        if (chatClient != null && chatClient.isAuthenticated()) {
            compactInput.setHint("Send a message");
        } else {
            compactInput.setHint("Log in to send messages");
        }
    }

    private void attemptSendChat() {
        String text = compactInput.getText().toString().trim();
        if (text.isEmpty()) {
            return;
        }
        if (!chatClient.isAuthenticated()) {
            Toast.makeText(this, "Log in with Twitch to send chat messages.", Toast.LENGTH_SHORT).show();
            return;
        }
        if (!chatClient.sendMessage(text)) {
            Toast.makeText(this, "Chat is still connecting. Try again in a moment.", Toast.LENGTH_SHORT).show();
            return;
        }
        compactInput.setText("");
    }

    private void scrollChatToBottom() {
        if (!chatOpen || !chatAutoScroll) {
            return;
        }
        chatScroll.post(new Runnable() {
            @Override
            public void run() {
                chatScroll.fullScroll(View.FOCUS_DOWN);
            }
        });
    }

    private void addChatRow(ChatClient.ChatMessage msg) {
        if (chatPlaceholder.getParent() != null) {
            chatList.removeView(chatPlaceholder);
        }
        TextView row = new TextView(this);
        row.setLayoutParams(new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        row.setPadding(UiKit.dpi(this, 12), UiKit.dpi(this, 4), UiKit.dpi(this, 12), UiKit.dpi(this, 4));
        row.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13.2f);
        row.setLineSpacing(0f, 1.16f);
        row.setTextColor(COLOR_TEXT);
        SpannableStringBuilder sb = new SpannableStringBuilder();
        int s = sb.length();
        sb.append(msg.time).append("  ");
        sb.setSpan(new ForegroundColorSpan(0xFF747480), s, sb.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        sb.setSpan(new RelativeSizeSpan(0.84f), s, sb.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        s = sb.length();
        sb.append(msg.user);
        sb.setSpan(new ForegroundColorSpan(msg.color), s, sb.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        sb.setSpan(new StyleSpan(Typeface.BOLD), s, sb.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        sb.append(": ");
        s = sb.length();
        sb.append(msg.text);
        sb.setSpan(new ForegroundColorSpan(COLOR_TEXT), s, sb.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        row.setText(sb);
        chatList.addView(row);
        while (chatMessages.size() > MAX_CHAT_ROWS) {
            chatMessages.remove(0);
            if (chatList.getChildCount() > 1) {
                chatList.removeViewAt(0);
            }
        }
        scrollChatToBottom();
    }

    @Override
    public void onChatMessage(final ChatClient.ChatMessage message) {
        if (isFinishing() || isDestroyed()) {
            return;
        }
        chatMessages.add(message);
        addChatRow(message);
    }

    @Override
    public void onChatState(String status, boolean connected, boolean authenticated) {
        if (isFinishing() || isDestroyed()) {
            return;
        }
        chatConnected = connected;
        if (!connected) {
            if (chatMessages.isEmpty()) {
                chatPlaceholder.setText(status != null && !status.isEmpty() ? status : "Connecting to chat...");
                if (chatPlaceholder.getParent() == null) {
                    chatList.addView(chatPlaceholder);
                }
            }
        } else if (chatMessages.isEmpty()) {
            chatPlaceholder.setText("Waiting for chat messages...");
            if (chatPlaceholder.getParent() == null) {
                chatList.addView(chatPlaceholder);
            }
        }
        updateCompactHint();
    }

    // ---------------- overlay / panel state ----------------
    private void toggleChat() {
        if (loginMode) {
            return;
        }
        if (chatOpen) {
            setChatOpen(false);
        } else {
            followingOpen = false;
            setChatOpen(true);
        }
        updateOverlayVisibility();
    }

    private void toggleFollowing() {
        if (loginMode) {
            return;
        }
        if (followingOpen) {
            followingOpen = false;
            updateOverlayVisibility();
        } else {
            if (chatOpen) {
                setChatOpen(false);
            }
            followingOpen = true;
            updateOverlayVisibility();
            FollowsClient.Auth auth = readAuth();
            loggedIn = auth.isLoggedIn();
            loadFollows(auth);
        }
    }

    private void setChatOpen(boolean open) {
        if (chatOpen == open) {
            return;
        }
        chatOpen = open;
        if (!open) {
            compactInput.clearFocus();
            UiKit.hideKeyboard(this, compactInput);
        } else {
            chatAutoScroll = true;
            scrollChatToBottom();
        }
    }

    private void updateOverlayVisibility() {
        chatPanel.setVisibility(chatOpen ? View.VISIBLE : View.GONE);
        followingPanel.setVisibility(followingOpen ? View.VISIBLE : View.GONE);
        compactBar.setVisibility(chatOpen ? View.VISIBLE : View.GONE);
        outsideCloser.setVisibility((chatOpen || followingOpen) ? View.VISIBLE : View.GONE);
        chatPill.setOpen(chatOpen);
        followingPill.setOpen(followingOpen);
    }

    private void closePanels() {
        chatOpen = false;
        followingOpen = false;
        compactInput.clearFocus();
        UiKit.hideKeyboard(this, compactInput);
        updateOverlayVisibility();
    }

    // ---------------- login flow ----------------
    private void cancelPendingLoginFinish() {
        if (pendingLoginFinish != null) {
            mainHandler.removeCallbacks(pendingLoginFinish);
            pendingLoginFinish = null;
        }
        loginFinishScheduled = false;
    }

    private void cancelLoginPolling() {
        if (loginPollTask != null) {
            mainHandler.removeCallbacks(loginPollTask);
            loginPollTask = null;
        }
    }

    private void startLoginPolling() {
        cancelLoginPolling();
        loginPollTask = new Runnable() {
            @Override
            public void run() {
                if (!loginMode) {
                    return;
                }
                FollowsClient.Auth current = readAuth();
                if (current.isLoggedIn() && (preLoginAuthToken == null || !preLoginAuthToken.equals(current.token))) {
                    finishLogin();
                    return;
                }
                mainHandler.postDelayed(this, 1500L);
            }
        };
        mainHandler.postDelayed(loginPollTask, 1500L);
    }

    private void startLogin() {
        if (loginMode) {
            return;
        }
        closePanels();
        cancelPendingLoginFinish();
        cancelLoginPolling();
        loginMode = true;
        preLoginAuthToken = readAuth().token;
        errorOverlay.setVisibility(View.GONE);
        loginBar.setVisibility(View.VISIBLE);
        pillBar.setVisibility(View.GONE);
        // Twitch's login page checks the browser version; keep the desktop Chrome UA current
        // (derived from the installed WebView engine, with a current-Chrome floor).
        webView.getSettings().setUserAgentString(desktopUserAgent);
        webView.loadUrl(LOGIN_URL);
        startLoginPolling();
    }

    private void handleLoginPageFinished(String url) {
        if (url == null) {
            return;
        }
        Uri uri = Uri.parse(url);
        String host = uri.getHost() == null ? "" : uri.getHost().toLowerCase(Locale.US);
        String path = uri.getPath() == null ? "" : uri.getPath();
        boolean twitchHost = host.equals("www.twitch.tv") || host.equals("twitch.tv");
        boolean home = path.isEmpty() || path.equals("/");
        if (twitchHost && home && !loginFinishScheduled) {
            loginFinishScheduled = true;
            pendingLoginFinish = new Runnable() {
                @Override
                public void run() {
                    pendingLoginFinish = null;
                    loginFinishScheduled = false;
                    if (loginMode) {
                        finishLogin();
                    }
                }
            };
            mainHandler.postDelayed(pendingLoginFinish, 1400L);
        }
    }

    private void finishLogin() {
        if (!loginMode) {
            return;
        }
        cancelPendingLoginFinish();
        cancelLoginPolling();
        preLoginAuthToken = null;
        loginMode = false;
        loginBar.setVisibility(View.GONE);
        pillBar.setVisibility(View.VISIBLE);
        errorOverlay.setVisibility(View.GONE);
        try {
            CookieManager.getInstance().flush();
        } catch (Exception ignored) {
        }
        loadPlayerUrl();
        refreshAuthAndContent();
    }

    // ---------------- lifecycle ----------------
    @Override
    public void onBackPressed() {
        if (loginMode) {
            finishLogin();
            return;
        }
        if (chatOpen || followingOpen) {
            closePanels();
            return;
        }
        if (compactInput.hasFocus()) {
            compactInput.clearFocus();
            UiKit.hideKeyboard(this, compactInput);
            return;
        }
        super.onBackPressed();
    }

    @Override
    protected void onResume() {
        super.onResume();
        enterImmersive();
        if (webView != null) {
            webView.onResume();
        }
    }

    @Override
    protected void onPause() {
        if (webView != null) {
            webView.onPause();
        }
        try {
            CookieManager.getInstance().flush();
        } catch (Exception ignored) {
        }
        super.onPause();
    }

    @Override
    protected void onDestroy() {
        mainHandler.removeCallbacksAndMessages(null);
        io.shutdownNow();
        if (chatClient != null) {
            chatClient.close();
        }
        if (webView != null) {
            try {
                webView.loadUrl("about:blank");
                webView.destroy();
            } catch (Exception ignored) {
            }
        }
        super.onDestroy();
    }
}
