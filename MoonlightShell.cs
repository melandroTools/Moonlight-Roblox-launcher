// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - borderless liquid-glass window, navigation, and shared actions.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal enum StatusKind { Info, Ok, Warn, Error }

    internal sealed class MainForm : Form, IBackdropHost
    {
        private const int WM_NCHITTEST = 0x84;
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;
        private const int SidebarWidth = 224;
        private const int Edge = 12;

        [StructLayout(LayoutKind.Sequential)]
        private struct Margins { public int Left, Right, Top, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

        public readonly GameStore Games = new GameStore();
        public readonly FlagStore Flags = new FlagStore();
        public readonly FlagState Pending = new FlagState();
        public readonly ProfileStore Profiles = new ProfileStore();

        private readonly Backdrop backdrop = new Backdrop();
        private StarField stars = new StarField(90);
        private readonly List<Meteor> meteors = new List<Meteor>();
        private readonly Random random = new Random();
        private float time;
        private float nextMeteor = 3F;
        private Point cursorClient = new Point(-1000, -1000);
        private readonly Timer animation = new Timer();
        private readonly Timer poll = new Timer();
        private readonly List<PageBase> pages = new List<PageBase>();
        private readonly List<NavButton> navButtons = new List<NavButton>();
        private float twinkle;
        private int currentPage = -1;
        private bool lastRunning;

        private GlassCard sidebar;
        private GlassCard statusBar;
        private Panel dragZone;
        private Label statusLabel;
        private Label runningLabel;
        private Label versionLabel;
        private MoonLogo logo;
        private Label brand;
        private Label brandSub;
        private OwnerBadge owner;
        private MoonPhaseDisc moonDisc;
        private AccountChip accountChip;
        private CaptionButton minimizeButton;
        private CaptionButton maximizeButton;
        private CaptionButton closeButton;

        public Backdrop Backdrop { get { return backdrop; } }
        public Point CursorClient { get { return cursorClient; } }
        public float Time { get { return time; } }
        public AccountSession Account;

        public MainForm()
        {
            Text = "Moonlight";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(980, 660);
            ClientSize = new Size(1180, 760);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.Ui(9F, FontStyle.Regular);
            DoubleBuffered = true;
            KeyPreview = true;
            Icon = LoadIcon();

            backdrop.Resize(ClientSize);
            BuildChrome();
            BuildPages();
            ReloadPendingFromDisk();
            AppPreferences.ApplyTextScale(this);
            RebuildStars();
            Account = TokenVault.Load();
            AccountChanged();
            Navigate(Math.Max(0, Math.Min(pages.Count - 1, AppPreferences.StartPage)));
            LayoutShell();

            animation.Interval = 50;
            animation.Tick += AnimationTick;
            animation.Start();
            poll.Interval = 3000;
            poll.Tick += delegate { PollRoblox(); };
            poll.Start();
            lastRunning = FlagStore.RobloxRunning();
            UpdateRunningLabel();

            Opacity = AppPreferences.ReducedMotion ? TargetOpacity() : 0.0;
            Timer entrance = new Timer();
            entrance.Interval = 16;
            entrance.Tick += delegate
            {
                if (Opacity < TargetOpacity() - 0.03) Opacity += 0.09;
                else { Opacity = TargetOpacity(); entrance.Stop(); entrance.Dispose(); }
            };
            Activated += delegate { OnWindowActivated(); };
            Shown += delegate
            {
                if (!AppPreferences.ReducedMotion) entrance.Start();
                if (AppPreferences.CheckUpdatesOnLaunch) CheckForUpdateQuietly();
                RestoreAccountAsync();
                if (!AppPreferences.FirstRunCheckShown)
                {
                    AppPreferences.FirstRunCheckShown = true;
                    AppPreferences.Save();
                    using (ControlCenterForm center = new ControlCenterForm()) center.ShowDialog(this);
                }
            };
        }

        private static Icon LoadIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); }
            catch { return null; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED: stops child-control flicker
                cp.Style |= 0x20000; // WS_MINIMIZEBOX so the taskbar can minimize a borderless window
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, 4);   // immersive dark mode
                int round = 2;
                DwmSetWindowAttribute(Handle, 33, ref round, 4);  // rounded corners (Windows 11)
                Margins margins = new Margins();
                margins.Left = 1; margins.Right = 1; margins.Top = 1; margins.Bottom = 1;
                DwmExtendFrameIntoClientArea(Handle, ref margins); // drop shadow for the borderless frame
            }
            catch (Exception ex) { Diagnostics.Write("DWM styling unavailable: " + ex.Message); }
        }

        // ---------- chrome ----------

        private void BuildChrome()
        {
            dragZone = new Panel();
            dragZone.BackColor = Color.Transparent;
            dragZone.SetBounds(0, 0, ClientSize.Width, 48);
            dragZone.MouseDown += DragWindow;
            dragZone.DoubleClick += delegate { ToggleMaximize(); };
            Controls.Add(dragZone);
            dragZone.SendToBack();

            sidebar = new GlassCard();
            sidebar.Radius = 28;
            sidebar.Lift = 0.45F;
            sidebar.MouseDown += DragWindow;
            Controls.Add(sidebar);

            logo = new MoonLogo();
            logo.SetBounds(20, 22, 46, 46);
            logo.MouseDown += DragWindow;
            sidebar.Controls.Add(logo);

            brand = Ui.Label("Moonlight", 15F, FontStyle.Bold, Theme.Text);
            brand.SetBounds(74, 24, 140, 26);
            brand.MouseDown += DragWindow;
            sidebar.Controls.Add(brand);
            brandSub = Ui.Label("DEV BUILD  ·  2.3", 7.5F, FontStyle.Bold, Theme.Accent);
            brandSub.SetBounds(75, 50, 140, 16);
            brandSub.MouseDown += DragWindow;
            sidebar.Controls.Add(brandSub);

            string[] names = new string[] { "Home", "Library", "Graphics", "FastFlags", "Account", "Pulse", "Settings" };
            NavIcon[] icons = new NavIcon[] { NavIcon.Home, NavIcon.Library, NavIcon.Graphics, NavIcon.Flags, NavIcon.Account, NavIcon.Pulse, NavIcon.Settings };
            for (int i = 0; i < names.Length; i++)
            {
                NavButton button = new NavButton(names[i], icons[i]);
                int index = i;
                button.SetBounds(12, 96 + i * 50, SidebarWidth - 24, 46);
                button.Click += delegate { Navigate(index); };
                navButtons.Add(button);
                sidebar.Controls.Add(button);
            }

            accountChip = new AccountChip();
            accountChip.Click += delegate { Navigate(4); };
            sidebar.Controls.Add(accountChip);

            owner = new OwnerBadge();
            sidebar.Controls.Add(owner);
            moonDisc = new MoonPhaseDisc();
            sidebar.Controls.Add(moonDisc);
            sidebar.AnimatedRim = true;
            versionLabel = Ui.Label("v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + "  ·  © 2026 MELANDRO", 7F, FontStyle.Bold, Theme.Soft);
            versionLabel.TextAlign = ContentAlignment.MiddleCenter;
            sidebar.Controls.Add(versionLabel);

            statusBar = new GlassCard();
            statusBar.Radius = 18;
            statusBar.Lift = 0.3F;
            Controls.Add(statusBar);
            statusLabel = Ui.Label("Ready.", 9F, FontStyle.Regular, Theme.Muted);
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusBar.Controls.Add(statusLabel);
            runningLabel = Ui.Label("", 8.5F, FontStyle.Bold, Theme.Muted);
            runningLabel.TextAlign = ContentAlignment.MiddleRight;
            statusBar.Controls.Add(runningLabel);

            minimizeButton = new CaptionButton(CaptionButton.Kind.Minimize);
            maximizeButton = new CaptionButton(CaptionButton.Kind.Maximize);
            closeButton = new CaptionButton(CaptionButton.Kind.Close);
            minimizeButton.Click += delegate { WindowState = FormWindowState.Minimized; };
            maximizeButton.Click += delegate { ToggleMaximize(); };
            closeButton.Click += delegate { Close(); };
            Controls.Add(minimizeButton);
            Controls.Add(maximizeButton);
            Controls.Add(closeButton);
            minimizeButton.BringToFront();
            maximizeButton.BringToFront();
            closeButton.BringToFront();
            dragZone.SendToBack();
        }

        private void BuildPages()
        {
            pages.Add(new HomePage(this));
            pages.Add(new LibraryPage(this));
            pages.Add(new GraphicsPage(this));
            pages.Add(new FlagsPage(this));
            pages.Add(new AccountPage(this));
            pages.Add(new PulsePage(this));
            pages.Add(new SettingsPage(this));
            foreach (PageBase page in pages) Controls.Add(page);
        }

        private void LayoutShell()
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            dragZone.SetBounds(0, 0, w, 48);
            sidebar.SetBounds(Edge, Edge, SidebarWidth, h - Edge * 2);
            owner.SetBounds(14, sidebar.Height - 54 - 40, SidebarWidth - 28, 54);
            moonDisc.SetBounds(10, sidebar.Height - 54 - 40 - 122, SidebarWidth - 20, 112);
            accountChip.SetBounds(14, 96 + 7 * 50 + 12, SidebarWidth - 28, 54);
            moonDisc.Visible = AppPreferences.MoonPhase && sidebar.Height >= 690;
            versionLabel.SetBounds(6, sidebar.Height - 34, SidebarWidth - 12, 20);
            int contentLeft = Edge + SidebarWidth + 14;
            int contentWidth = Math.Max(300, w - contentLeft - Edge - 2);
            int statusHeight = 42;
            statusBar.SetBounds(contentLeft, h - Edge - statusHeight, contentWidth, statusHeight);
            statusLabel.SetBounds(18, 0, Math.Max(100, contentWidth - 230), statusHeight);
            runningLabel.SetBounds(contentWidth - 200, 0, 182, statusHeight);
            int pageTop = 50;
            int pageHeight = Math.Max(200, h - pageTop - Edge - statusHeight - 12);
            foreach (PageBase page in pages) page.SetBounds(contentLeft, pageTop, contentWidth, pageHeight);
            closeButton.Location = new Point(w - Edge - 42, 10);
            maximizeButton.Location = new Point(w - Edge - 42 - 42, 10);
            minimizeButton.Location = new Point(w - Edge - 42 - 84, 10);
            maximizeButton.IsMaximized = WindowState == FormWindowState.Maximized;
            maximizeButton.Invalidate();
        }

        // ---------- navigation ----------

        public void Navigate(int index)
        {
            if (index < 0 || index >= pages.Count || index == currentPage) return;
            currentPage = index;
            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].Visible = i == index;
                navButtons[i].Selected = i == index;
            }
            pages[index].OnShown();
            pages[index].BringToFront();
            minimizeButton.BringToFront();
            maximizeButton.BringToFront();
            closeButton.BringToFront();
        }

        public void RefreshAll()
        {
            if (currentPage >= 0) pages[currentPage].OnShown();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Control && e.KeyCode == Keys.K)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                OpenPalette();
                return;
            }
            if (e.Control && e.KeyCode == Keys.T) { Extras.ToggleOnTop(this); e.Handled = true; e.SuppressKeyPress = true; return; }
            if (e.KeyCode == Keys.F5) { RefreshAll(); SetStatus("Refreshed.", StatusKind.Info); e.Handled = true; e.SuppressKeyPress = true; return; }
            if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D7)
            {
                Navigate(e.KeyCode - Keys.D1);
                e.Handled = true;
            }
        }

        // ---------- theme / animation ----------

        public void RefreshTheme()
        {
            backdrop.Render();
            RebuildStars();
            LayoutShell();
            Invalidate(true);
            InvalidateGlass(this);
            foreach (NavButton button in navButtons) button.Invalidate();
            RefreshAll();
        }

        private static void InvalidateGlass(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is GlassCard) child.Invalidate(true);
                else if (child.HasChildren) InvalidateGlass(child);
            }
        }

        private static float[] SpeedFactors = new float[] { 0.45F, 1F, 1.8F };

        private void AnimationTick(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized || !Visible || Form.ActiveForm != this) return;
            Point now = PointToClient(Cursor.Position);
            bool moved = Math.Abs(now.X - cursorClient.X) + Math.Abs(now.Y - cursorClient.Y) > 3;
            cursorClient = now;
            bool animate = AppPreferences.AnimatedBackdrop && !AppPreferences.ReducedMotion;
            if (animate)
            {
                float dt = 0.05F * SpeedFactors[Math.Max(0, Math.Min(2, AppPreferences.BackdropSpeed))];
                time += dt;
                twinkle += 0.05F;
                backdrop.Advance(dt);
                StepMeteors(0.05F);
                Invalidate(false);
                InvalidateGlass(this);
            }
            else if (AppPreferences.CursorGlow && !AppPreferences.ReducedMotion && moved)
            {
                InvalidateGlass(this);
            }
        }

        private void StepMeteors(float dt)
        {
            if (!AppPreferences.ShootingStars) { meteors.Clear(); return; }
            nextMeteor -= dt;
            if (nextMeteor <= 0F && meteors.Count < 3)
            {
                meteors.Add(Meteor.Spawn(random, ClientSize));
                nextMeteor = 4F + (float)random.NextDouble() * 9F;
            }
            for (int i = meteors.Count - 1; i >= 0; i--)
                if (!meteors[i].Step(dt, ClientSize)) meteors.RemoveAt(i);
        }

        public void RebuildStars()
        {
            int[] counts = new int[] { 45, 90, 170 };
            stars = new StarField(counts[Math.Max(0, Math.Min(2, AppPreferences.StarDensity))]);
            Invalidate(true);
        }

        private static double TargetOpacity()
        {
            double[] levels = new double[] { 1.0, 0.95, 0.9 };
            return levels[Math.Max(0, Math.Min(2, AppPreferences.WindowOpacity))];
        }

        public void ApplyWindowOpacity()
        {
            Opacity = TargetOpacity();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (backdrop.Frame != null)
            {
                InterpolationMode previous = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.DrawImage(backdrop.Frame, ClientRectangle, 0, 0, backdrop.Frame.Width, backdrop.Frame.Height, GraphicsUnit.Pixel, Glass.TileFlip);
                g.InterpolationMode = previous;
            }
            else g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            stars.Paint(g, ClientRectangle, twinkle);
            foreach (Meteor meteor in meteors) meteor.Paint(g);
            using (Pen border = new Pen(Color.FromArgb(46, 255, 255, 255)))
                g.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (backdrop == null || sidebar == null) return;
            if (ClientSize.Width > 0 && ClientSize.Height > 0) backdrop.Resize(ClientSize);
            LayoutShell();
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animation.Dispose();
                poll.Dispose();
                backdrop.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---------- window behavior ----------

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || WindowState == FormWindowState.Maximized) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else
            {
                Screen screen = Screen.FromControl(this);
                Rectangle work = screen.WorkingArea;
                // position is relative to the current monitor
                MaximizedBounds = new Rectangle(work.X - screen.Bounds.X, work.Y - screen.Bounds.Y, work.Width, work.Height);
                WindowState = FormWindowState.Maximized;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref message);
                if ((int)message.Result == 1)
                {
                    long raw = message.LParam.ToInt64();
                    Point point = PointToClient(new Point((short)(raw & 0xFFFF), (short)((raw >> 16) & 0xFFFF)));
                    const int grip = 7;
                    bool left = point.X < grip, right = point.X >= ClientSize.Width - grip;
                    bool top = point.Y < grip, bottom = point.Y >= ClientSize.Height - grip;
                    if (top && left) message.Result = (IntPtr)HTTOPLEFT;
                    else if (top && right) message.Result = (IntPtr)HTTOPRIGHT;
                    else if (bottom && left) message.Result = (IntPtr)HTBOTTOMLEFT;
                    else if (bottom && right) message.Result = (IntPtr)HTBOTTOMRIGHT;
                    else if (left) message.Result = (IntPtr)HTLEFT;
                    else if (right) message.Result = (IntPtr)HTRIGHT;
                    else if (top) message.Result = (IntPtr)HTTOP;
                    else if (bottom) message.Result = (IntPtr)HTBOTTOM;
                }
                return;
            }
            base.WndProc(ref message);
        }

        // ---------- status ----------

        public void SetStatus(string text, StatusKind kind)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = kind == StatusKind.Ok ? Theme.Mint : (kind == StatusKind.Warn ? Theme.Warn : (kind == StatusKind.Error ? Theme.Danger : Theme.Muted));
            statusBar.Invalidate(true);
        }

        private void PollRoblox()
        {
            bool running = FlagStore.RobloxRunning();
            if (running == lastRunning) return;
            lastRunning = running;
            UpdateRunningLabel();
            if (currentPage == 0) pages[0].OnShown();
        }

        public bool RobloxRunning { get { return lastRunning; } }

        private void UpdateRunningLabel()
        {
            runningLabel.Text = lastRunning ? "●  Roblox is running" : "○  Roblox is closed";
            runningLabel.ForeColor = lastRunning ? Theme.Warn : Theme.Soft;
            statusBar.Invalidate(true);
        }

        // ---------- shared actions ----------

        public void ReloadPendingFromDisk()
        {
            Flags.Refresh();
            try { Pending.ReplaceAll(Flags.ReadCatalogValues()); }
            catch (Exception ex)
            {
                Pending.Clear();
                SetStatus("Could not read the current Roblox settings: " + ex.Message, StatusKind.Warn);
            }
        }

        public void Reload()
        {
            ReloadPendingFromDisk();
            RefreshAll();
            SetStatus(Flags.HasClient ? "Reloaded the current Roblox settings." : "Roblox desktop client not found.", Flags.HasClient ? StatusKind.Info : StatusKind.Warn);
        }

        public int PendingChangeCount()
        {
            try
            {
                FlagDiff diff = Flags.Diff(Pending.Snapshot());
                return diff.Changes.Count + diff.Removals.Count;
            }
            catch { return 0; }
        }

        public bool ApplyPending()
        {
            Flags.Refresh();
            if (!Flags.HasClient)
            {
                SetStatus("Install Roblox from roblox.com, then try again.", StatusKind.Warn);
                return false;
            }
            if (FlagStore.RobloxRunning())
            {
                SetStatus("Close Roblox first; settings are read when it starts.", StatusKind.Warn);
                return false;
            }
            FlagDiff diff;
            try { diff = Flags.Diff(Pending.Snapshot()); }
            catch (Exception ex)
            {
                SetStatus("The existing settings file couldn't be read (" + ex.Message + "). Use Restore original.", StatusKind.Error);
                return false;
            }
            if (diff.IsEmpty)
            {
                SetStatus("Nothing to change; Roblox already has these settings.", StatusKind.Info);
                return false;
            }
            StringBuilder preview = new StringBuilder();
            preview.AppendLine("Moonlight will write these allowlisted values:");
            preview.AppendLine();
            List<string> keys = new List<string>(diff.Changes.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys) preview.AppendLine("  " + key + " = " + diff.Changes[key]);
            foreach (string key in diff.Removals) preview.AppendLine("  " + key + "  ->  remove (Roblox default)");
            preview.AppendLine();
            preview.AppendLine("Other keys in your settings file are kept, and a restore");
            preview.AppendLine("point is saved before the first change.");
            if (AppPreferences.ConfirmBeforeApply && !Dialogs.Confirm(this, "Preview changes", preview.ToString(), "Apply changes", true)) return false;
            try { Flags.Apply(diff); }
            catch (Exception ex)
            {
                SetStatus("Could not apply settings: " + ex.Message, StatusKind.Error);
                return false;
            }
            int total = diff.Changes.Count + diff.Removals.Count;
            SetStatus("Saved " + total + " change" + (total == 1 ? "" : "s") + ". Restart Roblox to use them.", StatusKind.Ok);
            RefreshAll();
            return true;
        }

        public void RestoreOriginal()
        {
            Flags.Refresh();
            if (!Flags.HasClient) { SetStatus("Roblox desktop client not found.", StatusKind.Warn); return; }
            if (FlagStore.RobloxRunning()) { SetStatus("Close Roblox before restoring the backup.", StatusKind.Warn); return; }
            if (!Flags.HasBackup) { SetStatus("No Moonlight backup exists for this Roblox version yet.", StatusKind.Info); return; }
            if (!Dialogs.Confirm(this, "Restore original settings", "Replace the current ClientAppSettings.json with the\r\nbackup Moonlight saved before its first change?", "Restore", true)) return;
            try
            {
                Flags.Restore();
                ReloadPendingFromDisk();
                RefreshAll();
                SetStatus("Original settings restored. Roblox reads them on next launch.", StatusKind.Ok);
            }
            catch (Exception ex) { SetStatus("Could not restore the backup: " + ex.Message, StatusKind.Error); }
        }

        public void Launch(string id, string name, bool inApp)
        {
            Games.AddRecent(id, name);
            string url = inApp ? PlaceParser.AppUrl(id) : PlaceParser.PageUrl(id);
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                SetStatus(inApp ? "Asked the Roblox app to start place " + id + "." : "Opened the official experience page in your browser.", StatusKind.Ok);
                if (inApp && AppPreferences.CloseAfterLaunch) Close();
            }
            catch (Win32Exception)
            {
                if (inApp)
                {
                    SetStatus("The Roblox app isn't registered on this PC; opened the experience page instead.", StatusKind.Warn);
                    try { Process.Start(new ProcessStartInfo(PlaceParser.PageUrl(id)) { UseShellExecute = true }); } catch { }
                }
                else SetStatus("Couldn't open your browser.", StatusKind.Error);
            }
            catch (Exception ex) { SetStatus("Couldn't open that link: " + ex.Message, StatusKind.Error); }
        }

        // ---------- clipboard, updates, account ----------

        private void OnWindowActivated()
        {
            if (!AppPreferences.ClipboardDetect || currentPage != 0) return;
            HomePage home = pages[0] as HomePage;
            if (home != null) home.TryFillFromClipboard();
        }

        private void CheckForUpdateQuietly()
        {
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; } catch { }
                    using (System.Net.WebClient client = new System.Net.WebClient())
                    {
                        string json = client.DownloadString(ControlCenterForm.ManifestUrl);
                        UpdateManifest manifest = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<UpdateManifest>(json);
                        Version latest;
                        if (manifest != null && Version.TryParse(manifest.Version, out latest) && latest > Assembly.GetExecutingAssembly().GetName().Version)
                            BeginInvoke(new MethodInvoker(delegate { SetStatus("Moonlight " + latest.ToString(3) + " is available. Open Settings > Setup check & updates.", StatusKind.Info); }));
                    }
                }
                catch (Exception ex) { Diagnostics.Write("Quiet update check failed: " + ex.Message); }
            });
        }

        // Refreshes the stored account session in the background so the Account page is ready.
        private void RestoreAccountAsync()
        {
            if (Account == null || String.IsNullOrEmpty(AppPreferences.OAuthClientId)) return;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (Account.AccessExpired && RobloxOAuth.Refresh(Account, AppPreferences.OAuthClientId)) TokenVault.Save(Account);
                    PublicProfile profile = PublicRoblox.Fetch(Account.UserId);
                    if (profile != null && profile.Avatar != null) BeginInvoke(new MethodInvoker(delegate { SetAccountAvatar(profile.Avatar); }));
                }
                catch (Exception ex) { Diagnostics.Write("Account refresh failed: " + ex.Message); }
            });
        }

        // Keeps the sidebar chip in step with the stored session.
        public void AccountChanged()
        {
            bool signedIn = Account != null && Account.IsSignedIn;
            accountChip.SignedIn = signedIn;
            accountChip.Name = signedIn ? (Account.DisplayName.Length > 0 ? Account.DisplayName : Account.UserName) : "";
            if (!signedIn) accountChip.Avatar = null;
            accountChip.Invalidate();
        }

        public void SetAccountAvatar(Bitmap image)
        {
            accountChip.Avatar = image;
        }

        // ---------- command palette ----------

        private List<PaletteCommand> BuildCommands()
        {
            List<PaletteCommand> list = new List<PaletteCommand>();
            string[] names = new string[] { "Home", "Library", "Graphics", "FastFlags", "Account", "Pulse", "Settings" };
            string[] hints = new string[] { "Launch a place", "Saved and recent places", "Quick graphics tuning", "Allowlisted FastFlag editor", "Connect your Roblox account", "Live Roblox session stats", "Appearance, effects, behavior" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                list.Add(new PaletteCommand("Go to", names[i], hints[i] + "  (Ctrl+" + (i + 1) + ")", delegate { Navigate(index); }));
            }
            list.Add(new PaletteCommand("Roblox", "Apply pending FastFlag changes", "Preview and write ClientAppSettings.json", delegate { ApplyPending(); }));
            list.Add(new PaletteCommand("Roblox", "Restore original settings", "Bring back the Moonlight backup", delegate { RestoreOriginal(); }));
            list.Add(new PaletteCommand("Roblox", "Reload settings from disk", "Discard unapplied edits", delegate { Reload(); }));
            list.Add(new PaletteCommand("Account", Account != null && Account.IsSignedIn ? "Open account page" : "Sign in with Roblox", "Official OAuth in your browser", delegate { Navigate(4); }));
            Extras.AddCommands(list, this);
            list.Add(new PaletteCommand("Account", "Open roblox.com profile", "In your browser", delegate { OpenExternal(Account != null && Account.IsSignedIn ? "https://www.roblox.com/users/" + Account.UserId + "/profile" : "https://www.roblox.com/home"); }));
            for (int i = 0; i < Theme.AccentCount; i++)
            {
                int index = i;
                list.Add(new PaletteCommand("Theme", "Accent: " + Theme.AccentNames[i], "Recolor the whole interface", delegate { AppPreferences.AccentIndex = index; AppPreferences.Save(); RefreshTheme(); }));
            }
            list.Add(new PaletteCommand("Effects", AppPreferences.AnimatedBackdrop ? "Turn animated backdrop off" : "Turn animated backdrop on", "Drifting aurora", delegate { AppPreferences.AnimatedBackdrop = !AppPreferences.AnimatedBackdrop; AppPreferences.Save(); RefreshTheme(); }));
            list.Add(new PaletteCommand("Effects", AppPreferences.ShootingStars ? "Turn shooting stars off" : "Turn shooting stars on", "Occasional meteors", delegate { AppPreferences.ShootingStars = !AppPreferences.ShootingStars; AppPreferences.Save(); }));
            list.Add(new PaletteCommand("Effects", AppPreferences.CursorGlow ? "Turn cursor spotlight off" : "Turn cursor spotlight on", "Glass lights up under the pointer", delegate { AppPreferences.CursorGlow = !AppPreferences.CursorGlow; AppPreferences.Save(); RefreshTheme(); }));
            list.Add(new PaletteCommand("Effects", AppPreferences.ReducedMotion ? "Turn reduce motion off" : "Turn reduce motion on", "Calmer interface", delegate { AppPreferences.ReducedMotion = !AppPreferences.ReducedMotion; AppPreferences.Save(); RefreshTheme(); }));
            list.Add(new PaletteCommand("Tools", "Setup check & updates", "Diagnostics and verified updates", delegate { using (ControlCenterForm center = new ControlCenterForm()) center.ShowDialog(this); }));
            list.Add(new PaletteCommand("Tools", "Open data folder", "Favorites, profiles, preferences", delegate { try { System.IO.Directory.CreateDirectory(DataPaths.Root); Process.Start(new ProcessStartInfo(DataPaths.Root) { UseShellExecute = true }); } catch (Exception ex) { SetStatus("Couldn't open the folder: " + ex.Message, StatusKind.Error); } }));
            foreach (GameEntry entry in Games.Favorites)
            {
                GameEntry e = entry;
                list.Add(new PaletteCommand("Favorite", "Play " + e.Name, "Place " + e.Id, delegate { Launch(e.Id, e.Name, AppPreferences.PlayInApp); }));
            }
            foreach (GameEntry entry in Games.Recent)
            {
                GameEntry e = entry;
                list.Add(new PaletteCommand("Recent", "Play " + e.Name, "Place " + e.Id, delegate { Launch(e.Id, e.Name, AppPreferences.PlayInApp); }));
            }
            list.Add(new PaletteCommand("App", "Quit Moonlight", "Close the window", delegate { Close(); }));
            return list;
        }

        public void OpenPalette()
        {
            PaletteCommand picked = null;
            using (CommandPalette palette = new CommandPalette(BuildCommands()))
            {
                if (palette.ShowDialog(this) == DialogResult.OK) picked = palette.Chosen;
            }
            if (picked != null)
            {
                try { picked.Run(); }
                catch (Exception ex) { Diagnostics.Write("Palette command failed: " + ex.Message); SetStatus("That command failed: " + ex.Message, StatusKind.Error); }
            }
        }

        public void OpenExternal(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || uri.Scheme != Uri.UriSchemeHttps) return;
            try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
            catch (Exception ex) { SetStatus("Couldn't open your browser: " + ex.Message, StatusKind.Error); }
        }
    }
}
