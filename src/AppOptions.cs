using System;
using System.IO;

namespace TwitchBorderless
{
    internal sealed class AppOptions
    {
        public string Channel;
        public string DataDir;
        public string ProfileDir;
        public string SettingsFile;
        public string LogFile;
        public int RemoteDebuggingPort;
        public bool StartFullscreen;
        public bool ShowHelp;

        public static AppOptions Parse(string[] args)
        {
            AppOptions o = new AppOptions();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            o.DataDir = Path.Combine(local, "TwitchBorderless");

            string envProfile = Environment.GetEnvironmentVariable("TWITCH_BORDERLESS_PROFILE");
            string envSettings = Environment.GetEnvironmentVariable("TWITCH_BORDERLESS_SETTINGS");
            string envLog = Environment.GetEnvironmentVariable("TWITCH_BORDERLESS_LOG");

            o.ProfileDir = !string.IsNullOrEmpty(envProfile)
                ? Path.GetFullPath(envProfile)
                : Path.Combine(o.DataDir, "WebView2");
            o.SettingsFile = !string.IsNullOrEmpty(envSettings)
                ? Path.GetFullPath(envSettings)
                : Path.Combine(o.DataDir, "settings.ini");
            o.LogFile = !string.IsNullOrEmpty(envLog) ? Path.GetFullPath(envLog) : null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                string inline = null;
                int eq = arg.IndexOf('=');
                if (arg.StartsWith("--", StringComparison.Ordinal) && eq > 0)
                {
                    inline = arg.Substring(eq + 1);
                    arg = arg.Substring(0, eq);
                }

                switch (arg.ToLowerInvariant())
                {
                    case "--channel":
                        o.Channel = NextValue(args, ref i, inline, arg);
                        break;
                    case "--profile":
                        o.ProfileDir = Path.GetFullPath(NextValue(args, ref i, inline, arg));
                        break;
                    case "--settings":
                        o.SettingsFile = Path.GetFullPath(NextValue(args, ref i, inline, arg));
                        break;
                    case "--log":
                        o.LogFile = Path.GetFullPath(NextValue(args, ref i, inline, arg));
                        break;
                    case "--remote-debugging-port":
                        {
                            string raw = NextValue(args, ref i, inline, arg);
                            int port;
                            if (!int.TryParse(raw, out port) || port < 1 || port > 65535)
                            {
                                throw new ArgumentException("Invalid port for --remote-debugging-port: " + raw);
                            }
                            o.RemoteDebuggingPort = port;
                            break;
                        }
                    case "--fullscreen":
                        o.StartFullscreen = true;
                        break;
                    case "--help":
                    case "-h":
                    case "/?":
                        o.ShowHelp = true;
                        break;
                    default:
                        if (arg.StartsWith("-", StringComparison.Ordinal))
                        {
                            throw new ArgumentException("Unknown option: " + arg);
                        }
                        break;
                }
            }

            return o;
        }

        private static string NextValue(string[] args, ref int index, string inline, string optionName)
        {
            if (inline != null)
            {
                return inline;
            }
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException("Missing value for " + optionName);
            }
            index++;
            return args[index];
        }
    }
}
