// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight is an unofficial launcher utility. It opens Roblox's official website
// and only writes the officially allowlisted local client settings when requested.
using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Moonlight")]
[assembly: AssemblyDescription("Unofficial Roblox launcher and settings utility")]
[assembly: AssemblyCompany("Melandro")]
[assembly: AssemblyProduct("Moonlight")]
[assembly: AssemblyCopyright("Copyright © 2026 Melandro")]
[assembly: AssemblyVersion("2.3.0.0")]
[assembly: AssemblyFileVersion("2.3.0.0")]

namespace MoonlightLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            AppPreferences.Load();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs args)
            {
                Diagnostics.ShowException("Moonlight error", args.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs args)
            {
                Diagnostics.Write("Unhandled exception: " + args.ExceptionObject);
            };
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                MainForm form = new MainForm();
                form.Shown += delegate { DevNotice.Show(form); };
                Extras.StartSessionTimer(form);
                Application.Run(form);
            }
            catch (Exception ex)
            {
                Diagnostics.ShowException("Moonlight could not start", ex);
            }
        }
    }

    internal static class Diagnostics
    {
        private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "Moonlight-startup.log");

        public static void Write(string line)
        {
            try { File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line + Environment.NewLine); }
            catch { }
        }

        public static void ShowException(string title, Exception ex)
        {
            Write(title + ": " + ex);
            string details = "Moonlight " + Assembly.GetExecutingAssembly().GetName().Version + Environment.NewLine + ex + Environment.NewLine + "Log: " + LogPath;
            DialogResult result = MessageBox.Show(
                "Moonlight hit an error. Details were saved locally to the temporary log.\r\n\r\n" + ex.Message +
                "\r\n\r\nChoose Yes to copy the full error details (they may include local file paths).",
                title, MessageBoxButtons.YesNo, MessageBoxIcon.Error);
            if (result == DialogResult.Yes)
            {
                try
                {
                    Clipboard.SetText(details);
                    MessageBox.Show("Error details copied. Paste them into your support message when you're ready.", "Moonlight", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch { MessageBox.Show("Windows could not access the clipboard. The full details remain in " + LogPath, "Moonlight", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            }
        }
    }
}
