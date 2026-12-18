using System;
using System.IO;
using System.Text;

namespace TwitchBorderless
{
    internal static class Logger
    {
        private static readonly object Sync = new object();
        private static string _path;

        public static void Init(string path)
        {
            lock (Sync)
            {
                _path = string.IsNullOrEmpty(path) ? null : Path.GetFullPath(path);
                if (_path == null)
                {
                    return;
                }
                try
                {
                    string dir = Path.GetDirectoryName(_path);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllText(_path, string.Empty, new UTF8Encoding(false));
                }
                catch
                {
                    _path = null;
                }
            }
        }

        public static void Write(string message)
        {
            lock (Sync)
            {
                if (_path == null)
                {
                    return;
                }
                try
                {
                    string line = DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine;
                    File.AppendAllText(_path, line, new UTF8Encoding(false));
                }
                catch
                {
                    // Logging must never take the player down.
                }
            }
        }

        public static void Write(string format, params object[] args)
        {
            Write(string.Format(format, args));
        }
    }
}
