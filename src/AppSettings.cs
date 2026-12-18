using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace TwitchBorderless
{
    internal sealed class AppSettings
    {
        public const string DefaultChannel = "jokerdtv";
        private static readonly Regex ChannelPattern = new Regex("^[a-z0-9_]{2,25}$", RegexOptions.Compiled);

        public string Channel = DefaultChannel;
        public bool HasBounds;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public bool TopMost;
        public bool SidebarVisible = true;
        public bool HasSideBounds;
        public int SideX;
        public int SideY;
        public int SideWidth;
        public int SideHeight;
        public bool ChatOpen;
        public bool ChatHasBounds;
        public int ChatX;
        public int ChatY;
        public int ChatWidth;
        public int ChatHeight;
        public int ChatOffsetX;
        public int ChatOffsetY;

        public static AppSettings Load(string path)
        {
            AppSettings settings = new AppSettings();
            try
            {
                if (!File.Exists(path))
                {
                    return settings;
                }
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith(";", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();
                    switch (key)
                    {
                        case "channel":
                            {
                                string normalized = NormalizeChannel(value);
                                if (normalized != null)
                                {
                                    settings.Channel = normalized;
                                }
                                break;
                            }
                        case "x":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.X = v;
                                break;
                            }
                        case "y":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.Y = v;
                                break;
                            }
                        case "width":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.Width = v;
                                break;
                            }
                        case "height":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.Height = v;
                                break;
                            }
                        case "topmost":
                            settings.TopMost = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                            break;
                        case "sidebar":
                            settings.SidebarVisible = value != "0" && !value.Equals("false", StringComparison.OrdinalIgnoreCase);
                            break;
                        case "sidex":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.SideX = v;
                                break;
                            }
                        case "sidey":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.SideY = v;
                                break;
                            }
                        case "sidewidth":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.SideWidth = v;
                                break;
                            }
                        case "sideheight":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.SideHeight = v;
                                break;
                            }
                        case "chatopen":
                            settings.ChatOpen = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                            break;
                        case "chatx":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.ChatX = v;
                                break;
                            }
                        case "chaty":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.ChatY = v;
                                break;
                            }
                        case "chatwidth":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.ChatWidth = v;
                                break;
                            }
                        case "chatheight":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.ChatHeight = v;
                                break;
                            }
                        case "chatoffsetx":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.ChatOffsetX = v;
                                break;
                            }
                        case "chatoffsety":
                            {
                                int v;
                                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) settings.ChatOffsetY = v;
                                break;
                            }
                    }
                }
                settings.HasBounds = settings.Width >= 320 && settings.Height >= 180;
                settings.HasSideBounds = settings.SideWidth >= 320 && settings.SideHeight >= 180;
                settings.ChatHasBounds = settings.ChatWidth >= 280 && settings.ChatHeight >= 320;
                if (Math.Abs(settings.ChatOffsetX) > 6000 || Math.Abs(settings.ChatOffsetY) > 6000)
                {
                    settings.ChatOffsetX = 0;
                    settings.ChatOffsetY = 0;
                }
            }
            catch (Exception ex)
            {
                Logger.Write("Settings load failed: " + ex.Message);
            }
            return settings;
        }

        public void Save(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Primetime Twitch Player settings");
                sb.AppendLine("channel=" + Channel);
                sb.AppendLine("x=" + X.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("y=" + Y.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("width=" + Width.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("height=" + Height.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("topmost=" + (TopMost ? "1" : "0"));
                sb.AppendLine("sidebar=" + (SidebarVisible ? "1" : "0"));
                sb.AppendLine("sidex=" + SideX.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("sidey=" + SideY.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("sidewidth=" + SideWidth.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("sideheight=" + SideHeight.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("chatopen=" + (ChatOpen ? "1" : "0"));
                sb.AppendLine("chatx=" + ChatX.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("chaty=" + ChatY.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("chatwidth=" + ChatWidth.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("chatheight=" + ChatHeight.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("chatoffsetx=" + ChatOffsetX.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("chatoffsety=" + ChatOffsetY.ToString(CultureInfo.InvariantCulture));
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Logger.Write("Settings save failed: " + ex.Message);
            }
        }

        public static string NormalizeChannel(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return null;
            }
            string text = input.Trim();
            if (text.Length == 0)
            {
                return null;
            }

            Uri uri;
            if (Uri.TryCreate(text, UriKind.Absolute, out uri))
            {
                if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                {
                    return null;
                }
                if (!IsTwitchHost(uri.Host))
                {
                    return null;
                }
                string host = uri.Host.ToLowerInvariant();
                if (host == "player.twitch.tv")
                {
                    Dictionary<string, string> query = ParseQuery(uri.Query);
                    string fromQuery;
                    if (query.TryGetValue("channel", out fromQuery))
                    {
                        text = fromQuery;
                    }
                    else
                    {
                        return null;
                    }
                }
                else
                {
                    string path = uri.AbsolutePath.Trim('/');
                    if (path.StartsWith("popout/", StringComparison.OrdinalIgnoreCase))
                    {
                        path = path.Substring("popout/".Length);
                    }
                    int slash = path.IndexOf('/');
                    if (slash >= 0)
                    {
                        path = path.Substring(0, slash);
                    }
                    text = path;
                }
            }
            else
            {
                text = text.TrimStart('@');
                if (text.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                {
                    text = text.Substring(4);
                }
                if (text.StartsWith("twitch.tv/", StringComparison.OrdinalIgnoreCase))
                {
                    text = text.Substring("twitch.tv/".Length);
                }
                int slash = text.IndexOf('/');
                if (slash >= 0)
                {
                    text = text.Substring(0, slash);
                }
                int question = text.IndexOf('?');
                if (question >= 0)
                {
                    text = text.Substring(0, question);
                }
            }

            text = text.Trim().Trim('/').ToLowerInvariant();
            return ChannelPattern.IsMatch(text) ? text : null;
        }

        public static string BuildPlayerUrl(string channel)
        {
            string normalized = NormalizeChannel(channel);
            if (normalized == null)
            {
                normalized = DefaultChannel;
            }
            return "https://player.twitch.tv/?channel=" + Uri.EscapeDataString(normalized)
                + "&enableExtensions=false&muted=false&parent=twitch.tv&player=popout&quality=auto&volume=1";
        }

        private static bool IsTwitchHost(string host)
        {
            string h = host.ToLowerInvariant();
            return h == "twitch.tv" || h.EndsWith(".twitch.tv", StringComparison.Ordinal);
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query))
            {
                return result;
            }
            string q = query.TrimStart('?');
            foreach (string part in q.Split('&'))
            {
                if (part.Length == 0)
                {
                    continue;
                }
                int eq = part.IndexOf('=');
                if (eq < 0)
                {
                    result[Uri.UnescapeDataString(part.Replace('+', ' '))] = string.Empty;
                }
                else
                {
                    string k = Uri.UnescapeDataString(part.Substring(0, eq).Replace('+', ' '));
                    string v = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
                    result[k] = v;
                }
            }
            return result;
        }
    }
}
