using System;
using System.Threading;
using System.Windows.Forms;

namespace TwitchBorderless
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            AppOptions options;
            try
            {
                options = AppOptions.Parse(args);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Primetime Twitch Player\n\n" + ex.Message
                    + "\n\nUsage: PrimetimeTwitchPlayer.exe [--channel NAME] [--fullscreen] [--profile DIR] [--settings FILE] [--log FILE]",
                    "Primetime Twitch Player", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Logger.Init(options.LogFile);
            Logger.Write("Starting Primetime Twitch Player.");

            if (options.ShowHelp)
            {
                MessageBox.Show(PageAssets.HelpText, "Primetime Twitch Player - Help", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            try
            {
                Application.Run(new PlayerForm(options));
            }
            catch (Exception ex)
            {
                Logger.Write("FATAL: " + ex);
                MessageBox.Show("Primetime Twitch Player stopped unexpectedly.\n\n" + ex.Message,
                    "Primetime Twitch Player", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Logger.Write("Exited.");
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Logger.Write("UI exception: " + e.Exception);
            try
            {
                MessageBox.Show("Primetime Twitch Player hit an unexpected error.\n\n" + e.Exception.Message,
                    "Primetime Twitch Player", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
            }
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Logger.Write("Unhandled exception: " + e.ExceptionObject);
        }
    }
}
