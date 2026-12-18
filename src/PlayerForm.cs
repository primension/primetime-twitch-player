using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Timer = System.Windows.Forms.Timer;

namespace TwitchBorderless
{
    internal sealed class PlayerForm : Form
    {
        private const int Grip = 0;
        private const int SidebarLogicalWidth = 234;
        private const double VideoAspect = 16.0 / 9.0;
        private const int MinTotalHeight = 360;
        private const string TwitchLoginUrl = "https://www.twitch.tv/login";

        private const int WM_ENTERSIZEMOVE = 0x0231;
        private const int WM_SIZING = 0x0214;
        private const int WMSZ_LEFT = 1;
        private const int WMSZ_RIGHT = 2;
        private const int WMSZ_TOP = 3;
        private const int WMSZ_TOPLEFT = 4;
        private const int WMSZ_TOPRIGHT = 5;
        private const int WMSZ_BOTTOM = 6;
        private const int WMSZ_BOTTOMLEFT = 7;
        private const int WMSZ_BOTTOMRIGHT = 8;

        [StructLayout(LayoutKind.Sequential)]
        private struct ResizeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private readonly AppOptions _options;
        private readonly AppSettings _settings;
        private CoreWebView2Environment _environment;
        private ChatForm _chatForm;
        private ChatInputPopup _inputPopup;
        private readonly ChatSenderService _chatSender;
        private readonly WebView2 _webView;
        private readonly FollowsSidebar _sidebar;
        private readonly Timer _dragTimer;
        private readonly Timer _loginReturnTimer;
        private readonly Timer _followsRefreshTimer;
        private string _channel;
        private string _playerUrl;

        private bool _sidebarVisible;
        private bool _sidebarWasOpenBeforeFullscreen;
        private bool _chatWasOpenBeforeFullscreen;
        private long? _lastCurrentViewers;
        private string _currentCategory = string.Empty;
        private bool _followsBusy;
        private bool _followsLoaded;
        private DateTime _followsLastFetchUtc = DateTime.MinValue;
        private Rectangle _resizeStartBounds;
        private bool _resizeStartCaptured;

        private ContextMenuStrip _menu;
        private bool _initialized;
        private bool _isClosing;
        private bool _dragging;
        private bool _dragMoved;
        private Point _dragStartCursor;
        private Point _dragStartWindow;

        private bool _hostFullscreen;
        private bool _htmlFullscreen;
        private bool _fullscreenApplied;
        private Rectangle _fullscreenRestoreBounds;
        private FormWindowState _preFullscreenState = FormWindowState.Normal;

        private bool _loginFlow;
        private bool _showingErrorPage;
        private bool _isPageOnPlayer = true;
        private string _lastNavigationUri;

        public PlayerForm(AppOptions options)
        {
            _options = options;
            _settings = AppSettings.Load(options.SettingsFile);
            // Always launch with the Following sidebar and the chat window hidden; both can be
            // opened during the session.
            _settings.SidebarVisible = false;
            _settings.ChatOpen = false;
            _sidebarVisible = false;

            string argChannel = AppSettings.NormalizeChannel(options.Channel);
            string channel = argChannel ?? _settings.Channel;
            if (string.IsNullOrEmpty(channel))
            {
                channel = AppSettings.DefaultChannel;
            }
            _channel = channel;
            _playerUrl = AppSettings.BuildPlayerUrl(_channel);

            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            MinimizeBox = true;
            MaximizeBox = true;
            BackColor = Color.FromArgb(13, 13, 15);
            ForeColor = Color.FromArgb(239, 239, 241);
            Font = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
            Padding = new Padding(0);
            MinimumSize = new Size(600, 360);
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            KeyPreview = true;
            DoubleBuffered = true;
            TopMost = _settings.TopMost;
            UpdateWindowTitle();
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            _dragTimer = new Timer();
            _dragTimer.Interval = 10;
            _dragTimer.Tick += OnDragTick;

            _loginReturnTimer = new Timer();
            _loginReturnTimer.Interval = 650;
            _loginReturnTimer.Tick += OnLoginReturnTick;

            _followsRefreshTimer = new Timer();
            _followsRefreshTimer.Interval = 60000;
            _followsRefreshTimer.Tick += OnFollowsRefreshTick;

            _chatSender = new ChatSenderService();

            _webView = new WebView2();
            _webView.BackColor = Color.Black;
            _webView.DefaultBackgroundColor = Color.FromArgb(13, 13, 15);
            Controls.Add(_webView);

            _sidebar = new FollowsSidebar();
            _sidebar.Visible = false;
            _sidebar.ChannelSelected += OnSidebarChannelSelected;
            _sidebar.LoginRequested += OnSidebarLoginRequested;
            _sidebar.RefreshRequested += OnSidebarRefreshRequested;
            Controls.Add(_sidebar);

            Rectangle initialBounds = FitWindowAspect(ComputeInitialBounds(), _sidebarVisible);
            Bounds = initialBounds;
            _settings.X = initialBounds.X;
            _settings.Y = initialBounds.Y;
            _settings.Width = initialBounds.Width;
            _settings.Height = initialBounds.Height;
            _settings.HasBounds = true;
            ResumeLayout(false);

            Shown += OnShownAsync;
            FormClosing += OnFormClosing;
        }

        private bool IsFullscreenActive
        {
            get { return _hostFullscreen || _htmlFullscreen; }
        }

        // ------------------------------------------------------------------
        // Startup / WebView2 setup
        // ------------------------------------------------------------------

        private Rectangle ComputeInitialBounds()
        {
            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            if (_settings.HasBounds && _settings.Width >= 320 && _settings.Height >= 180)
            {
                Rectangle saved = new Rectangle(_settings.X, _settings.Y, _settings.Width, _settings.Height);
                Rectangle visible = ClampToVisible(saved);
                if (visible.Width >= 320 && visible.Height >= 180)
                {
                    return visible;
                }
            }
            else if (_settings.HasSideBounds && _settings.SideWidth >= 320 && _settings.SideHeight >= 180)
            {
                // No hidden-sidebar bounds yet, but the window was used with the sidebar visible.
                // Derive hidden-sidebar bounds that keep the same video size/position.
                int sideDpi = GetCurrentDpi();
                int side = SidebarWidthForHeight(_settings.SideHeight, sideDpi);
                Rectangle derived = new Rectangle(_settings.SideX, _settings.SideY,
                    Math.Max(600, _settings.SideWidth - side), _settings.SideHeight);
                Rectangle visible = ClampToVisible(derived);
                if (visible.Width >= 320 && visible.Height >= 180)
                {
                    return visible;
                }
            }

            int sidebarWidth = _sidebarVisible ? CurrentSidebarWidth() : 0;
            int maxTotalWidth = Math.Max(640, (int)Math.Round(workArea.Width * 0.94));
            int maxHeight = Math.Max(360, (int)Math.Round(workArea.Height * 0.90));
            int videoWidth = 1024;
            int totalWidth = videoWidth + sidebarWidth;
            if (totalWidth > maxTotalWidth)
            {
                totalWidth = maxTotalWidth;
                videoWidth = Math.Max(360, totalWidth - sidebarWidth);
                totalWidth = videoWidth + sidebarWidth;
            }
            int height = (int)Math.Round(videoWidth * 9.0 / 16.0);
            if (height > maxHeight)
            {
                height = maxHeight;
                videoWidth = (int)Math.Round(height * 16.0 / 9.0);
                totalWidth = videoWidth + sidebarWidth;
                if (totalWidth > workArea.Width)
                {
                    totalWidth = workArea.Width;
                }
            }
            int width = Math.Min(totalWidth, workArea.Width);
            height = Math.Min(height, workArea.Height);
            width -= width % 2;
            height -= height % 2;
            int x = workArea.X + (workArea.Width - width) / 2;
            int y = workArea.Y + (workArea.Height - height) / 2;
            return new Rectangle(x, y, width, height);
        }

        private int AspectWidthForHeight(int totalHeight, bool sidebarVisible)
        {
            int pad = Grip * 2;
            int innerHeight = Math.Max(1, totalHeight - pad);
            int side = sidebarVisible ? SidebarWidthForHeight(totalHeight, GetCurrentDpi()) : 0;
            return (int)Math.Round(VideoAspect * innerHeight) + pad + side;
        }

        private int AspectHeightForWidth(int totalWidth, bool sidebarVisible)
        {
            int pad = Grip * 2;
            int dpi = GetCurrentDpi();
            int side = sidebarVisible
                ? SidebarWidthForHeight(Bounds.Height > 0 ? Bounds.Height : MinTotalHeight, dpi)
                : 0;
            int height = (int)Math.Round(Math.Max(1, totalWidth - pad - side) / VideoAspect) + pad;
            if (sidebarVisible)
            {
                // Sidebar width scales with height (same as the docked chat); iterate to settle.
                for (int i = 0; i < 4; i++)
                {
                    int nextSide = SidebarWidthForHeight(height, dpi);
                    int nextHeight = (int)Math.Round(Math.Max(1, totalWidth - pad - nextSide) / VideoAspect) + pad;
                    if (nextHeight == height && nextSide == side)
                    {
                        break;
                    }
                    side = nextSide;
                    height = nextHeight;
                }
            }
            return height;
        }

        // Keeps the video area at 16:9 while the sidebar sits flush beside it. The windowed
        // sidebar has the same height-dependent width as the docked chat window.
        private Rectangle FitWindowAspect(Rectangle desired, bool sidebarVisible)
        {
            int pad = Grip * 2;
            int dpi = GetCurrentDpi();
            Rectangle workArea = Screen.FromRectangle(desired).WorkingArea;
            int minimumHeight = Math.Min(MinTotalHeight, Math.Max(120, workArea.Height));

            int targetHeight = desired.Height;
            if (targetHeight > workArea.Height)
            {
                targetHeight = workArea.Height;
            }
            if (targetHeight < minimumHeight)
            {
                targetHeight = minimumHeight;
            }
            int side = sidebarVisible ? SidebarWidthForHeight(targetHeight, dpi) : 0;
            int targetWidth = AspectWidthForHeight(targetHeight, sidebarVisible);
            if (targetWidth > workArea.Width)
            {
                int maxHeightForWidth = (int)Math.Floor((workArea.Width - pad - side) * 9.0 / 16.0) + pad;
                if (sidebarVisible)
                {
                    int settledSide = SidebarWidthForHeight(Math.Max(1, maxHeightForWidth), dpi);
                    maxHeightForWidth = (int)Math.Floor((workArea.Width - pad - settledSide) * 9.0 / 16.0) + pad;
                }
                if (maxHeightForWidth < 1)
                {
                    maxHeightForWidth = 1;
                }
                targetHeight = Math.Min(targetHeight, maxHeightForWidth);
                if (targetHeight < minimumHeight)
                {
                    targetHeight = Math.Min(minimumHeight, maxHeightForWidth);
                    if (targetHeight < 1)
                    {
                        targetHeight = 1;
                    }
                }
                targetWidth = AspectWidthForHeight(targetHeight, sidebarVisible);
                if (targetWidth > workArea.Width)
                {
                    targetWidth = workArea.Width;
                }
            }

            int x = desired.X;
            if (x + targetWidth > workArea.Right)
            {
                x = workArea.Right - targetWidth;
            }
            if (x < workArea.Left)
            {
                x = workArea.Left;
            }
            int y = desired.Y;
            if (y + targetHeight > workArea.Bottom)
            {
                y = workArea.Bottom - targetHeight;
            }
            if (y < workArea.Top)
            {
                y = workArea.Top;
            }
            return new Rectangle(x, y, targetWidth, targetHeight);
        }

        private void HandleAspectSizing(ref Message m)
        {
            ResizeRect rect = (ResizeRect)Marshal.PtrToStructure(m.LParam, typeof(ResizeRect));
            int edge = m.WParam.ToInt32();

            Rectangle start = _resizeStartBounds;
            if (start.Width < 100 || start.Height < 100)
            {
                start = Bounds;
            }

            bool left = edge == WMSZ_LEFT || edge == WMSZ_TOPLEFT || edge == WMSZ_BOTTOMLEFT;
            bool top = edge == WMSZ_TOP || edge == WMSZ_TOPLEFT || edge == WMSZ_TOPRIGHT;
            bool horizontalEdge = edge == WMSZ_LEFT || edge == WMSZ_RIGHT;
            bool verticalEdge = edge == WMSZ_TOP || edge == WMSZ_BOTTOM;

            int proposedWidth = rect.Right - rect.Left;
            int proposedHeight = rect.Bottom - rect.Top;

            bool widthDriven;
            if (horizontalEdge)
            {
                widthDriven = true;
            }
            else if (verticalEdge)
            {
                widthDriven = false;
            }
            else
            {
                int dw = Math.Abs(proposedWidth - start.Width);
                int dh = Math.Abs(proposedHeight - start.Height);
                widthDriven = (dw / VideoAspect) >= dh;
            }

            int newWidth;
            int newHeight;
            int minimumHeight = MinTotalHeight;
            if (widthDriven)
            {
                newWidth = proposedWidth;
                int minWidth = AspectWidthForHeight(minimumHeight, _sidebarVisible);
                if (newWidth < minWidth)
                {
                    newWidth = minWidth;
                }
                newHeight = AspectHeightForWidth(newWidth, _sidebarVisible);
                if (newHeight < minimumHeight)
                {
                    newHeight = minimumHeight;
                    newWidth = AspectWidthForHeight(newHeight, _sidebarVisible);
                }
            }
            else
            {
                newHeight = Math.Max(minimumHeight, proposedHeight);
                newWidth = AspectWidthForHeight(newHeight, _sidebarVisible);
            }

            if (left)
            {
                rect.Left = rect.Right - newWidth;
            }
            else
            {
                rect.Right = rect.Left + newWidth;
            }
            if (top)
            {
                rect.Top = rect.Bottom - newHeight;
            }
            else
            {
                rect.Bottom = rect.Top + newHeight;
            }

            Marshal.StructureToPtr(rect, m.LParam, false);
            m.Result = (IntPtr)1;
        }

        // Windowed Following panel width: identical to the docked chat window width for the
        // same window height (proportional to height, clamped between 300 and 640 logical px).
        private int SidebarWidthForHeight(int totalHeight, int dpi)
        {
            if (dpi < 72 || dpi > 480)
            {
                dpi = 96;
            }
            int minWidth = (int)Math.Round(300.0 * dpi / 96.0);
            int maxWidth = (int)Math.Round(640.0 * dpi / 96.0);
            int width = (int)Math.Round(Math.Max(1, totalHeight) * GetChatDockRatio());
            if (width < minWidth)
            {
                width = minWidth;
            }
            if (width > maxWidth)
            {
                width = maxWidth;
            }
            return width;
        }

        private int CurrentSidebarWidth()
        {
            int height = Bounds.Height > 0 ? Bounds.Height : MinTotalHeight;
            return SidebarWidthForHeight(height, GetCurrentDpi());
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutContent();
        }

        private void LayoutContent()
        {
            if (_webView == null || _sidebar == null)
            {
                return;
            }
            Rectangle inner = DisplayRectangle;
            if (inner.Width <= 0 || inner.Height <= 0)
            {
                return;
            }
            if (IsFullscreenActive)
            {
                // Fullscreen: the Following list is a fixed overlay panel on top of the video
                // instead of a docked sidebar, and the video keeps the full window area.
                _webView.Bounds = inner;
                if (_sidebarVisible)
                {
                    _sidebar.SetOverlayMode(true);
                    _sidebar.Visible = true;
                    _sidebar.Bounds = ComputeOverlayPanelBounds();
                    _sidebar.BringToFront();
                }
                else
                {
                    _sidebar.Visible = false;
                }
                return;
            }

            _sidebar.SetOverlayMode(false);
            if (_sidebarVisible)
            {
                // Flush against the video (no gap/black strip) with the same width as the docked
                // chat window for the current height.
                int sidebarWidth = Math.Min(CurrentSidebarWidth(), Math.Max(160, inner.Width - 160));
                _sidebar.Visible = true;
                _sidebar.Bounds = new Rectangle(inner.Right - sidebarWidth, inner.Top, sidebarWidth, inner.Height);
                _webView.Bounds = new Rectangle(inner.Left, inner.Top, Math.Max(1, inner.Width - sidebarWidth), inner.Height);
            }
            else
            {
                _sidebar.Visible = false;
                _webView.Bounds = inner;
            }
        }

        private Rectangle ComputeOverlayPanelBounds()
        {
            Rectangle inner = DisplayRectangle;
            int dpi = GetCurrentDpi();
            int width = (int)Math.Round(360.0 * dpi / 96.0);
            int rightMargin = (int)Math.Round(48.0 * dpi / 96.0);
            int topMargin = (int)Math.Round(42.0 * dpi / 96.0);
            int bottomMargin = (int)Math.Round(42.0 * dpi / 96.0);
            int edge = (int)Math.Round(10.0 * dpi / 96.0);
            if (inner.Width <= 0 || inner.Height <= 0)
            {
                return Rectangle.Empty;
            }
            // Fullscreen chat/Following overlays stretch down to the bottom margin (the white
            // guide line) instead of using a fixed height, so both panels share the tall layout.
            width = Math.Max(220, Math.Min(width, inner.Width - rightMargin - edge));
            int height = Math.Max(220, inner.Height - topMargin - bottomMargin);
            int x = inner.Right - rightMargin - width;
            int y = inner.Top + topMargin;
            return new Rectangle(x, y, width, height);
        }

        private Rectangle ComputeOverlayPanelScreenBounds()
        {
            Rectangle local = ComputeOverlayPanelBounds();
            if (local.IsEmpty)
            {
                return Rectangle.Empty;
            }
            Point screen = PointToScreen(local.Location);
            return new Rectangle(screen.X, screen.Y, local.Width, local.Height);
        }

        private double GetChatDockRatio()
        {
            if (_settings.ChatHasBounds && _settings.ChatWidth >= 280 && _settings.ChatHeight >= 320)
            {
                double ratio = (double)_settings.ChatWidth / _settings.ChatHeight;
                if (ratio >= 0.30 && ratio <= 0.85)
                {
                    return ratio;
                }
            }
            return 0.58;
        }

        // Windowed chat is docked to the right edge of the video window: same height, attached
        // right side, and width scales with the video window height.
        private Rectangle ComputeDockedChatBounds()
        {
            Rectangle main = Bounds;
            int dpi = GetCurrentDpi();
            int gap = (int)Math.Round(8.0 * dpi / 96.0);
            int minWidth = (int)Math.Round(300.0 * dpi / 96.0);
            int maxWidth = (int)Math.Round(640.0 * dpi / 96.0);
            int width = (int)Math.Round(main.Height * GetChatDockRatio());
            width = Math.Max(minWidth, Math.Min(maxWidth, width));
            return new Rectangle(main.Right + gap, main.Top, width, main.Height);
        }

        private void UpdateDockedChatWindow()
        {
            if (_isClosing || IsDisposed || IsFullscreenActive)
            {
                return;
            }
            ChatForm form = _chatForm;
            if (form == null || form.IsDisposed || form.IsOverlayMode || !form.Visible)
            {
                return;
            }
            if (WindowState != FormWindowState.Normal || form.WindowState != FormWindowState.Normal)
            {
                return;
            }
            Rectangle target = ComputeDockedChatBounds();
            if (form.Bounds != target)
            {
                form.Bounds = target;
            }
        }

        // The windowed chat can be dragged by its header while it is active, but it always
        // returns to its docked place beside the main window when the move ends.
        private void OnChatWindowMoved()
        {
            ChatForm form = _chatForm;
            if (form == null || form.IsDisposed || form.IsOverlayMode || IsFullscreenActive)
            {
                return;
            }
            if (form.WindowState != FormWindowState.Normal)
            {
                return;
            }
            // Drags while the main window is minimized are ignored (its bounds are off-screen);
            // restoring the main window brings the chat back to its docked position.
            if (WindowState != FormWindowState.Normal || !Visible)
            {
                return;
            }
            bool hadOffset = _settings.ChatOffsetX != 0 || _settings.ChatOffsetY != 0;
            _settings.ChatOffsetX = 0;
            _settings.ChatOffsetY = 0;
            if (hadOffset)
            {
                SaveSettings();
            }
            UpdateDockedChatWindow();
            Logger.Write("Chat snapped back to docked position.");
        }

        private void OnChatWindowRestored()
        {
            BeginInvoke(new Action(delegate
            {
                UpdateDockedChatWindow();
                UpdateToggleButtons();
            }));
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            UpdateDockedChatWindow();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateDockedChatWindow();
            if (_sidebarVisible && !IsFullscreenActive && _sidebar != null && _webView != null)
            {
                LayoutContent();
            }
        }

        private int GetCurrentDpi()
        {
            uint dpi = 96;
            try
            {
                if (IsHandleCreated)
                {
                    dpi = Native.GetDpiForWindow(Handle);
                }
                else
                {
                    dpi = Native.GetDpiForSystem();
                }
            }
            catch
            {
                dpi = 96;
            }
            if (dpi < 72 || dpi > 480)
            {
                dpi = 96;
            }
            return (int)dpi;
        }

        private Rectangle ClampToVisible(Rectangle saved)
        {
            Rectangle bestScreen = Rectangle.Empty;
            long bestArea = 0;
            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle inter = Rectangle.Intersect(saved, screen.WorkingArea);
                long area = (long)inter.Width * inter.Height;
                if (area > bestArea)
                {
                    bestArea = area;
                    bestScreen = screen.WorkingArea;
                }
            }
            if (bestArea <= 0 || bestScreen.IsEmpty)
            {
                return Rectangle.Empty;
            }
            Rectangle intersection = Rectangle.Intersect(saved, bestScreen);
            if (intersection.Width < 80 || intersection.Height < 50)
            {
                return Rectangle.Empty;
            }

            int minW = Math.Min(MinimumSize.Width, bestScreen.Width);
            int minH = Math.Min(MinimumSize.Height, bestScreen.Height);
            int width = Math.Max(minW, Math.Min(saved.Width, bestScreen.Width));
            int height = Math.Max(minH, Math.Min(saved.Height, bestScreen.Height));
            int x = Math.Max(bestScreen.Left, Math.Min(saved.X, bestScreen.Right - width));
            int y = Math.Max(bestScreen.Top, Math.Min(saved.Y, bestScreen.Bottom - height));
            return new Rectangle(x, y, width, height);
        }

        private async void OnShownAsync(object sender, EventArgs e)
        {
            if (_initialized)
            {
                return;
            }
            _initialized = true;

            try
            {
                Native.EnableTaskbarMinimize(Handle);
                Logger.Write("Window shown: " + Bounds + " channel=" + _channel + " profile=" + _options.ProfileDir);
                string browserArgs = "--autoplay-policy=no-user-gesture-required --disable-features=CalculateNativeWinOcclusion";
                if (_options.RemoteDebuggingPort > 0)
                {
                    browserArgs += " --remote-debugging-port=" + _options.RemoteDebuggingPort.ToString(CultureInfo.InvariantCulture)
                        + " --remote-allow-origins=*";
                }

                CoreWebView2EnvironmentOptions envOptions = new CoreWebView2EnvironmentOptions(browserArgs, null, null, false, null);
                CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, _options.ProfileDir, envOptions);
                _environment = environment;
                Logger.Write("WebView2 runtime: " + CoreWebView2Environment.GetAvailableBrowserVersionString());
                await _webView.EnsureCoreWebView2Async(environment);
                if (_isClosing || IsDisposed)
                {
                    return;
                }

                CoreWebView2 core = _webView.CoreWebView2;
                ConfigureCore(core);
                await core.AddScriptToExecuteOnDocumentCreatedAsync(PageAssets.InjectedScript);
                if (_isClosing || IsDisposed)
                {
                    return;
                }

                Logger.Write("WebView2 ready.");
                if (_options.StartFullscreen)
                {
                    _hostFullscreen = true;
                    ApplyFullscreenState();
                }
                NavigateToPlayer();
                _followsRefreshTimer.Start();
                RefreshFollows(false);
            }
            catch (Exception ex)
            {
                Logger.Write("INIT ERROR: " + ex);
                if (_isClosing || IsDisposed)
                {
                    return;
                }
                bool missingRuntime = ex is WebView2RuntimeNotFoundException;
                string message = missingRuntime
                    ? "Primetime Twitch Player needs the Microsoft Edge WebView2 Runtime, which is not installed on this PC.\n\nOpen the download page now?"
                    : "Primetime Twitch Player could not start its embedded browser.\n\n" + ex.Message + "\n\nOpen the WebView2 download page?";
                DialogResult result = MessageBox.Show(this, message, "Primetime Twitch Player", MessageBoxButtons.YesNo,
                    missingRuntime ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
                if (result == DialogResult.Yes)
                {
                    OpenExternal("https://developer.microsoft.com/microsoft-edge/webview2/");
                }
                BeginInvoke(new Action(Close));
            }
        }

        private void ConfigureCore(CoreWebView2 core)
        {
            CoreWebView2Settings settings = core.Settings;
            settings.AreDevToolsEnabled = false;
            settings.AreDefaultContextMenusEnabled = true;
            settings.AreBrowserAcceleratorKeysEnabled = true;
            settings.IsStatusBarEnabled = false;
            settings.IsZoomControlEnabled = false;
            settings.IsPinchZoomEnabled = false;
            settings.IsSwipeNavigationEnabled = false;
            settings.IsBuiltInErrorPageEnabled = false;
            settings.IsPasswordAutosaveEnabled = false;
            settings.IsGeneralAutofillEnabled = false;
            settings.IsWebMessageEnabled = true;
            settings.AreHostObjectsAllowed = false;

            core.WebMessageReceived += OnWebMessageReceived;
            core.NavigationStarting += OnNavigationStarting;
            core.NavigationCompleted += OnNavigationCompleted;
            core.SourceChanged += OnSourceChanged;
            core.DocumentTitleChanged += OnDocumentTitleChanged;
            core.NewWindowRequested += OnNewWindowRequested;
            core.ContainsFullScreenElementChanged += OnContainsFullScreenElementChanged;
            core.ProcessFailed += OnProcessFailed;
        }

        // ------------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------------

        private void NavigateToPlayer()
        {
            _loginReturnTimer.Stop();
            _loginFlow = false;
            _showingErrorPage = false;
            _isPageOnPlayer = true;
            _lastNavigationUri = _playerUrl;
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            Logger.Write("NavigateToPlayer: " + _playerUrl);
            try
            {
                core.Navigate(_playerUrl);
            }
            catch (Exception ex)
            {
                Logger.Write("NavigateToPlayer failed: " + ex.Message);
            }
        }

        private void NavigateTo(string url)
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            Logger.Write("NavigateTo: " + url);
            try
            {
                core.Navigate(url);
            }
            catch (Exception ex)
            {
                Logger.Write("NavigateTo failed: " + ex.Message);
            }
        }

        private CoreWebView2 CurrentCore
        {
            get
            {
                if (_webView == null || _isClosing || IsDisposed)
                {
                    return null;
                }
                try
                {
                    return _webView.CoreWebView2;
                }
                catch
                {
                    return null;
                }
            }
        }

        private void OnNavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            string uriText = e.Uri ?? string.Empty;
            Logger.Write("NavigationStarting: " + SummarizeUri(uriText) + (e.IsRedirected ? " (redirect)" : string.Empty));

            Uri uri;
            if (!Uri.TryCreate(uriText, UriKind.Absolute, out uri))
            {
                return;
            }

            string scheme = uri.Scheme.ToLowerInvariant();
            if (scheme == "http" || scheme == "https" || scheme == "about" || scheme == "data")
            {
                if (!_showingErrorPage)
                {
                    _lastNavigationUri = uriText;
                }
                if (scheme == "http" || scheme == "https")
                {
                    if (IsAuthUrl(uri))
                    {
                        if (!_loginFlow)
                        {
                            Logger.Write("Auth URL detected; login flow active.");
                        }
                        _loginFlow = true;
                        _loginReturnTimer.Stop();
                    }
                    _isPageOnPlayer = IsPlayerHost(uri);
                }
                return;
            }

            e.Cancel = true;
            if (scheme == "mailto" || scheme == "tel")
            {
                OpenExternal(uriText);
            }
            Logger.Write("Blocked URI scheme: " + scheme);
        }

        private void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            Logger.Write("NavigationCompleted: success=" + e.IsSuccess + " status=" + e.WebErrorStatus + " http=" + e.HttpStatusCode);
            if (e.IsSuccess)
            {
                UpdateToggleButtons();
                return;
            }
            if (_isClosing || _showingErrorPage)
            {
                return;
            }
            // A newer navigation (for example, returning from login) can make WebView2 abort the
            // previous one. ConnectionAborted is also reported for a navigation that is actually
            // continuing, so neither status should be treated as a connectivity failure.
            if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled
                || e.WebErrorStatus == CoreWebView2WebErrorStatus.ConnectionAborted)
            {
                return;
            }
            string failedUri = _lastNavigationUri;
            if (!IsHttpUri(failedUri))
            {
                return;
            }
            Logger.Write("Showing error page for " + failedUri + " (" + e.WebErrorStatus + ")");
            ShowErrorPage(failedUri, e.WebErrorStatus.ToString());
        }

        private void ShowErrorPage(string failedUri, string status)
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            _showingErrorPage = true;
            _loginFlow = false;
            _loginReturnTimer.Stop();
            _isPageOnPlayer = false;
            try
            {
                core.NavigateToString(PageAssets.BuildErrorPage(failedUri + " - " + status));
            }
            catch (Exception ex)
            {
                Logger.Write("ShowErrorPage failed: " + ex.Message);
            }
        }

        private void RetryFromError()
        {
            if (!_showingErrorPage)
            {
                return;
            }
            _showingErrorPage = false;
            _loginFlow = false;
            NavigateToPlayer();
        }

        private void OnSourceChanged(object sender, CoreWebView2SourceChangedEventArgs e)
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            string uriText = core.Source;
            Logger.Write("SourceChanged: " + SummarizeUri(uriText));
            if (_showingErrorPage)
            {
                return;
            }
            Uri uri;
            if (!Uri.TryCreate(uriText, UriKind.Absolute, out uri))
            {
                return;
            }
            if (uri.Scheme != "http" && uri.Scheme != "https")
            {
                return;
            }

            _isPageOnPlayer = IsPlayerHost(uri);
            if (IsAuthUrl(uri))
            {
                _loginFlow = true;
                _loginReturnTimer.Stop();
            }
            if (_loginFlow && IsLoggedInLanding(uri))
            {
                _loginFlow = false;
                Logger.Write("Login landing detected; returning to player shortly.");
                _loginReturnTimer.Stop();
                _loginReturnTimer.Start();
            }
        }

        private void OnLoginReturnTick(object sender, EventArgs e)
        {
            _loginReturnTimer.Stop();
            if (_isClosing || IsDisposed || _showingErrorPage)
            {
                return;
            }
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            Uri uri;
            if (Uri.TryCreate(core.Source, UriKind.Absolute, out uri) && IsPlayerHost(uri))
            {
                return;
            }
            Logger.Write("Returning to player after login.");
            NavigateToPlayer();
            RefreshFollows(false);
            ReloadChat();
        }

        private void OnDocumentTitleChanged(object sender, object e)
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            string title = core.DocumentTitle ?? string.Empty;
            if (title.Length > 160)
            {
                title = title.Substring(0, 160);
            }
            Logger.Write("DocumentTitle: " + title);
        }

        private void OnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            string uriText = e.Uri ?? string.Empty;
            Logger.Write("NewWindowRequested: " + uriText);
            Uri uri;
            if (Uri.TryCreate(uriText, UriKind.Absolute, out uri))
            {
                if ((uri.Scheme == "http" || uri.Scheme == "https") && IsTwitchHost(uri.Host))
                {
                    if (IsAuthUrl(uri))
                    {
                        _loginFlow = true;
                        _loginReturnTimer.Stop();
                    }
                    _showingErrorPage = false;
                    NavigateTo(uriText);
                    return;
                }
                if (uri.Scheme == "http" || uri.Scheme == "https")
                {
                    OpenExternal(uriText);
                }
            }
        }

        private void OnProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs e)
        {
            Logger.Write("ProcessFailed: " + e.ProcessFailedKind);
            if (_isClosing || IsDisposed)
            {
                return;
            }
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited
                || e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive
                || e.ProcessFailedKind == CoreWebView2ProcessFailedKind.FrameRenderProcessExited)
            {
                _showingErrorPage = false;
                _loginFlow = false;
                _loginReturnTimer.Stop();
                BeginInvoke(new Action(delegate
                {
                    CoreWebView2 core = CurrentCore;
                    if (core == null)
                    {
                        return;
                    }
                    try
                    {
                        core.Reload();
                    }
                    catch (Exception ex)
                    {
                        Logger.Write("Reload after crash failed: " + ex.Message);
                    }
                }));
            }
            else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            {
                BeginInvoke(new Action(delegate
                {
                    if (_isClosing || IsDisposed)
                    {
                        return;
                    }
                    MessageBox.Show(this, "The embedded browser process stopped unexpectedly. Primetime Twitch Player will close; start it again to continue.",
                        "Primetime Twitch Player", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                }));
            }
        }

        // ------------------------------------------------------------------
        // Commands from the page and the native menu
        // ------------------------------------------------------------------

        private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string raw = null;
            try
            {
                raw = e.TryGetWebMessageAsString();
            }
            catch
            {
                return;
            }
            if (string.IsNullOrEmpty(raw) || !raw.StartsWith("tb:", StringComparison.Ordinal))
            {
                return;
            }
            string command = raw.Substring(3);
            if (command.StartsWith("type:", StringComparison.Ordinal))
            {
                // Never log typed characters.
                HandleTypedCharacter(command.Substring(5));
                return;
            }
            if (command.StartsWith("drag-start:", StringComparison.Ordinal))
            {
                Logger.Write("Command: drag-start");
                string[] parts = command.Substring(11).Split(',');
                int screenX;
                int screenY;
                if (parts.Length == 2
                    && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out screenX)
                    && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out screenY))
                {
                    BeginWindowDrag(screenX, screenY);
                }
                return;
            }
            if (command.StartsWith("resize-start:", StringComparison.Ordinal))
            {
                BeginNativeResize(command.Substring(13));
                return;
            }
            Logger.Write("Command: " + command);
            switch (command)
            {
                case "drag-start":
                    BeginWindowDrag();
                    break;
                case "drag-end":
                    // Ignore an early pointercancel while the left button is still held; the drag
                    // timer ends the move itself as soon as the button is released.
                    if ((Native.GetAsyncKeyState(Native.VK_LBUTTON) & 0x8000) == 0)
                    {
                        EndWindowDrag(true);
                    }
                    break;
                case "toggle-fullscreen":
                    ToggleFullscreen();
                    break;
                case "toggle-topmost":
                    ToggleTopMost();
                    break;
                case "toggle-sidebar":
                    ToggleSidebar();
                    break;
                case "refresh-follows":
                    RefreshFollows(true);
                    break;
                case "toggle-chat":
                    ToggleChat();
                    break;
                case "reload":
                    ReloadPage();
                    break;
                case "channel":
                    BeginInvoke(new Action(ChangeChannel));
                    break;
                case "login":
                    StartLogin();
                    break;
                case "player":
                    NavigateToPlayer();
                    break;
                case "minimize":
                    MinimizeWindow();
                    break;
                case "exit":
                    Close();
                    break;
                case "menu":
                    ShowAppMenu();
                    break;
                case "help":
                    BeginInvoke(new Action(ShowHelp));
                    break;
                case "escape":
                    HandleEscape();
                    break;
                case "retry":
                    RetryFromError();
                    break;
                case "open-browser":
                    OpenPlayerInBrowser();
                    break;
            }
        }

        private void ShowAppMenu()
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            CloseMenu();

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new DarkMenuRenderer();
            menu.ShowCheckMargin = true;
            menu.ShowImageMargin = false;
            menu.BackColor = Color.FromArgb(24, 24, 27);
            menu.ForeColor = Color.FromArgb(239, 239, 241);
            menu.Font = Font;
            menu.Padding = new Padding(4, 5, 4, 5);

            ToolStripMenuItem header = new ToolStripMenuItem("Player: " + _channel);
            header.Enabled = false;
            menu.Items.Add(header);
            menu.Items.Add(new ToolStripSeparator());

            AddMenuItem(menu, "Reload", "F5", true, false, delegate { ReloadPage(); });
            AddMenuItem(menu, "Change channel...", "Ctrl+K", true, false, delegate { BeginInvoke(new Action(ChangeChannel)); });
            menu.Items.Add(new ToolStripSeparator());

            AddMenuItem(menu, "Fullscreen", "F11", true, IsFullscreenActive, delegate { ToggleFullscreen(); });
            AddMenuItem(menu, "Always on top", "F8", true, TopMost, delegate { ToggleTopMost(); });
            AddMenuItem(menu, "Following sidebar", "F9", true, _sidebarVisible, delegate { ToggleSidebar(); });
            AddMenuItem(menu, "Refresh followed channels", "F10", _sidebarVisible, false, delegate { RefreshFollows(true); });
            AddMenuItem(menu, "Chat window", "F7", true, IsChatVisible(), delegate { ToggleChat(); });
            AddMenuItem(menu, "Minimize", "Ctrl+M", true, false, delegate { MinimizeWindow(); });
            menu.Items.Add(new ToolStripSeparator());

            bool canReturn = !_isPageOnPlayer || _showingErrorPage;
            AddMenuItem(menu, "Back to player", "Ctrl+B", canReturn, false, delegate { NavigateToPlayer(); });
            AddMenuItem(menu, "Log in to Twitch...", "Ctrl+L", true, false, delegate { StartLogin(); });
            AddMenuItem(menu, "Open player in browser", null, true, false, delegate { OpenPlayerInBrowser(); });
            menu.Items.Add(new ToolStripSeparator());

            AddMenuItem(menu, "Keyboard shortcuts...", "F1", true, false, delegate { BeginInvoke(new Action(ShowHelp)); });
            AddMenuItem(menu, "Exit", "Alt+F4", true, false, delegate { Close(); });

            menu.Closed += delegate
            {
                if (ReferenceEquals(_menu, menu))
                {
                    _menu = null;
                }
                try
                {
                    BeginInvoke(new Action(menu.Dispose));
                }
                catch
                {
                    menu.Dispose();
                }
            };

            _menu = menu;
            Point cursor = Cursor.Position;
            Size menuSize = menu.GetPreferredSize(Size.Empty);
            Rectangle workArea = Screen.FromPoint(cursor).WorkingArea;
            int x = cursor.X;
            int y = cursor.Y;
            if (x + menuSize.Width > workArea.Right)
            {
                x = workArea.Right - menuSize.Width;
            }
            if (y + menuSize.Height > workArea.Bottom)
            {
                y = workArea.Bottom - menuSize.Height;
            }
            if (x < workArea.Left)
            {
                x = workArea.Left;
            }
            if (y < workArea.Top)
            {
                y = workArea.Top;
            }
            menu.Show(new Point(x, y));
        }

        private static ToolStripMenuItem AddMenuItem(ContextMenuStrip menu, string text, string shortcut, bool enabled, bool isChecked, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ShortcutKeyDisplayString = shortcut;
            item.Enabled = enabled;
            item.Checked = isChecked;
            if (onClick != null)
            {
                item.Click += onClick;
            }
            menu.Items.Add(item);
            return item;
        }

        private void CloseMenu()
        {
            if (_menu != null)
            {
                ContextMenuStrip old = _menu;
                _menu = null;
                try
                {
                    old.Close();
                }
                catch
                {
                }
            }
        }

        private void ReloadPage()
        {
            if (_showingErrorPage)
            {
                _showingErrorPage = false;
                NavigateToPlayer();
                return;
            }
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            Logger.Write("Reloading page.");
            try
            {
                core.Reload();
            }
            catch (Exception ex)
            {
                Logger.Write("Reload failed: " + ex.Message);
            }
        }

        private void StartLogin()
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            _loginFlow = true;
            _loginReturnTimer.Stop();
            _showingErrorPage = false;
            Logger.Write("Starting Twitch login flow.");
            NavigateTo(TwitchLoginUrl);
        }

        private void ChangeChannel()
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            using (ChannelDialog dialog = new ChannelDialog(_channel))
            {
                dialog.TopMost = TopMost;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                string newChannel = dialog.Channel;
                if (newChannel == _channel)
                {
                    NavigateToPlayer();
                    return;
                }
                SetChannel(newChannel);
            }
        }

        private void SetChannel(string newChannel)
        {
            string normalized = AppSettings.NormalizeChannel(newChannel);
            if (normalized == null)
            {
                return;
            }
            _channel = normalized;
            _lastCurrentViewers = null;
            _currentCategory = _sidebar.GetCategoryForChannel(_channel);
            _playerUrl = AppSettings.BuildPlayerUrl(_channel);
            _settings.Channel = normalized;
            SaveSettings();
            UpdateWindowTitle();
            _sidebar.SetActiveChannel(_channel);
            _sidebar.SetActiveCategory(_currentCategory);
            UpdateChatChannel();
            Logger.Write("Channel changed to " + _channel);
            NavigateToPlayer();
            RefreshChatViewersAsync();
        }

        private void UpdateWindowTitle()
        {
            Text = "Primetime Twitch Player \u2014 " + _channel;
        }

        private void MinimizeWindow()
        {
            if (IsFullscreenActive)
            {
                ExitFullscreen();
            }
            WindowState = FormWindowState.Minimized;
        }

        private void ToggleTopMost()
        {
            TopMost = !TopMost;
            if (_chatForm != null && !_chatForm.IsDisposed)
            {
                _chatForm.TopMost = _chatForm.IsOverlayMode ? true : TopMost;
            }
            _settings.TopMost = TopMost;
            SaveSettings();
            Logger.Write("TopMost=" + TopMost);
        }

        private void OpenPlayerInBrowser()
        {
            OpenExternal(_playerUrl);
        }

        private void ShowHelp()
        {
            MessageBox.Show(this, PageAssets.HelpText, "Primetime Twitch Player - Keyboard shortcuts", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void OpenExternal(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Logger.Write("OpenExternal failed: " + ex.Message);
            }
        }

        private static bool IsHttpUri(string uri)
        {
            return !string.IsNullOrEmpty(uri)
                && (uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        }

        private static string SummarizeUri(string uri)
        {
            if (string.IsNullOrEmpty(uri))
            {
                return string.Empty;
            }
            if (uri.Length <= 220)
            {
                return uri;
            }
            return uri.Substring(0, 220) + "...";
        }

        private static bool IsPlayerHost(Uri uri)
        {
            return uri.Host.Equals("player.twitch.tv", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTwitchHost(string host)
        {
            string h = (host ?? string.Empty).ToLowerInvariant();
            return h == "twitch.tv" || h.EndsWith(".twitch.tv", StringComparison.Ordinal);
        }

        private static bool IsAuthUrl(Uri uri)
        {
            string host = uri.Host.ToLowerInvariant();
            if (host == "passport.twitch.tv" || host == "id.twitch.tv" || host == "auth.twitch.tv")
            {
                return true;
            }
            if (host == "www.twitch.tv" || host == "twitch.tv")
            {
                string path = uri.AbsolutePath.ToLowerInvariant();
                return path == "/login" || path.StartsWith("/login/", StringComparison.Ordinal)
                    || path == "/signup" || path.StartsWith("/signup/", StringComparison.Ordinal)
                    || path.StartsWith("/oauth", StringComparison.Ordinal)
                    || path.StartsWith("/register", StringComparison.Ordinal)
                    || path.StartsWith("/activate", StringComparison.Ordinal)
                    || path.StartsWith("/verify", StringComparison.Ordinal);
            }
            return false;
        }

        private bool IsLoggedInLanding(Uri uri)
        {
            string host = uri.Host.ToLowerInvariant();
            if (host != "www.twitch.tv" && host != "twitch.tv")
            {
                return false;
            }
            string path = uri.AbsolutePath;
            if (path == "/" || path.Length == 0 || path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            // Some login flows return to the channel page instead of the front page.
            string trimmed = path.Trim('/');
            return trimmed.Length > 0 && trimmed.Equals(_channel, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------
        // Fullscreen and always-on-top
        // ------------------------------------------------------------------

        private void ToggleFullscreen()
        {
            if (IsFullscreenActive)
            {
                ExitFullscreen();
            }
            else
            {
                _hostFullscreen = true;
                ApplyFullscreenState();
            }
        }

        private void ExitFullscreen()
        {
            _hostFullscreen = false;
            if (_htmlFullscreen)
            {
                _htmlFullscreen = false;
                CoreWebView2 core = CurrentCore;
                if (core != null)
                {
                    try
                    {
                        core.ExecuteScriptAsync("(function(){try{if(document.fullscreenElement&&document.exitFullscreen){document.exitFullscreen().catch(function(){});}}catch(e){}})();");
                    }
                    catch (Exception ex)
                    {
                        Logger.Write("exitFullscreen script failed: " + ex.Message);
                    }
                }
            }
            ApplyFullscreenState();
        }

        private void HandleEscape()
        {
            if (CancelInputPopupIfOpen())
            {
                return;
            }
            if (IsFullscreenActive)
            {
                ExitFullscreen();
            }
        }

        private bool CancelInputPopupIfOpen()
        {
            ChatInputPopup popup = _inputPopup;
            if (popup == null || popup.IsDisposed || !popup.Visible)
            {
                return false;
            }
            popup.HidePopup();
            return true;
        }

        private bool OnChatFormEscapeRequested()
        {
            return CancelInputPopupIfOpen();
        }

        private void OnContainsFullScreenElementChanged(object sender, object e)
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            _htmlFullscreen = core.ContainsFullScreenElement;
            Logger.Write("ContainsFullScreenElement=" + _htmlFullscreen);
            ApplyFullscreenState();
        }

        private void ApplyFullscreenState()
        {
            bool wantFullscreen = IsFullscreenActive;
            if (wantFullscreen == _fullscreenApplied)
            {
                return;
            }

            if (wantFullscreen)
            {
                EndWindowDrag(false);
                // Remember which windowed panels were open; they are hidden when entering
                // fullscreen and restored to that state when returning to windowed mode.
                _sidebarWasOpenBeforeFullscreen = _sidebarVisible;
                _chatWasOpenBeforeFullscreen = _chatForm != null && !_chatForm.IsDisposed
                    && _chatForm.Visible && !_chatForm.IsOverlayMode;
                if (_chatForm != null && !_chatForm.IsDisposed && _chatForm.Visible && !_chatForm.IsOverlayMode)
                {
                    HideChat();
                }
                if (_sidebarVisible)
                {
                    SetSidebarVisible(false);
                }
                UpdateNormalBounds();
                SaveSettings();

                _preFullscreenState = WindowState;
                if (WindowState == FormWindowState.Normal)
                {
                    _fullscreenRestoreBounds = Bounds;
                }
                else
                {
                    _fullscreenRestoreBounds = RestoreBounds;
                }
                if (WindowState != FormWindowState.Normal)
                {
                    WindowState = FormWindowState.Normal;
                }

                Padding = new Padding(0);
                Bounds = Screen.FromControl(this).Bounds;
                _fullscreenApplied = true;
                ApplyRoundedCorners(false);
                LayoutContent();
                UpdateToggleButtons();
                Logger.Write("Fullscreen entered: " + Bounds);
            }
            else
            {
                _fullscreenApplied = false;
                bool restoreChat = _chatWasOpenBeforeFullscreen;
                bool restoreSidebar = _sidebarWasOpenBeforeFullscreen;
                _chatWasOpenBeforeFullscreen = false;
                _sidebarWasOpenBeforeFullscreen = false;
                // Restore the windowed panel state captured when fullscreen was entered, not
                // any overlay toggles that were used during fullscreen.
                _sidebarVisible = restoreSidebar && !restoreChat;
                Padding = new Padding(0);
                Rectangle restore = _fullscreenRestoreBounds;
                if (restore.Width < MinimumSize.Width || restore.Height < MinimumSize.Height)
                {
                    restore = ComputeInitialBounds();
                }
                restore = FitWindowAspect(restore, _sidebarVisible);
                Bounds = restore;
                if (_preFullscreenState == FormWindowState.Maximized)
                {
                    WindowState = FormWindowState.Maximized;
                }
                ApplyRoundedCorners(WindowState == FormWindowState.Normal);
                LayoutContent();

                if (_chatForm != null && !_chatForm.IsDisposed)
                {
                    if (restoreChat)
                    {
                        _chatForm.TopMost = TopMost;
                        _chatForm.SetOverlayMode(false, ComputeDockedChatBounds());
                        if (!_chatForm.Visible)
                        {
                            _chatForm.ShowChat(false);
                        }
                        UpdateDockedChatWindow();
                        _settings.ChatOpen = true;
                    }
                    else
                    {
                        if (_chatForm.Visible)
                        {
                            HideChat();
                        }
                        if (_chatForm.IsOverlayMode)
                        {
                            _chatForm.SetOverlayMode(false, ComputeDockedChatBounds());
                        }
                        _settings.ChatOpen = false;
                    }
                }
                UpdateDockedChatWindow();
                SaveSettings();
                UpdateToggleButtons();
                Logger.Write("Fullscreen exited: " + Bounds);
            }
        }

        // ------------------------------------------------------------------
        // Window dragging, resizing and persistence
        // ------------------------------------------------------------------

        private void BeginNativeResize(string direction)
        {
            if (_isClosing || IsFullscreenActive || WindowState != FormWindowState.Normal)
            {
                return;
            }
            int hit = 0;
            switch ((direction ?? string.Empty).ToLowerInvariant())
            {
                case "n": hit = Native.HTTOP; break;
                case "s": hit = Native.HTBOTTOM; break;
                case "w": hit = Native.HTLEFT; break;
                case "e": hit = Native.HTRIGHT; break;
                case "nw": hit = Native.HTTOPLEFT; break;
                case "ne": hit = Native.HTTOPRIGHT; break;
                case "sw": hit = Native.HTBOTTOMLEFT; break;
                case "se": hit = Native.HTBOTTOMRIGHT; break;
            }
            if (hit == 0)
            {
                return;
            }
            EndWindowDrag(false);
            Native.POINT cursor;
            if (!Native.GetCursorPos(out cursor))
            {
                return;
            }
            Native.ReleaseCapture();
            IntPtr pos = (IntPtr)((cursor.Y << 16) | (cursor.X & 0xFFFF));
            Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, (IntPtr)hit, pos);
        }

        private void BeginWindowDrag()
        {
            Native.POINT cursor;
            if (!Native.GetCursorPos(out cursor))
            {
                return;
            }
            BeginWindowDrag(cursor.X, cursor.Y);
        }

        private void BeginWindowDrag(int screenX, int screenY)
        {
            if (IsFullscreenActive || WindowState != FormWindowState.Normal || _isClosing)
            {
                return;
            }
            _dragStartCursor = new Point(screenX, screenY);
            _dragStartWindow = Location;
            _dragging = true;
            _dragMoved = false;
            _dragTimer.Stop();
            _dragTimer.Start();
            Logger.Write("Drag started at " + screenX + "," + screenY);
        }

        private void OnDragTick(object sender, EventArgs e)
        {
            if (!_dragging)
            {
                _dragTimer.Stop();
                return;
            }
            if ((Native.GetAsyncKeyState(Native.VK_LBUTTON) & 0x8000) == 0)
            {
                EndWindowDrag(true);
                return;
            }
            Native.POINT cursor;
            if (!Native.GetCursorPos(out cursor))
            {
                return;
            }
            int dx = cursor.X - _dragStartCursor.X;
            int dy = cursor.Y - _dragStartCursor.Y;
            if (!_dragMoved)
            {
                // Wait for a few pixels of real movement so an ordinary click never shifts the window.
                int threshold = Math.Max(3, (int)Math.Round(4.0 * GetCurrentDpi() / 96.0));
                if ((dx * dx + dy * dy) < (threshold * threshold))
                {
                    return;
                }
                _dragMoved = true;
            }
            int x = _dragStartWindow.X + dx;
            int y = _dragStartWindow.Y + dy;
            if (x != Left || y != Top)
            {
                Native.SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
                UpdateDockedChatWindow();
            }
        }

        private void EndWindowDrag(bool save)
        {
            if (!_dragging)
            {
                return;
            }
            _dragging = false;
            _dragTimer.Stop();
            Logger.Write("Drag ended");
            if (save && !_isClosing)
            {
                UpdateNormalBounds();
                SaveSettings();
            }
        }

        private void UpdateNormalBounds()
        {
            if (_settings == null)
            {
                return;
            }
            if (!IsFullscreenActive && WindowState == FormWindowState.Normal && Visible)
            {
                if (_sidebarVisible)
                {
                    _settings.SideX = Left;
                    _settings.SideY = Top;
                    _settings.SideWidth = Width;
                    _settings.SideHeight = Height;
                    _settings.HasSideBounds = true;
                }
                else
                {
                    _settings.X = Left;
                    _settings.Y = Top;
                    _settings.Width = Width;
                    _settings.Height = Height;
                    _settings.HasBounds = true;
                }
            }
        }

        private void SaveSettings()
        {
            if (_settings == null)
            {
                return;
            }
            _settings.Channel = _channel;
            _settings.TopMost = TopMost;
            _settings.SidebarVisible = _sidebarVisible;
            _settings.Save(_options.SettingsFile);
        }

        // ------------------------------------------------------------------
        // Followed channels sidebar
        // ------------------------------------------------------------------

        private void OnFollowsRefreshTick(object sender, EventArgs e)
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            if (_sidebarVisible)
            {
                RefreshFollows(false);
            }
            if (_chatForm != null && !_chatForm.IsDisposed && _chatForm.Visible)
            {
                RefreshChatViewersAsync();
            }
        }

        private void OnSidebarChannelSelected(string login)
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            string normalized = AppSettings.NormalizeChannel(login);
            if (normalized == null || string.Equals(normalized, _channel, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            SetChannel(normalized);
        }

        private void OnSidebarLoginRequested()
        {
            if (!_isClosing && !IsDisposed)
            {
                StartLogin();
            }
        }

        private void OnSidebarRefreshRequested()
        {
            if (!_isClosing && !IsDisposed)
            {
                RefreshFollows(true);
            }
        }

        private void ToggleSidebar()
        {
            SetSidebarVisible(!_sidebarVisible);
        }

        private void SetSidebarVisible(bool visible)
        {
            if (_sidebarVisible == visible)
            {
                return;
            }
            if (visible && IsChatVisible())
            {
                // Chat and Following are mutually exclusive: opening Following closes chat.
                HideChat();
            }
            bool previousVisible = _sidebarVisible;
            _sidebarVisible = visible;

            // Keep the 16:9 video area and the main window position unchanged: expand or shrink
            // the window width by the sidebar width, anchored at the current Left/Top. Do not
            // re-run screen clamping here, or toggling near a screen edge would make the main
            // window jump.
            if (Visible && WindowState == FormWindowState.Normal && !IsFullscreenActive)
            {
                int dpi = GetCurrentDpi();
                int oldSide = previousVisible ? SidebarWidthForHeight(Height, dpi) : 0;
                int newSide = visible ? SidebarWidthForHeight(Height, dpi) : 0;
                int delta = newSide - oldSide;
                Rectangle current = Bounds;
                Bounds = new Rectangle(current.Left, current.Top, Math.Max(600, current.Width + delta), current.Height);
            }

            LayoutContent();
            UpdateNormalBounds();
            _sidebar.SetActiveChannel(_channel);
            if (!string.IsNullOrEmpty(_currentCategory))
            {
                _sidebar.SetActiveCategory(_currentCategory);
            }
            _settings.SidebarVisible = visible;
            SaveSettings();
            UpdateToggleButtons();
            Logger.Write("SidebarVisible=" + visible);
            if (visible)
            {
                RefreshChatViewersAsync();
            }
            if (visible && !_followsBusy
                && (!_followsLoaded || (DateTime.UtcNow - _followsLastFetchUtc).TotalSeconds > 30.0))
            {
                RefreshFollows(false);
            }
        }

        private async void RefreshFollows(bool userInitiated)
        {
            if (_isClosing || IsDisposed || _followsBusy)
            {
                return;
            }
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }

            _followsBusy = true;
            bool hadChannels = _sidebar.HasChannels;
            if (hadChannels)
            {
                _sidebar.SetRefreshing(true);
            }
            else
            {
                _sidebar.SetLoading();
            }

            try
            {
                TwitchAuthContext auth = await FollowsService.GetAuthContextAsync(core);
                if (_isClosing || IsDisposed)
                {
                    return;
                }
                if (auth == null || string.IsNullOrEmpty(auth.Token))
                {
                    _sidebar.SetNotLoggedIn();
                    _followsLoaded = true;
                    _followsLastFetchUtc = DateTime.UtcNow;
                    Logger.Write("Follows: not logged in.");
                    return;
                }
                string token = auth.Token;
                string deviceId = auth.DeviceId;

                FollowsResult result = await Task.Run(delegate
                {
                    return FollowsService.FetchFollowedChannels(token, deviceId);
                });
                if (_isClosing || IsDisposed)
                {
                    return;
                }

                if (result.NotLoggedIn)
                {
                    _sidebar.SetNotLoggedIn();
                    _followsLoaded = true;
                    _followsLastFetchUtc = DateTime.UtcNow;
                    Logger.Write("Follows: Twitch session is not signed in.");
                }
                else if (!string.IsNullOrEmpty(result.Error))
                {
                    Logger.Write("Follows load failed: " + result.Error);
                    if (hadChannels)
                    {
                        _sidebar.SetRefreshing(false);
                    }
                    else
                    {
                        _sidebar.SetError(result.Error);
                    }
                }
                else
                {
                    _sidebar.SetActiveChannel(_channel);
                    _sidebar.SetChannels(result.Channels, _channel);
                    _followsLoaded = true;
                    _followsLastFetchUtc = DateTime.UtcNow;
                    long? currentViewers = null;
                    string currentCategory = string.Empty;
                    for (int i = 0; i < result.Channels.Count; i++)
                    {
                        if (string.Equals(result.Channels[i].Login, _channel, StringComparison.OrdinalIgnoreCase))
                        {
                            currentViewers = result.Channels[i].Viewers;
                            currentCategory = result.Channels[i].GameName ?? string.Empty;
                            break;
                        }
                    }
                    _lastCurrentViewers = currentViewers;
                    if (!string.IsNullOrEmpty(currentCategory))
                    {
                        _currentCategory = currentCategory;
                    }
                    _sidebar.SetActiveCategory(_currentCategory);
                    if (_chatForm != null && !_chatForm.IsDisposed && _chatForm.Visible)
                    {
                        _chatForm.SetLiveCount(_lastCurrentViewers);
                    }
                    RefreshChatViewersAsync();
                    string account = !string.IsNullOrEmpty(auth.AccountLogin) ? auth.AccountLogin : result.AccountLogin;
                    Logger.Write("Follows loaded: {0} channels, {1} live, account={2}.",
                        _sidebar.ChannelCount, _sidebar.LiveCount, account);
                }
            }
            catch (Exception ex)
            {
                Logger.Write("Follows refresh error: " + ex.Message);
                if (hadChannels)
                {
                    _sidebar.SetRefreshing(false);
                }
                else
                {
                    _sidebar.SetError("Could not load followed channels.");
                }
            }
            finally
            {
                _followsBusy = false;
            }
        }

        // ------------------------------------------------------------------
        // Popped-out chat window
        // ------------------------------------------------------------------

        private bool IsChatVisible()
        {
            return _chatForm != null && !_chatForm.IsDisposed
                && _chatForm.Visible && _chatForm.WindowState != FormWindowState.Minimized;
        }

        private void ToggleChat()
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            if (IsFullscreenActive)
            {
                if (IsChatVisible())
                {
                    HideChat();
                }
                else
                {
                    ShowChatOverlay();
                }
                return;
            }
            if (_chatForm != null && !_chatForm.IsDisposed)
            {
                if (IsChatVisible())
                {
                    HideChat();
                }
                else
                {
                    ShowChat();
                }
                return;
            }
            OpenChat();
        }

        // Hides the chat window without destroying its WebView2. The chat stays connected in
        // the background and reappears instantly without reconnecting.
        private void HideChat()
        {
            if (_chatForm == null || _chatForm.IsDisposed)
            {
                return;
            }
            CaptureChatBounds(_chatForm);
            _chatForm.HideChat();
            if (IsFullscreenActive)
            {
                FocusPlayerView(true);
            }
            _settings.ChatOpen = false;
            SaveSettings();
            Logger.Write("Chat hidden.");
            UpdateToggleButtons();
        }

        private void ShowChat()
        {
            if (_chatForm == null || _chatForm.IsDisposed)
            {
                OpenChat();
                return;
            }
            if (IsFullscreenActive)
            {
                ShowChatOverlay();
                return;
            }
            if (_sidebarVisible)
            {
                SetSidebarVisible(false);
            }
            Rectangle docked = ComputeDockedChatBounds();
            _chatForm.TopMost = TopMost;
            _chatForm.SetOverlayMode(false, docked);
            _chatForm.ShowChat(false);
            FocusPlayerView(true);
            _settings.ChatOpen = true;
            SaveSettings();
            Logger.Write("Chat shown.");
            RefreshChatViewersAsync();
            UpdateToggleButtons();
        }

        private void OpenChat()
        {
            if (_isClosing || IsDisposed || _environment == null)
            {
                return;
            }
            if (_chatForm != null && !_chatForm.IsDisposed)
            {
                ShowChat();
                return;
            }
            if (_sidebarVisible)
            {
                SetSidebarVisible(false);
            }

            Rectangle bounds = ComputeDockedChatBounds();
            ChatForm form = null;
            try
            {
                form = new ChatForm(_environment, _channel, bounds);
            }
            catch (Exception ex)
            {
                Logger.Write("OpenChat create failed: " + ex);
                return;
            }
            form.TopMost = TopMost;
            form.FormClosed += OnChatFormClosed;
            form.HiddenByUser += OnChatHiddenByUser;
            form.Submitted += OnChatFormSubmitted;
            form.TypeRequested += OnChatFormTypeRequested;
            form.EscapeRequested += OnChatFormEscapeRequested;
            form.WindowMoved += OnChatWindowMoved;
            form.Restored += OnChatWindowRestored;
            _chatForm = form;
            form.SetOverlayMode(false, bounds);
            _settings.ChatOpen = true;
            SaveSettings();
            form.ShowChat(false);
            FocusPlayerView(true);
            Logger.Write("Chat opened for " + _channel);
            Logger.Write("Chat shown.");
            RefreshChatViewersAsync();
            UpdateToggleButtons();
        }

        // Fullscreen mode: chat is a fixed, non-movable/non-resizable overlay panel sitting
        // over the video to the left of the toggle pills. Opening it closes the Following panel.
        private void ShowChatOverlay()
        {
            if (_isClosing || IsDisposed || _environment == null)
            {
                return;
            }
            if (_sidebarVisible)
            {
                SetSidebarVisible(false);
            }
            Rectangle overlay = ComputeOverlayPanelScreenBounds();
            ChatForm form = _chatForm;
            if (form == null || form.IsDisposed)
            {
                form = new ChatForm(_environment, _channel, overlay);
                form.FormClosed += OnChatFormClosed;
                form.HiddenByUser += OnChatHiddenByUser;
                form.Submitted += OnChatFormSubmitted;
                form.TypeRequested += OnChatFormTypeRequested;
                form.EscapeRequested += OnChatFormEscapeRequested;
                form.WindowMoved += OnChatWindowMoved;
                form.Restored += OnChatWindowRestored;
                _chatForm = form;
                form.SetOverlayMode(true, overlay);
                form.TopMost = true;
                _settings.ChatOpen = true;
                SaveSettings();
                form.ShowChat(false);
                Logger.Write("Chat opened for " + _channel);
                Logger.Write("Chat shown.");
            }
            else
            {
                form.SetOverlayMode(true, overlay);
                form.TopMost = true;
                bool wasVisible = IsChatVisible();
                form.ShowChat(false);
                if (!wasVisible)
                {
                    _settings.ChatOpen = true;
                    SaveSettings();
                    Logger.Write("Chat shown.");
                }
            }
            // Keep keyboard focus on the player video so typing works immediately after
            // toggling the overlay, without clicking the video first.
            FocusPlayerView(false);
            RefreshChatViewersAsync();
            UpdateToggleButtons();
        }

        private async void RefreshChatViewersAsync()
        {
            ChatForm form = _chatForm;
            string channel = _channel;
            if (form != null && !form.IsDisposed && form.Visible)
            {
                form.SetLiveCount(_lastCurrentViewers);
            }
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            StreamStatus status = await FollowsService.GetStreamStatusAsync(core, channel);
            if (_isClosing || IsDisposed)
            {
                return;
            }
            if (!string.Equals(channel, _channel, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            long? viewers = status != null ? status.Viewers : null;
            if (viewers.HasValue)
            {
                _lastCurrentViewers = viewers;
            }
            string category = status != null ? (status.Category ?? string.Empty) : string.Empty;
            if (!string.IsNullOrEmpty(category))
            {
                _currentCategory = category;
            }
            else if (string.IsNullOrEmpty(_currentCategory))
            {
                _currentCategory = _sidebar.GetCategoryForChannel(_channel);
            }
            _sidebar.SetActiveCategory(_currentCategory);
            Logger.Write(viewers.HasValue
                ? "Chat live count: " + viewers.Value.ToString(CultureInfo.InvariantCulture) + " viewers" +
                  (string.IsNullOrEmpty(_currentCategory) ? "." : ", category=" + _currentCategory + ".")
                : "Chat live count: using fallback viewers" +
                  (string.IsNullOrEmpty(_currentCategory) ? "." : ", category=" + _currentCategory + "."));
            form = _chatForm;
            if (form != null && !form.IsDisposed && form.Visible)
            {
                form.SetLiveCount(viewers ?? _lastCurrentViewers);
            }
        }

        private void UpdateToggleButtons()
        {
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                return;
            }
            try
            {
                string sidebar = _sidebarVisible ? "true" : "false";
                string chat = IsChatVisible() ? "true" : "false";
                // Fullscreen Following overlay pins the chrome as before. Fullscreen chat overlay
                // keeps only the CHAT pill pinned; minimize/close and the FOLLOWING pill fade away.
                bool pinned = IsFullscreenActive && _sidebarVisible && !IsChatVisible();
                bool chatOnly = IsFullscreenActive && IsChatVisible() && !_sidebarVisible;
                core.ExecuteScriptAsync("window.__tbSetToggleState && (window.__tbSetToggleState('sidebar', "
                    + sidebar + "), window.__tbSetToggleState('chat', " + chat + "));"
                    + "window.__tbSetChromePinned && window.__tbSetChromePinned(" + (pinned ? "true" : "false")
                    + ", " + (chatOnly ? "true" : "false") + ");"
                    + "window.__tbSetResizeEnabled && window.__tbSetResizeEnabled(" + (IsFullscreenActive ? "false" : "true") + ");");
            }
            catch
            {
            }
        }

        // Called when a printable character is typed while the main player window has focus
        // (from the injected page script or the native Form when it owns focus). It opens or
        // feeds the compact bottom-center chat type box.
        private void HandleTypedCharacter(string text)
        {
            if (string.IsNullOrEmpty(text) || _isClosing || IsDisposed)
            {
                return;
            }
            if (_inputPopup == null || _inputPopup.IsDisposed)
            {
                _inputPopup = new ChatInputPopup();
                _inputPopup.Submitted += OnChatInputSubmitted;
                _inputPopup.VisibleChanged += delegate
                {
                    if (_inputPopup != null && !_inputPopup.IsDisposed && !_inputPopup.Visible)
                    {
                        try
                        {
                            if (IsHandleCreated && !IsDisposed)
                            {
                                BeginInvoke(new Action(delegate { FocusPlayerView(true); }));
                            }
                        }
                        catch
                        {
                        }
                    }
                };
            }
            Rectangle anchor = _webView.RectangleToScreen(_webView.ClientRectangle);
            if (anchor.Width <= 0 || anchor.Height <= 0)
            {
                anchor = Bounds;
            }
            _inputPopup.ShowForTyping(this, anchor, text, TopMost || IsFullscreenActive);
        }

        private void FocusPlayerView(bool activateWindow)
        {
            try
            {
                if (_isClosing || IsDisposed || !Visible)
                {
                    return;
                }
                if (activateWindow)
                {
                    Activate();
                }
                if (_webView != null && _webView.CanFocus)
                {
                    _webView.Focus();
                }
            }
            catch
            {
            }
        }

        private void OnChatFormTypeRequested(string text)
        {
            if (_isClosing || IsDisposed || !IsFullscreenActive)
            {
                return;
            }
            ChatForm form = _chatForm;
            if (form == null || form.IsDisposed || !form.IsOverlayMode || !form.Visible)
            {
                return;
            }
            HandleTypedCharacter(text);
        }

        private async void OnChatInputSubmitted(string text)
        {
            try
            {
                Activate();
                if (_webView != null && _webView.CanFocus)
                {
                    _webView.Focus();
                }
            }
            catch
            {
            }
            await SendChatMessageAsync(text);
        }

        private async void OnChatFormSubmitted(string text)
        {
            await SendChatMessageAsync(text);
        }

        private async Task SendChatMessageAsync(string text)
        {
            string message = (text ?? string.Empty).Trim();
            if (message.Length == 0)
            {
                return;
            }
            CoreWebView2 core = CurrentCore;
            if (core == null)
            {
                Logger.Write("Chat send skipped: player page not ready.");
                return;
            }
            TwitchAuthContext auth = await FollowsService.GetAuthContextAsync(core);
            if (auth == null || string.IsNullOrEmpty(auth.Token) || string.IsNullOrEmpty(auth.AccountLogin))
            {
                Logger.Write("Chat send skipped: not logged in.");
                return;
            }
            await _chatSender.SendAsync(auth, _channel, message);
        }

        private void OnChatHiddenByUser()
        {
            ChatForm form = _chatForm;
            if (form == null || form.IsDisposed)
            {
                return;
            }
            if (_isClosing)
            {
                return;
            }
            CaptureChatBounds(form);
            _settings.ChatOpen = false;
            SaveSettings();
            Logger.Write("Chat hidden.");
            FocusPlayerView(true);
            UpdateToggleButtons();
        }

        private Rectangle ComputeDefaultChatBounds()
        {
            int dpi = GetCurrentDpi();
            int chatWidth = (int)Math.Round(360.0 * dpi / 96.0);
            int chatHeight = (int)Math.Round(620.0 * dpi / 96.0);
            Rectangle workArea = Screen.FromControl(this).WorkingArea;
            chatWidth = Math.Min(chatWidth, workArea.Width);
            chatHeight = Math.Min(chatHeight, workArea.Height);
            int margin = (int)Math.Round(14.0 * dpi / 96.0);
            int x = Right + margin;
            if (x + chatWidth > workArea.Right)
            {
                x = Math.Max(workArea.Left, workArea.Right - chatWidth - margin);
            }
            int y = Top;
            if (y + chatHeight > workArea.Bottom)
            {
                y = Math.Max(workArea.Top, workArea.Bottom - chatHeight - margin);
            }
            if (x < workArea.Left)
            {
                x = workArea.Left;
            }
            if (y < workArea.Top)
            {
                y = workArea.Top;
            }
            return new Rectangle(x, y, chatWidth, chatHeight);
        }

        private void CaptureChatBounds(ChatForm form)
        {
            // The chat is always docked to the video window (windowed) or a fixed overlay
            // (fullscreen), so its position is derived from the main window and never saved
            // as an independent floating rectangle.
        }

        private void OnChatFormClosed(object sender, FormClosedEventArgs e)
        {
            ChatForm form = sender as ChatForm;
            if (form == null)
            {
                return;
            }
            form.FormClosed -= OnChatFormClosed;
            form.HiddenByUser -= OnChatHiddenByUser;
            form.Submitted -= OnChatFormSubmitted;
            form.TypeRequested -= OnChatFormTypeRequested;
            form.EscapeRequested -= OnChatFormEscapeRequested;
            form.WindowMoved -= OnChatWindowMoved;
            form.Restored -= OnChatWindowRestored;
            if (!_isClosing)
            {
                CaptureChatBounds(form);
                _settings.ChatOpen = false;
                SaveSettings();
                Logger.Write("Chat closed.");
            }
            if (ReferenceEquals(_chatForm, form))
            {
                _chatForm = null;
            }
            UpdateToggleButtons();
        }

        private void UpdateChatChannel()
        {
            if (_chatForm != null && !_chatForm.IsDisposed)
            {
                _chatForm.SetChannel(_channel);
                if (_chatForm.Visible)
                {
                    RefreshChatViewersAsync();
                }
            }
        }

        private void ReloadChat()
        {
            if (_chatForm != null && !_chatForm.IsDisposed)
            {
                _chatForm.ReloadForLogin();
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // Borderless forms normally lack WS_MINIMIZEBOX; Explorer needs it to minimize
                // the window when its taskbar button is clicked.
                cp.Style |= 0x00020000 | 0x00010000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableTaskbarMinimize(Handle);
            ApplyRoundedCorners(!IsFullscreenActive && WindowState == FormWindowState.Normal);
        }

        private void ApplyRoundedCorners(bool rounded)
        {
            Native.SetRoundedCorners(Handle, rounded);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_NCHITTEST && !IsFullscreenActive && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                if ((int)m.Result == Native.HTCLIENT)
                {
                    long lp = m.LParam.ToInt64();
                    int screenX = unchecked((short)(lp & 0xFFFF));
                    int screenY = unchecked((short)((lp >> 16) & 0xFFFF));
                    Point p = PointToClient(new Point(screenX, screenY));
                    int width = ClientSize.Width;
                    int height = ClientSize.Height;
                    bool left = p.X >= 0 && p.X < Grip;
                    bool right = p.X <= width && p.X >= width - Grip;
                    bool top = p.Y >= 0 && p.Y < Grip;
                    bool bottom = p.Y <= height && p.Y >= height - Grip;

                    if (top && left) m.Result = (IntPtr)Native.HTTOPLEFT;
                    else if (top && right) m.Result = (IntPtr)Native.HTTOPRIGHT;
                    else if (bottom && left) m.Result = (IntPtr)Native.HTBOTTOMLEFT;
                    else if (bottom && right) m.Result = (IntPtr)Native.HTBOTTOMRIGHT;
                    else if (left) m.Result = (IntPtr)Native.HTLEFT;
                    else if (right) m.Result = (IntPtr)Native.HTRIGHT;
                    else if (top) m.Result = (IntPtr)Native.HTTOP;
                    else if (bottom) m.Result = (IntPtr)Native.HTBOTTOM;
                }
                return;
            }

            if (m.Msg == WM_ENTERSIZEMOVE)
            {
                _resizeStartBounds = Bounds;
                _resizeStartCaptured = true;
                base.WndProc(ref m);
                return;
            }

            if (m.Msg == WM_SIZING && !IsFullscreenActive && WindowState == FormWindowState.Normal)
            {
                if (!_resizeStartCaptured)
                {
                    _resizeStartBounds = Bounds;
                    _resizeStartCaptured = true;
                }
                HandleAspectSizing(ref m);
                return;
            }

            if (m.Msg == Native.WM_EXITSIZEMOVE)
            {
                _resizeStartCaptured = false;
                base.WndProc(ref m);
                if (!_isClosing)
                {
                    UpdateNormalBounds();
                    SaveSettings();
                }
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (!_isClosing && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
                HandleTypedCharacter(e.KeyChar.ToString());
                return;
            }
            base.OnKeyPress(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            bool ctrl = (keyData & Keys.Control) == Keys.Control;
            bool alt = (keyData & Keys.Alt) == Keys.Alt;
            if (!alt)
            {
                if (key == Keys.F11) { ToggleFullscreen(); return true; }
                if (key == Keys.F8) { ToggleTopMost(); return true; }
                if (key == Keys.F9) { ToggleSidebar(); return true; }
                if (key == Keys.F10) { RefreshFollows(true); return true; }
                if (key == Keys.F7) { ToggleChat(); return true; }
                if (key == Keys.F5) { ReloadPage(); return true; }
                if (key == Keys.F1) { ShowHelp(); return true; }
                if (key == Keys.Escape)
                {
                    if (CancelInputPopupIfOpen())
                    {
                        return true;
                    }
                    if (IsFullscreenActive)
                    {
                        ExitFullscreen();
                        return true;
                    }
                }
                if (ctrl && key == Keys.K) { ChangeChannel(); return true; }
                if (ctrl && key == Keys.L) { StartLogin(); return true; }
                if (ctrl && key == Keys.B) { NavigateToPlayer(); return true; }
                if (ctrl && key == Keys.M) { MinimizeWindow(); return true; }
                if (ctrl && key == Keys.Q) { Close(); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            _isClosing = true;
            EndWindowDrag(false);
            _loginReturnTimer.Stop();
            _followsRefreshTimer.Stop();
            CloseMenu();
            if (_inputPopup != null && !_inputPopup.IsDisposed)
            {
                try
                {
                    _inputPopup.HidePopup();
                    _inputPopup.Dispose();
                }
                catch
                {
                }
                _inputPopup = null;
            }
            _chatSender.Dispose();
            if (_chatForm != null && !_chatForm.IsDisposed)
            {
                ChatForm chat = _chatForm;
                CaptureChatBounds(chat);
                _settings.ChatOpen = chat.Visible;
                chat.HiddenByUser -= OnChatHiddenByUser;
                chat.CloseForAppExit();
            }
            UpdateNormalBounds();
            SaveSettings();
            Logger.Write("Closing.");
        }
    }
}
