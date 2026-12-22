// Copyright (c) 2026 Melandro. All rights reserved.
using System.Diagnostics;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    // Shown at every launch of a dev build.
    internal static class DevNotice
    {
        private const string Repo = "https://github.com/melandroTools/Moonlight-Roblox-launcher";

        public static void Show(IWin32Window owner)
        {
            string body = "This is a DEV BUILD of Moonlight.\r\n\r\n"
                + "Got it from someone you don't know? Message the original maker,\r\n"
                + "Melandro, on GitHub. The real maker has all of Moonlight's build files.\r\n\r\n"
                + "Melandro does not want pirated copies of this app shared.\r\n"
                + "Please download the real one:\r\n" + Repo;
            if (Dialogs.Confirm(owner, "Moonlight dev build", body, "Open GitHub", true))
            {
                try { Process.Start(new ProcessStartInfo(Repo) { UseShellExecute = true }); }
                catch (System.Exception ex) { Diagnostics.Write("Could not open GitHub: " + ex.Message); }
            }
        }
    }
}
