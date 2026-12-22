// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - Settings page with tabs: Appearance, Effects, Behavior, Tools.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    // One titled setting with its control on the right.
    internal sealed class SettingRow : Control
    {
        private readonly Control right;
        private readonly string hint;

        public SettingRow(string title, string hintText, Control rightControl, int height)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = title;
            hint = hintText;
            right = rightControl;
            Height = height;
            AccessibleName = title;
            if (right != null) Controls.Add(right);
            PlaceRight();
        }

        private void PlaceRight()
        {
            if (right == null) return;
            right.Location = new Point(Math.Max(0, Width - right.Width - 14), (Height - right.Height) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PlaceRight();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            float textWidth = Math.Max(60, (right == null ? Width : right.Left) - 28);
            using (Font titleFont = Theme.Ui(10.5F, FontStyle.Bold))
            using (Font hintFont = Theme.Ui(8.5F, FontStyle.Regular))
            using (SolidBrush titleBrush = new SolidBrush(Theme.Text))
            using (SolidBrush hintBrush = new SolidBrush(Theme.Soft))
            using (StringFormat trim = new StringFormat())
            {
                trim.Trimming = StringTrimming.EllipsisCharacter;
                trim.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Text, titleFont, titleBrush, new RectangleF(14, Height / 2F - 22, textWidth, 22), trim);
                g.DrawString(hint, hintFont, hintBrush, new RectangleF(14, Height / 2F + 1, textWidth, 20), trim);
            }
            using (Pen line = new Pen(Color.FromArgb(26, 255, 255, 255))) g.DrawLine(line, 8, Height - 1, Width - 8, Height - 1);
        }
    }

    internal sealed class SettingsPage : PageBase
    {
        private readonly Label subtitle;
        private readonly SegmentPicker tabs;
        private readonly GlassCard panel;
        private readonly RowHost host;
        private readonly List<List<Control>> tabRows = new List<List<Control>>();
        private readonly List<MethodInvoker> syncs = new List<MethodInvoker>();
        private readonly List<Swatch> swatches = new List<Swatch>();
        private bool syncing;

        public SettingsPage(MainForm shell) : base(shell)
        {
            PageParts.Header(this, "Settings", "Make it yours", "Everything here is stored locally and applies instantly unless noted.", out subtitle);
            tabs = new SegmentPicker();
            tabs.Items = new string[] { "Appearance", "Effects", "Behavior", "Tools" };
            tabs.AccessibleName = "Settings section";
            tabs.Height = 36;
            tabs.SelectedIndexChanged += delegate { ShowTab(); };
            Controls.Add(tabs);
            tabs.BringToFront();
            panel = new GlassCard();
            panel.Radius = 22;
            Controls.Add(panel);
            host = new RowHost();
            host.Gap = 0;
            panel.Controls.Add(host);

            tabRows.Add(BuildAppearance());
            tabRows.Add(BuildEffects());
            tabRows.Add(BuildBehavior());
            tabRows.Add(BuildTools());
            Resize += delegate { LayoutPage(); };
        }

        // ---------- row builders ----------

        private SettingRow Toggle(string title, string hint, Func<bool> get, Action<bool> set, bool refreshTheme)
        {
            MoonToggle toggle = new MoonToggle();
            toggle.AccessibleName = title;
            toggle.CheckedChanged += delegate
            {
                if (syncing) return;
                set(toggle.Checked);
                AppPreferences.Save();
                if (refreshTheme) Shell.RefreshTheme();
            };
            syncs.Add(delegate { toggle.SetCheckedSilently(get()); });
            return new SettingRow(title, hint, toggle, 62);
        }

        private SettingRow Choice(string title, string hint, string[] items, int width, Func<int> get, Action<int> set, bool refreshTheme)
        {
            SegmentPicker picker = new SegmentPicker();
            picker.Items = items;
            picker.Size = new Size(width, 34);
            picker.AccessibleName = title;
            picker.SelectedIndexChanged += delegate
            {
                if (syncing) return;
                set(picker.SelectedIndex);
                AppPreferences.Save();
                if (refreshTheme) Shell.RefreshTheme();
            };
            syncs.Add(delegate { picker.SetSelectedSilently(get()); });
            return new SettingRow(title, hint, picker, 62);
        }

        private SettingRow ActionRow(string title, string hint, string button, ButtonKind kind, EventHandler click)
        {
            MoonButton b = Ui.Button(button, kind, 210, 40);
            b.Click += click;
            return new SettingRow(title, hint, b, 66);
        }

        private List<Control> BuildAppearance()
        {
            List<Control> rows = new List<Control>();
            Panel strip = new Panel();
            strip.BackColor = Color.Transparent;
            strip.Size = new Size(Theme.AccentCount * 46, 46);
            for (int i = 0; i < Theme.AccentCount; i++)
            {
                Swatch swatch = new Swatch(i);
                swatch.Location = new Point(i * 46, 0);
                int index = i;
                swatch.Click += delegate
                {
                    AppPreferences.AccentIndex = index;
                    AppPreferences.Save();
                    Shell.RefreshTheme();
                    SyncSwatches();
                    Shell.SetStatus(Theme.AccentNames[index] + " accent selected.", StatusKind.Ok);
                };
                swatches.Add(swatch);
                strip.Controls.Add(swatch);
            }
            rows.Add(new SettingRow("Accent color", "Tints the aurora, buttons, rim light and highlights.", strip, 70));
            rows.Add(Choice("Glass intensity", "How frosted and bright the panes look.", new string[] { "Subtle", "Medium", "Vivid" }, 270,
                delegate { return AppPreferences.GlassLevel; }, delegate(int v) { AppPreferences.GlassLevel = v; }, true));
            rows.Add(Choice("Window opacity", "Let your desktop show through a little.", new string[] { "100%", "95%", "90%" }, 270,
                delegate { return AppPreferences.WindowOpacity; }, delegate(int v) { AppPreferences.WindowOpacity = v; Shell.ApplyWindowOpacity(); }, false));
            rows.Add(Choice("Text size", "Applies after you restart Moonlight.", new string[] { "Compact", "Standard", "Larger" }, 270,
                delegate { return AppPreferences.TextScale < 0.95F ? 0 : (AppPreferences.TextScale > 1.04F ? 2 : 1); },
                delegate(int v)
                {
                    AppPreferences.TextScale = v == 0 ? 0.9F : (v == 2 ? 1.08F : 1F);
                    Shell.SetStatus("Text size saved. Restart Moonlight to apply it.", StatusKind.Info);
                }, false));
            return rows;
        }

        private List<Control> BuildEffects()
        {
            List<Control> rows = new List<Control>();
            rows.Add(Toggle("Animated backdrop", "A slowly drifting aurora behind the glass.", delegate { return AppPreferences.AnimatedBackdrop; }, delegate(bool v) { AppPreferences.AnimatedBackdrop = v; }, false));
            rows.Add(Choice("Backdrop speed", "How quickly the aurora and rim light move.", new string[] { "Calm", "Normal", "Lively" }, 270,
                delegate { return AppPreferences.BackdropSpeed; }, delegate(int v) { AppPreferences.BackdropSpeed = v; }, false));
            rows.Add(Choice("Star density", "How many stars twinkle in the sky.", new string[] { "Few", "Normal", "Lots" }, 270,
                delegate { return AppPreferences.StarDensity; }, delegate(int v) { AppPreferences.StarDensity = v; }, true));
            rows.Add(Toggle("Shooting stars", "An occasional meteor streaks across the sky.", delegate { return AppPreferences.ShootingStars; }, delegate(bool v) { AppPreferences.ShootingStars = v; }, false));
            rows.Add(Toggle("Aurora ribbons", "Soft wavy light bands over the backdrop.", delegate { return AppPreferences.AuroraRibbons; }, delegate(bool v) { AppPreferences.AuroraRibbons = v; }, true));
            rows.Add(Toggle("Cursor spotlight", "Glass lights up where your pointer moves.", delegate { return AppPreferences.CursorGlow; }, delegate(bool v) { AppPreferences.CursorGlow = v; }, true));
            rows.Add(Toggle("Animated rim light", "A moving glint travels around key panels.", delegate { return AppPreferences.RimLight; }, delegate(bool v) { AppPreferences.RimLight = v; }, true));
            rows.Add(Toggle("Moon phase widget", "Shows tonight's real moon in the sidebar.", delegate { return AppPreferences.MoonPhase; }, delegate(bool v) { AppPreferences.MoonPhase = v; }, true));
            rows.Add(Toggle("Reduce motion", "Turns off animation, ripples and spotlight for comfort.", delegate { return AppPreferences.ReducedMotion; }, delegate(bool v) { AppPreferences.ReducedMotion = v; }, true));
            return rows;
        }

        private List<Control> BuildBehavior()
        {
            List<Control> rows = new List<Control>();
            rows.Add(Choice("Open on", "The page Moonlight shows at startup.", new string[] { "Home", "Library", "Graphics", "FastFlags", "Account", "Pulse" }, 440,
                delegate { return AppPreferences.StartPage; }, delegate(int v) { AppPreferences.StartPage = v; }, false));
            rows.Add(Choice("Enter key plays in", "What pressing Enter in the place box does.", new string[] { "Roblox app", "Web page" }, 270,
                delegate { return AppPreferences.PlayInApp ? 0 : 1; }, delegate(int v) { AppPreferences.PlayInApp = v == 0; }, false));
            rows.Add(Toggle("Detect copied Roblox links", "Fills the place box when you return with a link copied.", delegate { return AppPreferences.ClipboardDetect; }, delegate(bool v) { AppPreferences.ClipboardDetect = v; }, false));
            rows.Add(Toggle("Close after launching", "Quit Moonlight once the Roblox app is asked to start.", delegate { return AppPreferences.CloseAfterLaunch; }, delegate(bool v) { AppPreferences.CloseAfterLaunch = v; }, false));
            rows.Add(Toggle("Confirm before applying", "Show the exact FastFlag changes before writing them.", delegate { return AppPreferences.ConfirmBeforeApply; }, delegate(bool v) { AppPreferences.ConfirmBeforeApply = v; }, false));
            rows.Add(Toggle("Check for updates at launch", "Contacts the Moonlight GitHub repository; never installs anything.", delegate { return AppPreferences.CheckUpdatesOnLaunch; }, delegate(bool v) { AppPreferences.CheckUpdatesOnLaunch = v; }, false));
            return rows;
        }

        private List<Control> BuildTools()
        {
            List<Control> rows = new List<Control>();
            rows.Add(ActionRow("Setup check & updates", "Diagnostics, copyable report and SHA-256 verified updates.", "Open", ButtonKind.Primary, delegate
            {
                using (ControlCenterForm center = new ControlCenterForm()) center.ShowDialog(Shell);
            }));
            rows.Add(ActionRow("Data folder", "Favorites, profiles and preferences live here.", "Open folder", ButtonKind.Secondary, delegate
            {
                try { Directory.CreateDirectory(DataPaths.Root); Process.Start(new ProcessStartInfo(DataPaths.Root) { UseShellExecute = true }); }
                catch (Exception ex) { Shell.SetStatus("Couldn't open the folder: " + ex.Message, StatusKind.Error); }
            }));
            rows.Add(ActionRow("Roblox sign-in page", "Opens roblox.com/login in your browser.", "Open Roblox", ButtonKind.Secondary, delegate
            {
                Shell.OpenExternal("https://www.roblox.com/login");
            }));
            rows.Add(ActionRow("Reset preferences", "Restores every appearance and behavior option to default.", "Reset", ButtonKind.Quiet, delegate
            {
                if (!Dialogs.Confirm(Shell, "Reset preferences", "Restore all Moonlight preferences to their defaults?\r\nYour library, profiles and account are not touched.", "Reset", true)) return;
                AppPreferences.ResetToDefaults();
                AppPreferences.Save();
                Shell.ApplyWindowOpacity();
                Shell.RefreshTheme();
                Shell.SetStatus("Preferences reset to defaults.", StatusKind.Ok);
            }));
            rows.Add(new AboutRow());
            return rows;
        }

        // ---------- layout / state ----------

        private void LayoutPage()
        {
            tabs.SetBounds(Math.Max(0, Width - 470), 30, Math.Min(470, Width), 36);
            panel.SetBounds(0, 84, Width, Math.Max(240, Height - 84));
            host.SetBounds(12, 12, panel.Width - 24, panel.Height - 24);
        }

        private void ShowTab()
        {
            host.SetRows(tabRows[tabs.SelectedIndex], false);
            SyncValues();
        }

        private void SyncSwatches()
        {
            foreach (Swatch swatch in swatches) { swatch.Selected = swatch.Index == AppPreferences.AccentIndex; swatch.Invalidate(); }
        }

        private void SyncValues()
        {
            syncing = true;
            foreach (MethodInvoker sync in syncs) sync();
            SyncSwatches();
            syncing = false;
        }

        public override void OnShown()
        {
            LayoutPage();
            ShowTab();
        }
    }

    internal sealed class AboutRow : Control
    {
        private readonly MoonLogo logo = new MoonLogo();

        public AboutRow()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 120;
            logo.SetBounds(14, 22, 52, 52);
            Controls.Add(logo);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            using (Font a = Theme.Ui(11F, FontStyle.Bold))
            using (Font b = Theme.Ui(8.5F, FontStyle.Regular))
            using (SolidBrush ba = new SolidBrush(Theme.Text))
            using (SolidBrush bb = new SolidBrush(Theme.Muted))
            {
                g.DrawString("Moonlight 2.2  ·  Dev build", a, ba, 78, 22);
                g.DrawString("Unofficial; not affiliated with Roblox Corporation.\r\nGot this from someone unknown? Message melandroTools on GitHub.  \u00A9 2026 Melandro.", b, bb, new RectangleF(78, 48, Math.Max(100, Width - 92), 60));
            }
        }
    }
}
