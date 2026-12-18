using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace TwitchBorderless
{
    internal sealed class FollowsSidebar : Control
    {
        private enum SidebarMode
        {
            Loading,
            NotLoggedIn,
            Ready,
            Error
        }

        private readonly List<FollowedChannel> _channels = new List<FollowedChannel>();
        private SidebarMode _mode = SidebarMode.Loading;
        private bool _refreshing;
        private string _errorText = string.Empty;
        private string _activeLogin = string.Empty;
        private string _activeCategory = string.Empty;

        private int _hoverRow = -1;
        private bool _hoverRefresh;
        private bool _hoverAction;
        private bool _scrollbarHover;
        private bool _draggingThumb;
        private int _dragStartY;
        private int _dragStartScroll;
        private int _scroll;

        private Rectangle _actionRect;
        private Rectangle _refreshRect;

        private float _dpiScale = 1f;
        private bool _overlayMode;

        private readonly Font _headerFont = new Font("Segoe UI", 15.25f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _liveFont = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _nameFont = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _nameBoldFont = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _metaFont = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _metaBoldFont = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _bodyFont = new Font("Segoe UI", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
        private readonly Font _bodyBoldFont = new Font("Segoe UI", 11.5f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _buttonFont = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Point);
        private readonly Font _iconFont = new Font("Segoe MDL2 Assets", 11f, FontStyle.Regular, GraphicsUnit.Point);

        public event Action<string> ChannelSelected;
        public event Action LoginRequested;
        public event Action RefreshRequested;

        public FollowsSidebar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.FromArgb(15, 15, 18);
            TabStop = false;
        }

        public void SetOverlayMode(bool overlay)
        {
            _overlayMode = overlay;
            ApplyOverlayRegion();
            Invalidate();
        }

        private void ApplyOverlayRegion()
        {
            if (!IsHandleCreated)
            {
                return;
            }
            if (!_overlayMode || Width <= 0 || Height <= 0)
            {
                Region = null;
                return;
            }
            using (GraphicsPath path = RoundRect(new RectangleF(0f, 0f, Width, Height), S(10f)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyOverlayRegion();
        }

        public bool HasChannels
        {
            get { return _channels.Count > 0; }
        }

        public int ChannelCount
        {
            get { return _channels.Count; }
        }

        public int LiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _channels.Count; i++)
                {
                    if (_channels[i].IsLive)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public void SetLoading()
        {
            _mode = SidebarMode.Loading;
            _refreshing = true;
            _channels.Clear();
            _errorText = string.Empty;
            _scroll = 0;
            _hoverRow = -1;
            Invalidate();
        }

        public void SetRefreshing(bool refreshing)
        {
            if (_refreshing != refreshing)
            {
                _refreshing = refreshing;
                Invalidate();
            }
        }

        public void SetNotLoggedIn()
        {
            _mode = SidebarMode.NotLoggedIn;
            _refreshing = false;
            _channels.Clear();
            _errorText = string.Empty;
            _scroll = 0;
            _hoverRow = -1;
            Invalidate();
        }

        public void SetError(string message)
        {
            _mode = SidebarMode.Error;
            _refreshing = false;
            _channels.Clear();
            _errorText = message ?? string.Empty;
            _scroll = 0;
            _hoverRow = -1;
            Invalidate();
        }

        public void SetChannels(List<FollowedChannel> channels, string activeLogin)
        {
            _channels.Clear();
            if (channels != null)
            {
                _channels.AddRange(channels);
            }
            _mode = SidebarMode.Ready;
            _refreshing = false;
            _errorText = string.Empty;
            _activeLogin = activeLogin ?? string.Empty;
            _hoverRow = -1;
            _scroll = 0;
            Invalidate();
        }

        public void ClearChannels()
        {
            _channels.Clear();
            _mode = SidebarMode.Loading;
            _refreshing = false;
            _scroll = 0;
            _hoverRow = -1;
            Invalidate();
        }

        public void SetActiveChannel(string login)
        {
            string normalized = login ?? string.Empty;
            if (!string.Equals(_activeLogin, normalized, StringComparison.OrdinalIgnoreCase))
            {
                _activeCategory = string.Empty;
            }
            _activeLogin = normalized;
            Invalidate();
        }

        public void SetActiveCategory(string category)
        {
            string normalized = category ?? string.Empty;
            if (!string.Equals(_activeCategory, normalized, StringComparison.Ordinal))
            {
                _activeCategory = normalized;
                Invalidate();
            }
        }

        public string GetCategoryForChannel(string login)
        {
            if (string.IsNullOrEmpty(login))
            {
                return string.Empty;
            }
            for (int i = 0; i < _channels.Count; i++)
            {
                if (string.Equals(_channels[i].Login, login, StringComparison.OrdinalIgnoreCase))
                {
                    return _channels[i].GameName ?? string.Empty;
                }
            }
            return string.Empty;
        }

        private string GetActiveDisplayName()
        {
            for (int i = 0; i < _channels.Count; i++)
            {
                if (string.Equals(_channels[i].Login, _activeLogin, StringComparison.OrdinalIgnoreCase))
                {
                    string display = _channels[i].DisplayName;
                    if (!string.IsNullOrEmpty(display))
                    {
                        return display;
                    }
                    break;
                }
            }
            return _activeLogin;
        }

        // ------------------------------------------------------------------
        // Layout helpers
        // ------------------------------------------------------------------

        private int S(float pixels)
        {
            return (int)Math.Round(pixels * _dpiScale);
        }

        private void UpdateDpiScale()
        {
            if (!IsHandleCreated)
            {
                return;
            }
            uint dpi = Native.GetDpiForWindow(Handle);
            if (dpi < 72 || dpi > 480)
            {
                dpi = 96;
            }
            _dpiScale = dpi / 96f;
        }

        private int HeaderHeight
        {
            get { return S(80f); }
        }

        private int RowHeight
        {
            get { return S(27f); }
        }

        private int ListTop
        {
            get { return HeaderHeight + S(4f); }
        }

        private int ListBottom
        {
            get { return Height - S(6f); }
        }

        private int TotalRowsHeight
        {
            get { return _channels.Count * RowHeight; }
        }

        private int MaxScroll
        {
            get
            {
                int view = ListBottom - ListTop;
                return Math.Max(0, TotalRowsHeight - Math.Max(0, view));
            }
        }

        private void ClampScroll()
        {
            int max = MaxScroll;
            if (_scroll > max)
            {
                _scroll = max;
            }
            if (_scroll < 0)
            {
                _scroll = 0;
            }
        }

        private int RowAt(Point p)
        {
            if (_mode != SidebarMode.Ready || _channels.Count == 0)
            {
                return -1;
            }
            if (p.X < 0 || p.X > Width || p.Y < ListTop || p.Y >= ListBottom)
            {
                return -1;
            }
            int index = (p.Y - ListTop + _scroll) / RowHeight;
            return (index >= 0 && index < _channels.Count) ? index : -1;
        }

        private bool GetScrollbar(out Rectangle track, out Rectangle thumb)
        {
            track = Rectangle.Empty;
            thumb = Rectangle.Empty;
            int view = ListBottom - ListTop;
            int total = TotalRowsHeight;
            if (_mode != SidebarMode.Ready || view <= 0 || total <= view)
            {
                return false;
            }
            int barWidth = S(5f);
            int margin = S(3f);
            track = new Rectangle(Width - margin - barWidth, ListTop + S(4f), barWidth, view - S(8f));
            if (track.Height <= 0)
            {
                return false;
            }
            int thumbHeight = Math.Max(S(32f), (int)Math.Round(track.Height * (view / (double)total)));
            if (thumbHeight > track.Height)
            {
                thumbHeight = track.Height;
            }
            int max = MaxScroll;
            if (max <= 0)
            {
                return false;
            }
            int span = track.Height - thumbHeight;
            int thumbY = track.Top + (int)Math.Round(span * (_scroll / (double)max));
            thumb = new Rectangle(track.X, thumbY, track.Width, thumbHeight);
            return true;
        }

        private void ScrollToThumbTop(int top)
        {
            Rectangle track;
            Rectangle thumb;
            if (!GetScrollbar(out track, out thumb))
            {
                return;
            }
            int span = track.Height - thumb.Height;
            if (span <= 0)
            {
                return;
            }
            double fraction = (top - track.Top) / (double)span;
            if (fraction < 0.0)
            {
                fraction = 0.0;
            }
            if (fraction > 1.0)
            {
                fraction = 1.0;
            }
            _scroll = (int)Math.Round(MaxScroll * fraction);
            ClampScroll();
            Invalidate();
        }

        private void UpdateThumbDrag(int mouseY)
        {
            Rectangle track;
            Rectangle thumb;
            if (!GetScrollbar(out track, out thumb))
            {
                return;
            }
            int span = track.Height - thumb.Height;
            if (span <= 0)
            {
                return;
            }
            int max = MaxScroll;
            int delta = mouseY - _dragStartY;
            int newScroll = _dragStartScroll + (int)Math.Round(delta * (max / (double)span));
            if (newScroll < 0)
            {
                newScroll = 0;
            }
            if (newScroll > max)
            {
                newScroll = max;
            }
            if (newScroll != _scroll)
            {
                _scroll = newScroll;
                Invalidate();
            }
        }

        // ------------------------------------------------------------------
        // Painting
        // ------------------------------------------------------------------

        protected override void OnPaint(PaintEventArgs e)
        {
            UpdateDpiScale();
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(BackColor);

            using (Pen border = new Pen(Color.FromArgb(34, 34, 42), 1f))
            {
                g.DrawLine(border, 0f, 0f, 0f, Height);
            }

            _actionRect = Rectangle.Empty;
            DrawHeader(g);
            if (_mode == SidebarMode.Ready)
            {
                DrawList(g);
            }
            else
            {
                DrawPlaceholder(g);
            }
        }

        private void DrawHeader(Graphics g)
        {
            int hh = HeaderHeight;
            int iconSize = S(22f);
            int iconTop = S(8f);
            _refreshRect = new Rectangle(Width - S(5f) - iconSize, iconTop, iconSize, iconSize);

            float titleWidth = Math.Max(S(40f), _refreshRect.X - S(7f) - S(14f));
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Near;
                sf.Alignment = StringAlignment.Near;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString("FOLLOWING", _headerFont, textBrush, new RectangleF(S(14f), S(3f), titleWidth, S(30f)), sf);
            }

            if (_mode == SidebarMode.Ready)
            {
                int live = LiveCount;
                if (live > 0)
                {
                    string liveText = live.ToString(CultureInfo.InvariantCulture) + " LIVE";
                    using (SolidBrush liveBrush = new SolidBrush(Color.FromArgb(255, 104, 112)))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.LineAlignment = StringAlignment.Near;
                        sf.Alignment = StringAlignment.Near;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        g.DrawString(liveText, _liveFont, liveBrush,
                            new RectangleF(S(15f), S(34f), Width - S(70f), S(18f)), sf);
                    }
                }
                if (!string.IsNullOrEmpty(_activeCategory) && !string.IsNullOrEmpty(_activeLogin))
                {
                    string categoryText = GetActiveDisplayName() + " - " + _activeCategory;
                    using (SolidBrush categoryBrush = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.LineAlignment = StringAlignment.Near;
                        sf.Alignment = StringAlignment.Near;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        g.DrawString(categoryText, _metaBoldFont, categoryBrush,
                            new RectangleF(S(15f), S(55f), Width - S(28f), S(20f)), sf);
                    }
                }
            }

            DrawIconButton(g, _refreshRect, "\uE72C", _hoverRefresh, _refreshing);

            using (Pen separator = new Pen(Color.FromArgb(31, 31, 38), 1f))
            {
                g.DrawLine(separator, 0f, hh + 0.5f, Width, hh + 0.5f);
            }
        }

        private void DrawIconButton(Graphics g, Rectangle rect, string glyph, bool hover, bool dim)
        {
            if (hover && !dim)
            {
                using (GraphicsPath path = RoundRect(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), S(7f)))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(39, 39, 49)))
                {
                    g.FillPath(brush, path);
                }
            }
            int alpha = dim ? 75 : (hover ? 255 : 175);
            using (SolidBrush glyphBrush = new SolidBrush(Color.FromArgb(alpha, 235, 235, 244)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(glyph, _iconFont, glyphBrush, new RectangleF(rect.X, rect.Y + 1f, rect.Width, rect.Height), sf);
            }
        }

        private void DrawList(Graphics g)
        {
            int top = ListTop;
            int bottom = ListBottom;
            if (bottom <= top)
            {
                return;
            }
            if (_channels.Count == 0)
            {
                DrawCenteredText(g, "No live followed channels.", Color.FromArgb(130, 130, 146));
                return;
            }

            Rectangle track;
            Rectangle thumb;
            bool scrollable = GetScrollbar(out track, out thumb);
            int rightPad = scrollable ? S(17f) : S(12f);

            GraphicsState state = g.Save();
            g.SetClip(new RectangleF(0f, top, Width, bottom - top));
            using (StringFormat nameFormat = new StringFormat())
            using (StringFormat countFormat = new StringFormat())
            {
                nameFormat.LineAlignment = StringAlignment.Center;
                nameFormat.Alignment = StringAlignment.Near;
                nameFormat.FormatFlags = StringFormatFlags.NoWrap;
                nameFormat.Trimming = StringTrimming.EllipsisCharacter;
                countFormat.LineAlignment = StringAlignment.Center;
                countFormat.Alignment = StringAlignment.Far;
                countFormat.FormatFlags = StringFormatFlags.NoWrap;

                for (int i = 0; i < _channels.Count; i++)
                {
                    int y = top + i * RowHeight - _scroll;
                    if (y + RowHeight <= top || y >= bottom)
                    {
                        continue;
                    }
                    FollowedChannel channel = _channels[i];
                    bool active = !string.IsNullOrEmpty(_activeLogin)
                        && string.Equals(channel.Login, _activeLogin, StringComparison.OrdinalIgnoreCase);
                    RectangleF rowRect = new RectangleF(S(6f), y + S(1f), Width - S(12f) - (scrollable ? S(7f) : 0f), RowHeight - S(2f));

                    if (active || i == _hoverRow)
                    {
                        using (GraphicsPath path = RoundRect(rowRect, S(7f)))
                        using (SolidBrush brush = new SolidBrush(active ? Color.FromArgb(32, 27, 49) : Color.FromArgb(25, 25, 32)))
                        {
                            g.FillPath(brush, path);
                        }
                        if (active)
                        {
                            using (GraphicsPath accent = RoundRect(new RectangleF(rowRect.X + S(1f), rowRect.Y + S(5f), S(3f), rowRect.Height - S(10f)), S(1.5f)))
                            using (SolidBrush accentBrush = new SolidBrush(Color.FromArgb(145, 70, 255)))
                            {
                                g.FillPath(accentBrush, accent);
                            }
                        }
                    }

                    float dotRadius = channel.IsLive ? S(3.8f) : S(2.8f);
                    float dotX = rowRect.X + S(15f);
                    float dotY = y + RowHeight / 2f;
                    using (SolidBrush dotBrush = new SolidBrush(channel.IsLive ? Color.FromArgb(255, 77, 89) : Color.FromArgb(62, 62, 74)))
                    {
                        g.FillEllipse(dotBrush, dotX - dotRadius, dotY - dotRadius, dotRadius * 2f, dotRadius * 2f);
                    }

                    string viewersText = channel.IsLive ? FormatViewers(channel.Viewers) : string.Empty;
                    float viewersWidth = 0f;
                    if (viewersText.Length > 0)
                    {
                        viewersWidth = g.MeasureString(viewersText, _metaBoldFont).Width;
                        using (SolidBrush viewerBrush = new SolidBrush(Color.FromArgb(154, 154, 172)))
                        {
                            g.DrawString(viewersText, _metaBoldFont, viewerBrush,
                                new RectangleF(Width - rightPad - viewersWidth - S(3f), y, viewersWidth + S(6f), RowHeight), countFormat);
                        }
                    }

                    float nameX = rowRect.X + S(27f);
                    float nameRight = Width - rightPad - (viewersWidth > 0f ? viewersWidth + S(9f) : 0f);
                    float nameWidth = Math.Max(S(20f), nameRight - nameX);
                    Color nameColor = active
                        ? Color.FromArgb(226, 214, 255)
                        : (channel.IsLive ? Color.FromArgb(242, 242, 246) : Color.FromArgb(137, 137, 153));
                    using (SolidBrush nameBrush = new SolidBrush(nameColor))
                    {
                        g.DrawString(channel.DisplayName, channel.IsLive ? _nameBoldFont : _nameFont, nameBrush,
                            new RectangleF(nameX, y + S(0.5f), nameWidth, RowHeight - S(1f)), nameFormat);
                    }
                }
            }
            g.Restore(state);

            if (scrollable)
            {
                using (GraphicsPath trackPath = RoundRect(new RectangleF(track.X, track.Y, track.Width, track.Height), track.Width / 2f))
                using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(25, 25, 33)))
                {
                    g.FillPath(trackBrush, trackPath);
                }
                Color thumbColor = (_draggingThumb || _scrollbarHover)
                    ? Color.FromArgb(120, 120, 145)
                    : Color.FromArgb(76, 76, 97);
                using (GraphicsPath thumbPath = RoundRect(new RectangleF(thumb.X, thumb.Y, thumb.Width, thumb.Height), thumb.Width / 2f))
                using (SolidBrush thumbBrush = new SolidBrush(thumbColor))
                {
                    g.FillPath(thumbBrush, thumbPath);
                }
            }
        }

        private void DrawPlaceholder(Graphics g)
        {
            int top = ListTop;
            int bottom = ListBottom;
            if (bottom <= top)
            {
                return;
            }
            float centerX = Width / 2f;
            float centerY = top + (bottom - top) * 0.44f;

            if (_mode == SidebarMode.Loading)
            {
                using (StringFormat sf = CenteredFormat())
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(130, 130, 146)))
                {
                    g.DrawString("Loading followed channels...", _bodyFont, brush,
                        new RectangleF(S(12f), centerY - S(14f), Width - S(24f), S(28f)), sf);
                }
                return;
            }

            if (_mode == SidebarMode.NotLoggedIn)
            {
                using (StringFormat sf = CenteredFormat())
                using (SolidBrush heading = new SolidBrush(Color.FromArgb(226, 226, 235)))
                using (SolidBrush body = new SolidBrush(Color.FromArgb(126, 126, 142)))
                {
                    g.DrawString("Log in to Twitch", _bodyBoldFont, heading,
                        new RectangleF(S(12f), centerY - S(56f), Width - S(24f), S(28f)), sf);
                    g.DrawString("See the channels you follow here.", _bodyFont, body,
                        new RectangleF(S(12f), centerY - S(26f), Width - S(24f), S(28f)), sf);
                }
                _actionRect = DrawPillButton(g, "Log in", centerX, centerY + S(36f));
                return;
            }

            if (_mode == SidebarMode.Error)
            {
                using (SolidBrush heading = new SolidBrush(Color.FromArgb(226, 226, 235)))
                using (SolidBrush body = new SolidBrush(Color.FromArgb(126, 126, 142)))
                {
                    using (StringFormat sf = CenteredFormat())
                    {
                        g.DrawString("Couldn't load channels", _bodyBoldFont, heading,
                            new RectangleF(S(10f), centerY - S(62f), Width - S(20f), S(28f)), sf);
                    }
                    string detail = _errorText ?? string.Empty;
                    if (detail.Length > 90)
                    {
                        detail = detail.Substring(0, 90) + "...";
                    }
                    using (StringFormat wrap = new StringFormat())
                    {
                        wrap.Alignment = StringAlignment.Center;
                        wrap.LineAlignment = StringAlignment.Near;
                        wrap.Trimming = StringTrimming.EllipsisWord;
                        g.DrawString(detail, _metaFont, body,
                            new RectangleF(S(16f), centerY - S(28f), Width - S(32f), S(56f)), wrap);
                    }
                }
                _actionRect = DrawPillButton(g, "Try again", centerX, centerY + S(56f));
            }
        }

        private void DrawCenteredText(Graphics g, string text, Color color)
        {
            using (StringFormat sf = CenteredFormat())
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.DrawString(text, _bodyFont, brush,
                    new RectangleF(S(12f), ListTop + (ListBottom - ListTop) * 0.42f, Width - S(24f), S(28f)), sf);
            }
        }

        private static StringFormat CenteredFormat()
        {
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            return sf;
        }

        private Rectangle DrawPillButton(Graphics g, string text, float centerX, float centerY)
        {
            int width = S(112f);
            int height = S(36f);
            Rectangle rect = new Rectangle((int)Math.Round(centerX - width / 2f), (int)Math.Round(centerY - height / 2f), width, height);
            Color background = _hoverAction ? Color.FromArgb(169, 112, 255) : Color.FromArgb(145, 70, 255);
            using (GraphicsPath path = RoundRect(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), S(9f)))
            using (SolidBrush brush = new SolidBrush(background))
            {
                g.FillPath(brush, path);
            }
            using (StringFormat sf = CenteredFormat())
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            {
                g.DrawString(text, _buttonFont, textBrush, new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), sf);
            }
            return rect;
        }

        private static GraphicsPath RoundRect(RectangleF rect, float radius)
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

        private static string FormatViewers(long viewers)
        {
            if (viewers >= 1000000L)
            {
                return (viewers / 1000000.0).ToString("0.#", CultureInfo.InvariantCulture) + "M";
            }
            if (viewers >= 1000L)
            {
                return (viewers / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
            }
            return viewers.ToString(CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------
        // Interaction
        // ------------------------------------------------------------------

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyOverlayRegion();
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_mode != SidebarMode.Ready || _channels.Count == 0)
            {
                return;
            }
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0)
            {
                lines = 3;
            }
            lines = Math.Min(lines, 5);
            int direction = e.Delta > 0 ? -1 : 1;
            _scroll += direction * RowHeight * lines;
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point p = e.Location;
            if (_draggingThumb)
            {
                UpdateThumbDrag(p.Y);
                return;
            }

            bool hoverRefresh = _refreshRect.Contains(p);
            bool hoverAction = !_actionRect.IsEmpty && _actionRect.Contains(p);
            int hoverRow = RowAt(p);
            bool scrollbarHover = false;
            Rectangle track;
            Rectangle thumb;
            if (GetScrollbar(out track, out thumb))
            {
                Rectangle hit = Rectangle.FromLTRB(track.Left - S(5f), track.Top, track.Right + S(3f), track.Bottom);
                scrollbarHover = hit.Contains(p);
            }

            if (hoverRefresh != _hoverRefresh || hoverAction != _hoverAction
                || hoverRow != _hoverRow || scrollbarHover != _scrollbarHover)
            {
                _hoverRefresh = hoverRefresh;
                _hoverAction = hoverAction;
                _hoverRow = hoverRow;
                _scrollbarHover = scrollbarHover;
                Cursor = (hoverRefresh || hoverAction || hoverRow >= 0 || scrollbarHover)
                    ? Cursors.Hand
                    : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_draggingThumb)
            {
                return;
            }
            if (_hoverRefresh || _hoverAction || _hoverRow != -1 || _scrollbarHover)
            {
                _hoverRefresh = false;
                _hoverAction = false;
                _hoverRow = -1;
                _scrollbarHover = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            Point p = e.Location;

            if (_refreshRect.Contains(p))
            {
                if (!_refreshing && RefreshRequested != null)
                {
                    RefreshRequested();
                }
                return;
            }
            if (!_actionRect.IsEmpty && _actionRect.Contains(p))
            {
                if (_mode == SidebarMode.NotLoggedIn && LoginRequested != null)
                {
                    LoginRequested();
                }
                else if (_mode == SidebarMode.Error && RefreshRequested != null)
                {
                    RefreshRequested();
                }
                return;
            }

            Rectangle track;
            Rectangle thumb;
            if (GetScrollbar(out track, out thumb))
            {
                Rectangle hit = Rectangle.FromLTRB(track.Left - S(5f), track.Top, track.Right + S(3f), track.Bottom);
                if (hit.Contains(p))
                {
                    if (!thumb.Contains(p))
                    {
                        ScrollToThumbTop(p.Y - thumb.Height / 2);
                    }
                    _draggingThumb = true;
                    _dragStartY = p.Y;
                    _dragStartScroll = _scroll;
                    Capture = true;
                    Invalidate();
                    return;
                }
            }

            int row = RowAt(p);
            if (row >= 0 && row < _channels.Count && ChannelSelected != null)
            {
                ChannelSelected(_channels[row].Login);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_draggingThumb)
            {
                _draggingThumb = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && _draggingThumb)
            {
                _draggingThumb = false;
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _headerFont.Dispose();
                _liveFont.Dispose();
                _nameFont.Dispose();
                _nameBoldFont.Dispose();
                _metaFont.Dispose();
                _metaBoldFont.Dispose();
                _bodyFont.Dispose();
                _bodyBoldFont.Dispose();
                _buttonFont.Dispose();
                _iconFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
