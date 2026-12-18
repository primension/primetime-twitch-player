using System;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TwitchBorderless
{
    // Sends chat messages through Twitch's IRC WebSocket using the login token from the app's
    // private WebView2 profile. This works even when the chat window is not open, so the compact
    // type box can send without loading or focusing the chat window.
    internal sealed class ChatSenderService : IDisposable
    {
        private const string IrcUrl = "wss://irc-ws.chat.twitch.tv:443";
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private ClientWebSocket _socket;
        private CancellationTokenSource _readCts;
        private Task _readTask;
        private string _token = string.Empty;
        private string _login = string.Empty;
        private string _channel = string.Empty;
        private volatile string _joinedChannel = string.Empty;
        private volatile bool _disposed;

        public async Task<bool> SendAsync(TwitchAuthContext auth, string channel, string message)
        {
            if (_disposed || auth == null || string.IsNullOrEmpty(auth.Token) || string.IsNullOrEmpty(auth.AccountLogin))
            {
                return false;
            }
            string login = auth.AccountLogin.Trim().ToLowerInvariant();
            string token = auth.Token.Trim();
            if (token.StartsWith("oauth:", StringComparison.OrdinalIgnoreCase))
            {
                token = token.Substring(6);
            }
            string target = NormalizeChannel(channel);
            string text = SanitizeMessage(message);
            if (login.Length == 0 || token.Length == 0 || target.Length == 0 || text.Length == 0)
            {
                return false;
            }

            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_disposed)
                {
                    return false;
                }
                bool connected = await EnsureConnectedAsync(token, login, target).ConfigureAwait(false);
                if (!connected)
                {
                    return false;
                }
                bool sent = await SendLineAsync("PRIVMSG #" + target + " :" + text).ConfigureAwait(false);
                if (!sent)
                {
                    CloseSocket();
                    connected = await EnsureConnectedAsync(token, login, target).ConfigureAwait(false);
                    if (connected)
                    {
                        sent = await SendLineAsync("PRIVMSG #" + target + " :" + text).ConfigureAwait(false);
                    }
                }
                if (sent)
                {
                    Logger.Write("Chat message sent.");
                }
                return sent;
            }
            catch (Exception ex)
            {
                Logger.Write("Chat send failed: " + ex.Message);
                CloseSocket();
                return false;
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task<bool> EnsureConnectedAsync(string token, string login, string channel)
        {
            if (_socket != null && _socket.State == WebSocketState.Open
                && string.Equals(_token, token, StringComparison.Ordinal)
                && string.Equals(_login, login, StringComparison.Ordinal))
            {
                if (!string.Equals(_channel, channel, StringComparison.Ordinal))
                {
                    if (!string.IsNullOrEmpty(_channel))
                    {
                        await SendLineAsync("PART #" + _channel).ConfigureAwait(false);
                    }
                    _channel = channel;
                    _joinedChannel = string.Empty;
                    if (await SendLineAsync("JOIN #" + channel).ConfigureAwait(false))
                    {
                        await WaitForJoinAsync(channel, 2200).ConfigureAwait(false);
                    }
                }
                return true;
            }

            CloseSocket();
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
            }

            ClientWebSocket socket = new ClientWebSocket();
            socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
            using (CancellationTokenSource connectCts = new CancellationTokenSource(TimeSpan.FromSeconds(8)))
            {
                await socket.ConnectAsync(new Uri(IrcUrl), connectCts.Token).ConfigureAwait(false);
            }

            _socket = socket;
            _token = token;
            _login = login;
            _channel = channel;
            _joinedChannel = string.Empty;
            _readCts = new CancellationTokenSource();

            StringBuilder buffer = new StringBuilder();
            if (!await SendRawAsync(socket, "CAP REQ :twitch.tv/tags twitch.tv/commands\r\n").ConfigureAwait(false)
                || !await SendRawAsync(socket, "PASS oauth:" + token + "\r\n").ConfigureAwait(false)
                || !await SendRawAsync(socket, "NICK " + login + "\r\n").ConfigureAwait(false))
            {
                CloseSocket();
                return false;
            }

            DateTime deadline = DateTime.UtcNow.AddSeconds(6);
            bool welcomed = false;
            while (DateTime.UtcNow < deadline)
            {
                string line = await ReadLineAsync(socket, buffer, deadline).ConfigureAwait(false);
                if (line == null)
                {
                    break;
                }
                if (IsAuthFailure(line))
                {
                    Logger.Write("Chat sender authentication failed.");
                    CloseSocket();
                    return false;
                }
                if (line.IndexOf(" 001 ", StringComparison.Ordinal) >= 0
                    || line.StartsWith(":tmi.twitch.tv 001 ", StringComparison.Ordinal))
                {
                    welcomed = true;
                    break;
                }
            }
            if (!welcomed)
            {
                Logger.Write("Chat sender could not authenticate.");
                CloseSocket();
                return false;
            }

            if (!await SendRawAsync(socket, "JOIN #" + channel + "\r\n").ConfigureAwait(false))
            {
                CloseSocket();
                return false;
            }

            string initial = buffer.ToString();
            _readTask = Task.Run(() => ReadLoopAsync(socket, initial, _readCts.Token));
            await WaitForJoinAsync(channel, 3500).ConfigureAwait(false);
            Logger.Write("Chat sender connected to #" + channel + ".");
            return true;
        }

        private async Task WaitForJoinAsync(string channel, int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline && !_disposed)
            {
                if (string.Equals(_joinedChannel, channel, StringComparison.Ordinal))
                {
                    return;
                }
                await Task.Delay(25).ConfigureAwait(false);
            }
        }

        private async Task ReadLoopAsync(ClientWebSocket socket, string initialBuffer, CancellationToken token)
        {
            StringBuilder buffer = new StringBuilder(initialBuffer ?? string.Empty);
            try
            {
                while (!token.IsCancellationRequested && socket.State == WebSocketState.Open)
                {
                    string line;
                    do
                    {
                        line = TakeLine(buffer);
                        if (line != null)
                        {
                            await HandleIncomingLineAsync(line).ConfigureAwait(false);
                        }
                    } while (line != null);

                    string next = await ReadLineAsync(socket, buffer, DateTime.MaxValue, token).ConfigureAwait(false);
                    if (next == null)
                    {
                        break;
                    }
                    await HandleIncomingLineAsync(next).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                if (!_disposed)
                {
                    Logger.Write("Chat sender connection closed: " + ex.Message);
                }
            }
        }

        private async Task HandleIncomingLineAsync(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }
            if (line.StartsWith("PING", StringComparison.Ordinal))
            {
                string payload = line.Length > 4 ? line.Substring(4) : " :tmi.twitch.tv";
                await SendLineAsync("PONG" + payload).ConfigureAwait(false);
                return;
            }
            if (IsAuthFailure(line))
            {
                Logger.Write("Chat sender authentication failed.");
                return;
            }
            int joinIndex = line.IndexOf(" JOIN #", StringComparison.Ordinal);
            if (joinIndex >= 0)
            {
                string joined = line.Substring(joinIndex + 7).Trim();
                int space = joined.IndexOf(' ');
                if (space >= 0)
                {
                    joined = joined.Substring(0, space);
                }
                if (joined.Length > 0)
                {
                    _joinedChannel = joined.ToLowerInvariant();
                }
            }
        }

        private static bool IsAuthFailure(string line)
        {
            return line.IndexOf("Login authentication failed", StringComparison.OrdinalIgnoreCase) >= 0
                || line.IndexOf("Improperly formatted auth", StringComparison.OrdinalIgnoreCase) >= 0
                || line.IndexOf("Invalid NICK", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private async Task<bool> SendLineAsync(string line)
        {
            if (_socket == null)
            {
                return false;
            }
            return await SendRawAsync(_socket, line + "\r\n").ConfigureAwait(false);
        }

        private async Task<bool> SendRawAsync(ClientWebSocket socket, string payload)
        {
            if (socket == null || socket.State != WebSocketState.Open)
            {
                return false;
            }
            await _sendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (socket.State != WebSocketState.Open)
                {
                    return false;
                }
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4)))
                {
                    await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, timeout.Token).ConfigureAwait(false);
                }
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private static async Task<string> ReadLineAsync(ClientWebSocket socket, StringBuilder buffer, DateTime deadline)
        {
            return await ReadLineAsync(socket, buffer, deadline, CancellationToken.None).ConfigureAwait(false);
        }

        private static async Task<string> ReadLineAsync(ClientWebSocket socket, StringBuilder buffer, DateTime deadline, CancellationToken token)
        {
            string existing = TakeLine(buffer);
            if (existing != null)
            {
                return existing;
            }
            byte[] bytes = new byte[4096];
            while (true)
            {
                if (deadline != DateTime.MaxValue && DateTime.UtcNow >= deadline)
                {
                    return null;
                }
                using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8)))
                using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(token, timeout.Token))
                {
                    WebSocketReceiveResult result;
                    try
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(bytes), linked.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        return null;
                    }
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        return null;
                    }
                    if (result.Count > 0)
                    {
                        buffer.Append(Encoding.UTF8.GetString(bytes, 0, result.Count));
                    }
                }
                string line = TakeLine(buffer);
                if (line != null)
                {
                    return line;
                }
                if (buffer.Length > 128 * 1024)
                {
                    buffer.Length = 0;
                }
            }
        }

        private static string TakeLine(StringBuilder buffer)
        {
            if (buffer == null || buffer.Length == 0)
            {
                return null;
            }
            string text = buffer.ToString();
            int index = text.IndexOf("\r\n", StringComparison.Ordinal);
            if (index < 0)
            {
                return null;
            }
            string line = text.Substring(0, index);
            buffer.Remove(0, index + 2);
            return line;
        }

        private static string NormalizeChannel(string channel)
        {
            string value = (channel ?? string.Empty).Trim().ToLowerInvariant();
            if (value.StartsWith("#", StringComparison.Ordinal))
            {
                value = value.Substring(1);
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < value.Length && sb.Length < 40; i++)
            {
                char c = value[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')
                {
                    sb.Append(c);
                }
                else
                {
                    return string.Empty;
                }
            }
            return sb.ToString();
        }

        private static string SanitizeMessage(string message)
        {
            string value = (message ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (value.Length > 500)
            {
                value = value.Substring(0, 500);
            }
            return value;
        }

        private void CloseSocket()
        {
            try
            {
                if (_readCts != null)
                {
                    _readCts.Cancel();
                }
            }
            catch
            {
            }
            try
            {
                if (_socket != null)
                {
                    _socket.Abort();
                    _socket.Dispose();
                }
            }
            catch
            {
            }
            _socket = null;
            _joinedChannel = string.Empty;
            try
            {
                if (_readCts != null)
                {
                    _readCts.Dispose();
                }
            }
            catch
            {
            }
            _readCts = null;
            _readTask = null;
        }

        public void Dispose()
        {
            _disposed = true;
            try
            {
                CloseSocket();
            }
            catch
            {
            }
        }
    }
}
