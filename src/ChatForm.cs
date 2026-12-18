using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace TwitchBorderless
{
    internal sealed class ChatForm : Form
    {
        private const string ChatScript = @"
(function () {
  'use strict';
  if (window.__tbChatInstalled) { return; }
  window.__tbChatInstalled = true;
  window.__tbSetChatOverlayStyle = function (overlay) {
    try {
      window.__tbChatOverlay = !!overlay;
      var root = document.documentElement;
      if (root && root.classList) {
        if (overlay) { root.classList.add('tb-overlay'); }
        else { root.classList.remove('tb-overlay'); }
      }
    } catch (err) { }
  };
  function install() {
    try {
      if (!document.getElementById('tb-chat-style')) {
        var style = document.createElement('style');
        style.id = 'tb-chat-style';
        style.textContent =
          '.stream-chat-header,.chat-room-header,[data-test-selector=""chat-room-header-label""]{display:none!important;}' +
          '.chat-input,.chat-wysiwyg-input,[data-test-selector=""chat-input-buttons-container""],.chat-input__buttons-container,.chat-input__badge-carousel{display:none!important;}' +
          '.consent-banner,[data-a-target=""consent-banner""],div:has(> [data-a-target=""consent-banner""]){display:none!important;}' +
          '.chat-room__content > div:has(button[aria-label=""Previous leaderboard set""]),.chat-room__content > div:has(button[aria-label=""Next leaderboard set""]){display:none!important;}' +
          '.chat-input [class*=""newItemDot""],.chat-input [class*=""NewItemIndicator""]{display:none!important;}' +
          '[data-a-target=""chat-line-message""] button{display:none!important;}' +
          'button[aria-label^=""Click to reply to @""]{display:none!important;}' +
          'html,body{background:#000000!important;}' +
          'html,body,.chat-room,.chat-room *{font-family:""Segoe UI"",system-ui,sans-serif!important;}' +
          'html.tb-overlay,html.tb-overlay body{background:#000000!important;}' +
          '.chat-room,section.chat-room,.stream-chat,.chat-room__content,.scrollable-area,.chat-scrollable-area__message-container{background:#000000!important;}' +
          '.chat-room__content{height:100%!important;}' +
          '*{scrollbar-width:auto!important;scrollbar-color:auto!important;}' +
          '::-webkit-scrollbar{width:11px!important;height:11px!important;background:transparent!important;}' +
          '::-webkit-scrollbar-track{border:3px solid transparent!important;background-color:#191921!important;background-clip:content-box!important;border-radius:999px!important;}' +
          '::-webkit-scrollbar-thumb{border:3px solid transparent!important;background-color:#4c4c61!important;background-clip:content-box!important;border-radius:999px!important;}' +
          '::-webkit-scrollbar-thumb:hover{background-color:#787891!important;}' +
          '::-webkit-scrollbar-corner{background:transparent!important;}';
        (document.head || document.documentElement).appendChild(style);
      }
      try {
        if (window.__tbChatOverlay && document.documentElement && document.documentElement.classList) {
          document.documentElement.classList.add('tb-overlay');
        }
      } catch (err) { }
      tidy();
      if (!window.__tbChatObserver) {
        var content = document.querySelector('.chat-room__content');
        if (content && window.MutationObserver) {
          window.__tbChatObserver = new MutationObserver(function () { tidy(); });
          window.__tbChatObserver.observe(content, { childList: true });
        }
      }
    } catch (err) { }
  }

  // Keep only the chat message list. Twitch's chat header and input box are hidden because the
  // compact type box is used separately. Inline !important styles are needed because Twitch
  // sometimes injects its own !important display rules after our stylesheet.
  function hide(el) {
    if (el && el.style) { el.style.setProperty('display', 'none', 'important'); }
  }

  function hideAll(selector) {
    var els = document.querySelectorAll(selector);
    for (var i = 0; i < els.length; i++) { hide(els[i]); }
  }

  function tidy() {
    try {
      hideAll('.stream-chat-header, .chat-room-header, [data-test-selector=""chat-room-header-label""]');
      hideAll('.chat-input, .chat-wysiwyg-input, [data-test-selector=""chat-input-buttons-container""], .chat-input__buttons-container, .chat-input__badge-carousel');
      hideAll('.chat-input [class*=""newItemDot""], .chat-input [class*=""NewItemIndicator""]');
      var banner = document.querySelector('[data-a-target=""consent-banner""]');
      if (banner) {
        hide(banner);
        var bannerParent = banner.parentElement;
        if (bannerParent && !(bannerParent.querySelector && bannerParent.querySelector('[data-a-target=""chat-scroller""]'))) {
          hide(bannerParent);
        }
      }
      var content = document.querySelector('.chat-room__content');
      if (content) {
        for (var i = 0; i < content.children.length; i++) {
          var child = content.children[i];
          if (!child || child.nodeType !== 1) { continue; }
          if (child.querySelector && child.querySelector('[data-a-target=""chat-scroller""]')) { continue; }
          if (child.getAttribute && child.getAttribute('data-a-target') === 'chat-user-card') { continue; }
          hide(child);
        }
      }
    } catch (err) { }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', install);
  } else {
    install();
  }
  try { window.addEventListener('pageshow', install); } catch (err) { }
  try {
    window.addEventListener('keydown', function (e) {
      if (e.key === 'F7' && !e.ctrlKey && !e.altKey && !e.metaKey) {
        e.preventDefault();
        e.stopPropagation();
        try { window.chrome.webview.postMessage('tb:hide-chat'); } catch (err) { }
        return;
      }
      if (e.key === 'Escape' && !e.ctrlKey && !e.altKey && !e.metaKey) {
        e.preventDefault();
        e.stopPropagation();
        try { window.chrome.webview.postMessage('tb:escape'); } catch (err) { }
        return;
      }
      if (e.defaultPrevented || e.isComposing) { return; }
      var ctrl = e.ctrlKey || e.metaKey;
      var alt = e.altKey;
      var altGr = false;
      try { altGr = !!(e.getModifierState && e.getModifierState('AltGraph')); } catch (err) { }
      var key = e.key || '';
      var t = e.target;
      var editable = !!(t && (t.tagName === 'INPUT' || t.tagName === 'TEXTAREA' || t.tagName === 'SELECT' || t.isContentEditable === true));
      if (((!ctrl && !alt) || altGr) && !editable && key.length === 1) {
        e.preventDefault();
        e.stopPropagation();
        e.stopImmediatePropagation();
        try { window.chrome.webview.postMessage('tb:type:' + key); } catch (err) { }
      }
    }, true);
  } catch (err) { }
  try {
    setInterval(function () {
      if (document.documentElement) {
        if (!document.getElementById('tb-chat-style')) { install(); }
        else { tidy(); }
      }
    }, 600);
  } catch (err) { }
})();
";

        private readonly CoreWebView2Environment _environment;
        private readonly WebView2 _webView;
        private readonly TextBox _input;
        private readonly Label _placeholder;
        private readonly Font _overlayTitleFont = new Font("Segoe UI", 15.25f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _overlayLiveFont = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);

        private string _channel;
        private string _liveText = "LIVE";
        private bool _initialized;
        private bool _isClosing;
        private bool _allowClose;
        private bool _closeHover;
        private bool _minHover;
        private bool _wasMinimized;
        private float _dpiScale = 1f;
        private Rectangle _headerRect;
        private Rectangle _closeRect;
        private Rectangle _minRect;
        private Rectangle _inputRect;
        private int _bottomArea;
        private bool _showWithoutActivation;

        public event Action HiddenByUser;
        public event Action<string> Submitted;
        public event Action<string> TypeRequested;
        public event Func<bool> EscapeRequested;
        public event Action WindowMoved;
        public event Action Restored;

        // True while the chat is shown as the fixed overlay panel in fullscreen.
        public bool IsOverlayMode { get; private set; }

        protected override bool ShowWithoutActivation
        {
            get { return _showWithoutActivation; }
        }

        public ChatForm(CoreWebView2Environment environment, string channel, Rectangle initialBounds)
        {
            _environment = environment;
            _channel = channel ?? string.Empty;

            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.Black;
            Padding = new Padding(0);
            MinimumSize = new Size(240, 240);
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            KeyPreview = true;
            DoubleBuffered = true;
            MinimizeBox = true;
            MaximizeBox = false;
            UpdateWindowTitle();
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            Bounds = ClampChatBounds(initialBounds);

            _webView = new WebView2();
            _webView.BackColor = Color.Black;
            _webView.DefaultBackgroundColor = Color.Black;
            Controls.Add(_webView);

            _input = new TextBox();
            _input.BorderStyle = BorderStyle.None;
            _input.BackColor = Color.Black;
            _input.ForeColor = Color.FromArgb(239, 239, 241);
            _input.Font = new Font("Segoe UI", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _input.MaxLength = 500;
            _input.TabStop = true;
            _input.Visible = false;
            _input.KeyDown += OnInputKeyDown;
            _input.TextChanged += delegate { UpdatePlaceholder(); };
            _input.GotFocus += delegate { UpdatePlaceholder(); Invalidate(_inputRect); };
            _input.LostFocus += delegate { UpdatePlaceholder(); Invalidate(_inputRect); };
            Controls.Add(_input);

            _placeholder = new Label();
            _placeholder.AutoSize = false;
            _placeholder.BackColor = Color.Black;
            _placeholder.ForeColor = Color.FromArgb(120, 120, 138);
            _placeholder.Font = new Font("Segoe UI", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _placeholder.Text = "Send a message";
            _placeholder.TextAlign = ContentAlignment.MiddleLeft;
            _placeholder.Cursor = Cursors.IBeam;
            _placeholder.Visible = false;
            _placeholder.Click += delegate
            {
                try { _input.Focus(); } catch { }
            };
            Controls.Add(_placeholder);

            Shown += OnShownAsync;
        }

        public void ShowChat(bool activate)
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            _showWithoutActivation = !activate;
            if (!Visible)
            {
                Show();
            }
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }
            if (activate)
            {
                Activate();
                BringToFront();
                if (_webView != null && _webView.CanFocus)
                {
                    _webView.Focus();
                }
            }
        }

        public void SetOverlayMode(bool overlay, Rectangle bounds)
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            IsOverlayMode = overlay;
            Padding = new Padding(0);
            if (WindowState != FormWindowState.Normal)
            {
                WindowState = FormWindowState.Normal;
            }
            Bounds = bounds;
            _closeHover = false;
            _minHover = false;
            if (IsHandleCreated)
            {
                Native.SetRoundedCorners(Handle, !overlay);
            }
            _webView.BackColor = Color.Black;
            try
            {
                _webView.DefaultBackgroundColor = Color.Black;
            }
            catch
            {
            }
            ApplyOverlayRegion();
            LayoutContent();
            Invalidate();
            ApplyOverlayScript();
        }

        public void SetLiveCount(long? count)
        {
            _liveText = count.HasValue
                ? count.Value.ToString(CultureInfo.InvariantCulture) + " LIVE"
                : "LIVE";
            if (_headerRect.Width > 0)
            {
                Invalidate(_headerRect);
            }
        }

        private void ApplyOverlayRegion()
        {
            if (!IsHandleCreated)
            {
                return;
            }
            if (!IsOverlayMode || Width <= 0 || Height <= 0)
            {
                Region = null;
                return;
            }
            using (GraphicsPath path = RoundedRect(new RectangleF(0f, 0f, Width, Height), S(10f)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        private void ApplyOverlayScript()
        {
            try
            {
                CoreWebView2 core = _webView != null ? _webView.CoreWebView2 : null;
                if (core != null)
                {
                    core.ExecuteScriptAsync("window.__tbSetChatOverlayStyle && window.__tbSetChatOverlayStyle(" + (IsOverlayMode ? "true" : "false") + ");");
                }
            }
            catch
            {
            }
        }

        private void UpdatePlaceholder()
        {
            if (_placeholder == null || _input == null)
            {
                return;
            }
            bool show = !IsOverlayMode && _input.Visible && _input.TextLength == 0 && !_input.Focused;
            _placeholder.Visible = show;
            if (show)
            {
                _placeholder.BringToFront();
            }
        }

        private void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                string text = (_input.Text ?? string.Empty).Trim();
                if (text.Length > 0)
                {
                    _input.Text = string.Empty;
                    UpdatePlaceholder();
                    if (Submitted != null)
                    {
                        Submitted(text);
                    }
                }
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                _input.Text = string.Empty;
                UpdatePlaceholder();
            }
        }

        public void HideChat()
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            if (Visible)
            {
                Hide();
            }
        }

        // Real disposal only happens when the main app exits. X / Alt+F4 / F7 hide the window
        // instead so the WebView2 chat stays connected and reopens instantly.
        public void CloseForAppExit()
        {
            _allowClose = true;
            Close();
        }

        private void UpdateWindowTitle()
        {
            Text = "Primetime Chat \u2014 " + _channel;
        }

        private static Rectangle ClampChatBounds(Rectangle desired)
        {
            Rectangle workArea = Screen.FromRectangle(desired).WorkingArea;
            int minW = Math.Min(240, workArea.Width);
            int minH = Math.Min(240, workArea.Height);
            int width = Math.Max(minW, Math.Min(desired.Width, workArea.Width));
            int height = Math.Max(minH, Math.Min(desired.Height, workArea.Height));
            int x = Math.Max(workArea.Left, Math.Min(desired.X, workArea.Right - width));
            int y = Math.Max(workArea.Top, Math.Min(desired.Y, workArea.Bottom - height));
            return new Rectangle(x, y, width, height);
        }

        private int S(float pixels)
        {
            return (int)Math.Round(pixels * _dpiScale);
        }

        private void UpdateDpiScale()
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
            _dpiScale = dpi / 96f;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x00020000 | 0x00010000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableTaskbarMinimize(Handle);
            Native.SetRoundedCorners(Handle, !IsOverlayMode);
            UpdateDpiScale();
            ApplyOverlayRegion();
            LayoutContent();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            LayoutContent();
        }

        private void LayoutContent()
        {
            if (_webView == null || _input == null || _placeholder == null)
            {
                return;
            }
            Rectangle inner = DisplayRectangle;
            if (inner.Width <= 0 || inner.Height <= 0)
            {
                return;
            }
            UpdateDpiScale();
            if (IsOverlayMode)
            {
                int headerHeight = S(58f);
                _headerRect = new Rectangle(inner.Left, inner.Top, inner.Width, headerHeight);
                _closeRect = Rectangle.Empty;
                _minRect = Rectangle.Empty;
                _inputRect = Rectangle.Empty;
                _bottomArea = 0;
                _input.Visible = false;
                _placeholder.Visible = false;
                _webView.Bounds = new Rectangle(inner.Left, inner.Top + headerHeight, inner.Width, Math.Max(1, inner.Height - headerHeight));
                return;
            }

            int windowHeader = S(58f);
            _headerRect = new Rectangle(inner.Left, inner.Top, inner.Width, windowHeader);
            int closeWidth = S(30f);
            int closeHeight = S(26f);
            int buttonY = _headerRect.Top + (windowHeader - closeHeight) / 2;
            _closeRect = new Rectangle(_headerRect.Right - S(10f) - closeWidth, buttonY, closeWidth, closeHeight);
            _minRect = new Rectangle(_closeRect.Left - S(4f) - closeWidth, buttonY, closeWidth, closeHeight);

            _bottomArea = S(58f);
            int boxHeight = S(40f);
            int boxX = inner.Left + S(12f);
            int boxWidth = Math.Max(40, inner.Width - 2 * S(12f));
            int boxY = inner.Bottom - S(10f) - boxHeight;
            _inputRect = new Rectangle(boxX, boxY, boxWidth, boxHeight);
            int webHeight = Math.Max(1, inner.Height - windowHeader - _bottomArea);
            _webView.Bounds = new Rectangle(inner.Left, inner.Top + windowHeader, inner.Width, webHeight);

            _input.Visible = true;
            _placeholder.Visible = true;
            int inputX = boxX + S(11f);
            int inputWidth = Math.Max(10, boxWidth - 2 * S(11f));
            int inputHeight = _input.PreferredHeight;
            int inputY = boxY + (boxHeight - inputHeight) / 2;
            _input.Bounds = new Rectangle(inputX, inputY, inputWidth, inputHeight);
            _placeholder.Bounds = new Rectangle(inputX, inputY, inputWidth, inputHeight);
            UpdatePlaceholder();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated)
            {
                Native.SetRoundedCorners(Handle, !IsOverlayMode);
                ApplyOverlayRegion();
            }
            LayoutContent();
            Invalidate();
            if (WindowState == FormWindowState.Minimized)
            {
                _wasMinimized = true;
            }
            else if (_wasMinimized)
            {
                _wasMinimized = false;
                if (Restored != null)
                {
                    Restored();
                }
            }
        }

        private static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            if (diameter <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }
            RectangleF arc = new RectangleF(rect.X, rect.Y, diameter, diameter);
            path.AddArc(arc, 180f, 90f);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270f, 90f);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0f, 90f);
            arc.X = rect.X;
            path.AddArc(arc, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private void DrawWindowButton(Graphics g, Rectangle rect, bool hover, bool isClose)
        {
            if (hover)
            {
                using (SolidBrush hoverBrush = new SolidBrush(Color.FromArgb(46, 46, 56)))
                using (GraphicsPath gp = RoundedRect(rect, S(7f)))
                {
                    g.FillPath(hoverBrush, gp);
                }
            }
            float cx = rect.Left + rect.Width / 2f;
            float cy = rect.Top + rect.Height / 2f;
            Color color = hover ? Color.White : Color.FromArgb(204, 204, 220);
            using (Pen pen = new Pen(color, Math.Max(1f, S(1.5f))))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (isClose)
                {
                    float arm = S(3.6f);
                    g.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
                    g.DrawLine(pen, cx - arm, cy + arm, cx + arm, cy - arm);
                }
                else
                {
                    float arm = S(4.2f);
                    g.DrawLine(pen, cx - arm, cy, cx + arm, cy);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_headerRect.Width <= 0 || _headerRect.Height <= 0)
            {
                return;
            }
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (SolidBrush backgroundBrush = new SolidBrush(Color.Black))
            {
                g.FillRectangle(backgroundBrush, ClientRectangle);
            }
            if (IsOverlayMode)
            {
                // Same left border line as the Following overlay panel.
                using (Pen border = new Pen(Color.FromArgb(34, 34, 42), 1f))
                {
                    g.DrawLine(border, 0f, 0f, 0f, Height);
                }
            }
            // Header uses the Following panel background (#0f0f12); the chat body stays pitch black.
            using (SolidBrush headerBrush = new SolidBrush(Color.FromArgb(15, 15, 18)))
            {
                g.FillRectangle(headerBrush, _headerRect);
            }
            using (Pen separator = new Pen(Color.FromArgb(31, 31, 38), 1f))
            {
                g.DrawLine(separator, _headerRect.Left, _headerRect.Bottom - 0.5f, _headerRect.Right, _headerRect.Bottom - 0.5f);
            }

            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Near;
                sf.Alignment = StringAlignment.Near;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (SolidBrush titleBrush = new SolidBrush(Color.White))
                {
                    g.DrawString("CHAT", _overlayTitleFont, titleBrush,
                        new RectangleF(_headerRect.Left + S(14f), _headerRect.Top + S(3f), _headerRect.Width - S(28f), S(30f)), sf);
                }
                float liveRight = IsOverlayMode ? _headerRect.Right - S(18f) : _minRect.Left - S(10f);
                float liveWidth = Math.Max(20f, liveRight - (_headerRect.Left + S(15f)));
                using (SolidBrush liveBrush = new SolidBrush(Color.FromArgb(255, 104, 112)))
                {
                    g.DrawString(_liveText, _overlayLiveFont, liveBrush,
                        new RectangleF(_headerRect.Left + S(15f), _headerRect.Top + S(34f), liveWidth, S(18f)), sf);
                }
            }

            if (IsOverlayMode)
            {
                return;
            }

            DrawWindowButton(g, _minRect, _minHover, false);
            DrawWindowButton(g, _closeRect, _closeHover, true);

            if (_inputRect.Width > 0 && _inputRect.Height > 0)
            {
                using (GraphicsPath boxPath = RoundedRect(new RectangleF(_inputRect.X, _inputRect.Y, _inputRect.Width, _inputRect.Height), S(8f)))
                using (SolidBrush boxBrush = new SolidBrush(Color.Black))
                {
                    g.FillPath(boxBrush, boxPath);
                }
                Color borderColor = _input.Focused ? Color.FromArgb(92, 92, 108) : Color.FromArgb(46, 46, 58);
                using (GraphicsPath boxPath = RoundedRect(new RectangleF(_inputRect.X + 1f, _inputRect.Y + 1f, Math.Max(1f, _inputRect.Width - 2f), Math.Max(1f, _inputRect.Height - 2f)), S(8f)))
                using (Pen border = new Pen(borderColor, Math.Max(1f, S(1.4f))))
                {
                    g.DrawPath(border, boxPath);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool closeHover = !IsOverlayMode && _closeRect.Contains(e.Location);
            bool minHover = !IsOverlayMode && _minRect.Contains(e.Location);
            Cursor desired = (closeHover || minHover) ? Cursors.Hand : Cursors.Default;
            if (Cursor != desired)
            {
                Cursor = desired;
            }
            if (closeHover != _closeHover || minHover != _minHover)
            {
                _closeHover = closeHover;
                _minHover = minHover;
                Invalidate(_headerRect);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Cursor = Cursors.Default;
            if (_closeHover || _minHover)
            {
                _closeHover = false;
                _minHover = false;
                Invalidate(_headerRect);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || IsOverlayMode)
            {
                return;
            }
            if (_closeRect.Contains(e.Location))
            {
                Close();
                return;
            }
            if (_minRect.Contains(e.Location))
            {
                try
                {
                    WindowState = FormWindowState.Minimized;
                }
                catch
                {
                }
                return;
            }
            if (_headerRect.Contains(e.Location))
            {
                // Windowed chat can be dragged by its header while it is the active window; it
                // still follows the main window's moves/resizes with this offset kept.
                Native.POINT cursor;
                if (Native.GetCursorPos(out cursor))
                {
                    Native.ReleaseCapture();
                    IntPtr pos = (IntPtr)((cursor.Y << 16) | (cursor.X & 0xFFFF));
                    Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, (IntPtr)Native.HTCAPTION, pos);
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_EXITSIZEMOVE)
            {
                base.WndProc(ref m);
                if (!_isClosing && !IsOverlayMode && WindowState == FormWindowState.Normal && WindowMoved != null)
                {
                    WindowMoved();
                }
                return;
            }
            base.WndProc(ref m);
        }

        // ------------------------------------------------------------------
        // WebView2 chat page
        // ------------------------------------------------------------------

        private void OnShownAsync(object sender, EventArgs e)
        {
            StartInitialization();
        }

        private async void StartInitialization()
        {
            if (_initialized || _isClosing || IsDisposed)
            {
                return;
            }
            try
            {
                if (_environment == null)
                {
                    return;
                }
                await _webView.EnsureCoreWebView2Async(_environment);
                if (_isClosing || IsDisposed)
                {
                    return;
                }
                CoreWebView2 core = _webView.CoreWebView2;
                CoreWebView2Settings settings = core.Settings;
                settings.AreDevToolsEnabled = false;
                settings.AreDefaultContextMenusEnabled = true;
                settings.AreBrowserAcceleratorKeysEnabled = true;
                settings.IsStatusBarEnabled = false;
                settings.IsBuiltInErrorPageEnabled = true;
                settings.IsZoomControlEnabled = false;
                settings.IsPinchZoomEnabled = false;
                settings.IsSwipeNavigationEnabled = false;
                core.NewWindowRequested += OnNewWindowRequested;
                core.WebMessageReceived += OnWebMessageReceived;
                core.NavigationCompleted += OnNavigationCompleted;
                await core.AddScriptToExecuteOnDocumentCreatedAsync(ChatScript);
                if (_isClosing || IsDisposed)
                {
                    return;
                }
                _initialized = true;
                NavigateToChat();
            }
            catch (Exception ex)
            {
                Logger.Write("Chat init error: " + ex.Message);
                if (!_isClosing && !IsDisposed && Visible)
                {
                    MessageBox.Show(this, "The chat window could not start.\n\n" + ex.Message, "Primetime Chat",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                }
            }
        }

        private void NavigateToChat()
        {
            if (!_initialized || _isClosing || IsDisposed)
            {
                return;
            }
            CoreWebView2 core = _webView.CoreWebView2;
            if (core == null)
            {
                return;
            }
            string url = "https://www.twitch.tv/popout/" + Uri.EscapeDataString(_channel) + "/chat?popout=";
            Logger.Write("Chat navigate: " + url);
            try
            {
                core.Navigate(url);
            }
            catch (Exception ex)
            {
                Logger.Write("Chat navigate failed: " + ex.Message);
            }
        }

        private void OnNavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess || _isClosing || IsDisposed)
            {
                return;
            }
            try
            {
                CoreWebView2 core = _webView != null ? _webView.CoreWebView2 : null;
                if (core == null)
                {
                    return;
                }
                if (core.Source == null || core.Source.IndexOf("/popout/", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return;
                }
                ApplyOverlayScript();
            }
            catch
            {
            }
        }

        public void SetChannel(string channel)
        {
            if (string.IsNullOrEmpty(channel) || _isClosing || IsDisposed)
            {
                return;
            }
            if (string.Equals(_channel, channel, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            _channel = channel;
            UpdateWindowTitle();
            Invalidate(_headerRect);
            NavigateToChat();
        }

        public void ReloadForLogin()
        {
            if (_isClosing || IsDisposed)
            {
                return;
            }
            if (_initialized)
            {
                NavigateToChat();
            }
        }

        private void OnNewWindowRequested(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            string uriText = e.Uri ?? string.Empty;
            Uri uri;
            if (!Uri.TryCreate(uriText, UriKind.Absolute, out uri))
            {
                return;
            }
            if (uri.Scheme != "http" && uri.Scheme != "https")
            {
                return;
            }
            string host = uri.Host.ToLowerInvariant();
            if (host == "twitch.tv" || host.EndsWith(".twitch.tv", StringComparison.Ordinal))
            {
                CoreWebView2 core = _webView != null ? _webView.CoreWebView2 : null;
                if (core != null)
                {
                    try
                    {
                        core.Navigate(uriText);
                    }
                    catch (Exception ex)
                    {
                        Logger.Write("Chat navigate failed: " + ex.Message);
                    }
                }
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(uriText) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Logger.Write("Chat open external failed: " + ex.Message);
            }
        }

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
            if (command == "hide-chat")
            {
                Close();
            }
            else if (command == "escape")
            {
                if (EscapeRequested != null)
                {
                    EscapeRequested();
                }
            }
            else if (command.StartsWith("type:", StringComparison.Ordinal))
            {
                string text = command.Substring(5);
                if (string.IsNullOrEmpty(text))
                {
                    return;
                }
                if (IsOverlayMode)
                {
                    // The overlay has no input box; route typed characters into the compact
                    // chat type box owned by the player window.
                    if (TypeRequested != null)
                    {
                        TypeRequested(text);
                    }
                }
                else
                {
                    // Docked chat: typing while the chat window has focus goes straight into the
                    // visible bottom type box.
                    TypeIntoInput(text);
                }
            }
        }

        private void TypeIntoInput(string text)
        {
            if (string.IsNullOrEmpty(text) || _input == null || _input.IsDisposed)
            {
                return;
            }
            int length = Math.Min(text.Length, Math.Max(0, _input.MaxLength - _input.TextLength));
            if (length <= 0)
            {
                return;
            }
            try
            {
                if (!_input.Focused)
                {
                    _input.Focus();
                }
            }
            catch
            {
            }
            _input.Text += text.Substring(0, length);
            _input.SelectionStart = _input.TextLength;
            UpdatePlaceholder();
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (!_isClosing && (_input == null || !_input.Focused) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
                string text = e.KeyChar.ToString();
                if (IsOverlayMode)
                {
                    if (TypeRequested != null)
                    {
                        TypeRequested(text);
                    }
                }
                else
                {
                    TypeIntoInput(text);
                }
                return;
            }
            base.OnKeyPress(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData & Keys.KeyCode) == Keys.F7 && (keyData & (Keys.Control | Keys.Alt | Keys.Shift)) == 0)
            {
                Close();
                return true;
            }
            if ((keyData & Keys.KeyCode) == Keys.Escape && (keyData & (Keys.Control | Keys.Alt | Keys.Shift)) == 0
                && (_input == null || !_input.Focused))
            {
                Func<bool> handlers = EscapeRequested;
                if (handlers != null)
                {
                    foreach (Func<bool> handler in handlers.GetInvocationList())
                    {
                        if (handler())
                        {
                            return true;
                        }
                    }
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Hide on any normal close attempt (header X, Alt+F4, taskbar close, F7, WM_CLOSE).
            // Only the main app's CloseForAppExit(), Windows shutdown or Task Manager actually
            // destroy the window and its WebView2 connection.
            if (!_allowClose && e.CloseReason != CloseReason.WindowsShutDown)
            {
                e.Cancel = true;
                Hide();
                if (HiddenByUser != null)
                {
                    HiddenByUser();
                }
                return;
            }
            _isClosing = true;
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _overlayTitleFont.Dispose();
                _overlayLiveFont.Dispose();
                if (_input != null) _input.Font.Dispose();
                if (_placeholder != null) _placeholder.Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
