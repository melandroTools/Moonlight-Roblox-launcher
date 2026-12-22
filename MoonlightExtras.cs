// Copyright (c) 2026 Melandro. All rights reserved.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal static class Extras
    {
        private static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
        private static string DataDir { get { return Path.Combine(Local, "MoonlightLauncher"); } }

        public static void AddCommands(List<PaletteCommand> list, Form form)
        {
            list.Add(new PaletteCommand("Window", "Always on top", "Ctrl+T", delegate { ToggleOnTop(form); }));
            list.Add(new PaletteCommand("Tools", "Open Roblox logs", "Opens in Explorer", delegate { Open(Path.Combine(Local, "Roblox", "logs")); }));
            list.Add(new PaletteCommand("Tools", "Open Moonlight data", "Settings and backups", delegate { Open(DataDir); }));
            list.Add(new PaletteCommand("Tools", "Back up Moonlight data", "Copies settings to your Desktop", delegate { Backup(); }));
            list.Add(new PaletteCommand("Tools", "Copy PC info", "For bug reports", delegate
            {
                Try(delegate
                {
                    Clipboard.SetText("Moonlight " + Application.ProductVersion + "\r\n" + Environment.OSVersion.VersionString
                        + "\r\nCPU threads: " + Environment.ProcessorCount + "\r\nScreen: " + Screen.FromControl(form).Bounds.Size);
                });
            }));
        }

        public static void ToggleOnTop(Form form)
        {
            form.TopMost = !form.TopMost;
            form.Text = form.TopMost ? "Moonlight (on top)" : "Moonlight";
        }

        public static void StartSessionTimer(Form form)
        {
            Timer timer = new Timer();
            timer.Interval = 5000;
            timer.Tick += delegate
            {
                Process[] running = Process.GetProcessesByName("RobloxPlayerBeta");
                string title = form.TopMost ? "Moonlight (on top)" : "Moonlight";
                if (running.Length > 0)
                {
                    try { title += " - Roblox running " + (int)(DateTime.Now - running[0].StartTime).TotalMinutes + " min"; }
                    catch { }
                }
                foreach (Process p in running) p.Dispose();
                form.Text = title;
            };
            form.FormClosed += delegate { timer.Dispose(); };
            timer.Start();
        }

        private static void Open(string folder)
        {
            if (!Directory.Exists(folder)) { MessageBox.Show("Folder not found yet:\r\n" + folder, "Moonlight"); return; }
            Try(delegate { Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true }); });
        }

        // Top-level files only; account tokens are left out.
        private static void Backup()
        {
            Try(delegate
            {
                string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "Moonlight-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                Directory.CreateDirectory(target);
                foreach (string file in Directory.GetFiles(DataDir))
                {
                    string name = Path.GetFileName(file);
                    if (name.IndexOf("token", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("account", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    File.Copy(file, Path.Combine(target, name));
                }
                MessageBox.Show("Saved to " + target, "Moonlight");
            });
        }

        private static void Try(MethodInvoker action)
        {
            try { action(); }
            catch (Exception ex) { Diagnostics.ShowException("Moonlight", ex); }
        }
    }
}
