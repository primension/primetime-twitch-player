using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TwitchBorderless
{
    // Small bottom-center chat input box. It replaces the old chat-window input: typing in the
    // main player opens this single box, Enter sends the message, Esc closes it.
    internal sealed class ChatInputPopup : Form
    {
        private readonly TextBox _input;
        private float _dpiScale = 1f;

        public event Action<string> Submitted;

        public ChatInputPopup()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            BackColor = Color.Black;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Primetime Twitch Player Chat Input";

            _input = new TextBox();
            _input.BorderStyle = BorderStyle.None;
            _input.BackColor = Color.Black;
            _input.ForeColor = Color.FromArgb(239, 239, 241);
            _input.Font = new Font("Segoe UI", 11.5f, FontStyle.Regular, GraphicsUnit.Point);
            _input.MaxLength = 500;
            _input.TabStop = true;
            _input.KeyDown += OnInputKeyDown;
            Controls.Add(_input);
        }

        public string InputText
        {
            get { return _input.Text; }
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

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateDpiScale();
            Native.SetRoundedCorners(Handle, true);
            Native.SetDarkTitleBar(Handle);
            LayoutInput();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutInput();
            Invalidate();
        }

        private void LayoutInput()
        {
            if (_input == null)
            {
                return;
            }
            UpdateDpiScale();
            int height = _input.PreferredHeight;
            int padX = S(15f);
            int width = Math.Max(10, ClientSize.Width - padX * 2);
            int y = Math.Max(0, (ClientSize.Height - height) / 2);
            _input.SetBounds(padX, y, width, height);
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush fill = new SolidBrush(Color.Black))
            {
                g.FillRectangle(fill, ClientRectangle);
            }
        }

        internal void ShowForTyping(Form owner, Rectangle anchorBounds, string initialText, bool topMost)
        {
            if (IsDisposed)
            {
                return;
            }
            if (owner != null && !owner.IsDisposed)
            {
                if (!ReferenceEquals(Owner, owner))
                {
                    Owner = owner;
                }
            }
            TopMost = topMost;
            UpdateDpiScale();
            PositionOn(anchorBounds);
            if (!Visible)
            {
                Show();
            }
            if (!string.IsNullOrEmpty(initialText))
            {
                int length = Math.Min(initialText.Length, Math.Max(0, _input.MaxLength - _input.TextLength));
                if (length > 0)
                {
                    _input.Text += initialText.Substring(0, length);
                }
                _input.SelectionStart = _input.TextLength;
            }
            Activate();
            BringToFront();
            _input.Focus();
        }

        private void PositionOn(Rectangle anchorBounds)
        {
            int width = S(560f);
            int height = S(46f);
            Rectangle screenBounds = Screen.FromRectangle(anchorBounds).Bounds;
            Rectangle workArea = Screen.FromRectangle(anchorBounds).WorkingArea;
            // When the player fills the screen (fullscreen), allow the type box to align with
            // the overlay panels near the physical screen bottom instead of being clamped above
            // the taskbar's working area.
            bool fullscreenAnchor = anchorBounds.Height >= screenBounds.Height - 2;
            Rectangle clampArea = fullscreenAnchor ? screenBounds : workArea;
            width = Math.Min(width, Math.Max(240, clampArea.Width - S(20f)));
            int x = anchorBounds.Left + (anchorBounds.Width - width) / 2;
            // Align the compact type box bottom with the fullscreen overlay panels' bottom
            // margin (42 logical px) so it lines up with the chat/Following panel bottom.
            int y = anchorBounds.Bottom - height - S(42f);
            x = Math.Max(clampArea.Left + S(8f), Math.Min(x, clampArea.Right - width - S(8f)));
            y = Math.Max(clampArea.Top + S(8f), Math.Min(y, clampArea.Bottom - height - S(8f)));
            Bounds = new Rectangle(x, y, width, height);
            LayoutInput();
        }

        private void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                string text = (_input.Text ?? string.Empty).Trim();
                HidePopup();
                if (text.Length > 0 && Submitted != null)
                {
                    Submitted(text);
                }
                return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                HidePopup();
            }
        }

        public void HidePopup()
        {
            if (IsDisposed)
            {
                return;
            }
            _input.Text = string.Empty;
            if (Visible)
            {
                Hide();
            }
            try
            {
                if (Owner != null && !Owner.IsDisposed)
                {
                    Owner.Activate();
                }
            }
            catch
            {
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HidePopup();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                HidePopup();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _input != null)
            {
                _input.Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
