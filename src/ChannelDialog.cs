using System;
using System.Drawing;
using System.Windows.Forms;

namespace TwitchBorderless
{
    internal sealed class ChannelDialog : Form
    {
        private readonly TextBox _input;
        private readonly Label _error;
        private readonly Button _okButton;
        private readonly Button _cancelButton;

        public string Channel { get; private set; }

        public ChannelDialog(string currentChannel)
        {
            Text = "Change Twitch channel";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(432, 174);
            BackColor = Color.FromArgb(24, 24, 27);
            ForeColor = Color.FromArgb(239, 239, 241);
            Font = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
            Padding = new Padding(18, 14, 18, 16);

            Label prompt = new Label();
            prompt.Text = "Twitch channel name or URL";
            prompt.AutoSize = true;
            prompt.Location = new Point(18, 14);
            prompt.ForeColor = Color.FromArgb(173, 173, 184);
            Controls.Add(prompt);

            _input = new TextBox();
            _input.Location = new Point(18, 38);
            _input.Width = ClientSize.Width - 36;
            _input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _input.Text = currentChannel ?? string.Empty;
            _input.BackColor = Color.FromArgb(48, 48, 54);
            _input.ForeColor = Color.FromArgb(239, 239, 241);
            _input.BorderStyle = BorderStyle.FixedSingle;
            _input.Font = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Point);
            Controls.Add(_input);

            _error = new Label();
            _error.Location = new Point(18, 72);
            _error.Width = ClientSize.Width - 36;
            _error.Height = 20;
            _error.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _error.ForeColor = Color.FromArgb(255, 138, 138);
            _error.Text = string.Empty;
            Controls.Add(_error);

            _okButton = new Button();
            _okButton.Text = "Open channel";
            _okButton.Width = 122;
            _okButton.Height = 32;
            _okButton.Location = new Point(ClientSize.Width - 18 - _okButton.Width, 116);
            _okButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _okButton.FlatStyle = FlatStyle.Flat;
            _okButton.FlatAppearance.BorderSize = 0;
            _okButton.BackColor = Color.FromArgb(145, 70, 255);
            _okButton.ForeColor = Color.White;
            _okButton.UseVisualStyleBackColor = false;
            _okButton.Click += OnOkClick;
            Controls.Add(_okButton);

            _cancelButton = new Button();
            _cancelButton.Text = "Cancel";
            _cancelButton.Width = 88;
            _cancelButton.Height = 32;
            _cancelButton.Location = new Point(_okButton.Left - 10 - _cancelButton.Width, 116);
            _cancelButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _cancelButton.FlatStyle = FlatStyle.Flat;
            _cancelButton.FlatAppearance.BorderSize = 0;
            _cancelButton.BackColor = Color.FromArgb(48, 48, 54);
            _cancelButton.ForeColor = Color.FromArgb(239, 239, 241);
            _cancelButton.UseVisualStyleBackColor = false;
            _cancelButton.DialogResult = DialogResult.Cancel;
            Controls.Add(_cancelButton);

            AcceptButton = _okButton;
            CancelButton = _cancelButton;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetDarkTitleBar(Handle);
            Native.SetRoundedCorners(Handle, true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _input.Focus();
            _input.SelectAll();
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            string normalized = AppSettings.NormalizeChannel(_input.Text);
            if (normalized == null)
            {
                _error.Text = "Enter a valid Twitch channel, for example jokerdtv.";
                _input.Focus();
                _input.SelectAll();
                return;
            }
            Channel = normalized;
            DialogResult = DialogResult.OK;
        }
    }
}
