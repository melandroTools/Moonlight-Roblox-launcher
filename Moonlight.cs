// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight is an unofficial launcher utility. It opens Roblox's official website
// and only writes the officially allowlisted local client settings when requested.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Globalization;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

[assembly: AssemblyTitle("Moonlight")]
[assembly: AssemblyDescription("Unofficial Roblox experience launcher")]
[assembly: AssemblyCompany("Melandro")]
[assembly: AssemblyProduct("Moonlight")]
[assembly: AssemblyCopyright("Copyright © 2026 Melandro")]
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: AssemblyFileVersion("1.5.0.0")]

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
                if (!AppPreferences.ReducedMotion)
                {
                    using (MoonSplashForm splash = new MoonSplashForm()) splash.ShowDialog();
                }
                MoonForm form = new MoonForm();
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

    internal sealed class GameEntry
    {
        public string Id;
        public string Name;

        public GameEntry(string id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    internal sealed class MoonSplashForm : Form
    {
        private readonly Timer entrance;
        private readonly Panel progressFill;
        private readonly Panel progressTrack;
        private int elapsed;

        public MoonSplashForm()
        {
            Text = "Moonlight";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(600, 360);
            BackColor = Theme.Background;
            ShowInTaskbar = false;
            Opacity = 0.0;

            StarFieldPanel sky = new StarFieldPanel();
            sky.Dock = DockStyle.Fill;
            Controls.Add(sky);

            MoonHeroArt moon = new MoonHeroArt();
            moon.Location = new Point(225, 8);
            moon.Size = new Size(150, 116);
            sky.Controls.Add(moon);

            Label title = new Label();
            title.Text = "MOONLIGHT";
            title.Font = new Font("Segoe UI", 19F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Theme.Text;
            title.BackColor = Color.Transparent;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(80, 140);
            title.Size = new Size(440, 36);
            sky.Controls.Add(title);

            Label intro = new Label();
            intro.Text = "A little space for your next adventure.";
            intro.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            intro.ForeColor = Theme.Muted;
            intro.BackColor = Color.Transparent;
            intro.TextAlign = ContentAlignment.MiddleCenter;
            intro.Location = new Point(80, 181);
            intro.Size = new Size(440, 26);
            sky.Controls.Add(intro);

            progressTrack = new Panel();
            progressTrack.BackColor = Theme.CardAlt;
            progressTrack.Location = new Point(185, 246);
            progressTrack.Size = new Size(230, 4);
            sky.Controls.Add(progressTrack);

            progressFill = new Panel();
            progressFill.BackColor = Theme.Text;
            progressFill.Location = new Point(0, 0);
            progressFill.Size = new Size(1, 4);
            progressTrack.Controls.Add(progressFill);

            Label mark = new Label();
            mark.Text = "© 2026 MELANDRO";
            mark.Font = new Font("Segoe UI", 7F, FontStyle.Bold, GraphicsUnit.Point);
            mark.ForeColor = Theme.Soft;
            mark.BackColor = Color.Transparent;
            mark.TextAlign = ContentAlignment.MiddleCenter;
            mark.Location = new Point(190, 294);
            mark.Size = new Size(220, 20);
            sky.Controls.Add(mark);

            entrance = new Timer();
            entrance.Interval = 30;
            entrance.Tick += delegate
            {
                elapsed += entrance.Interval;
                if (Opacity < 0.98) Opacity = Math.Min(1.0, Opacity + 0.12);
                progressFill.Width = Math.Max(1, (int)(progressTrack.Width * Math.Min(1.0, elapsed / 650.0)));
                if (elapsed >= 650)
                {
                    entrance.Stop();
                    Close();
                }
            };
            Shown += delegate { entrance.Start(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) entrance.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class Theme
    {
        public static Color Background { get { return Color.FromArgb(4, 7, 12); } }
        public static Color Card { get { return Color.FromArgb(9, 14, 23); } }
        public static Color CardAlt { get { return Color.FromArgb(16, 25, 38); } }
        public static Color Text { get { return Color.FromArgb(244, 248, 255); } }
        public static Color Muted { get { return Color.FromArgb(179, 195, 216); } }
        public static Color Soft { get { return Color.FromArgb(118, 140, 168); } }
        public static Color Accent { get { return Color.FromArgb(221, 239, 255); } }
        public static Color AccentDeep { get { return Color.FromArgb(151, 201, 250); } }
        public static Color Border { get { return Color.FromArgb(35, 57, 82); } }
        public static Color MoonBlue { get { return Color.FromArgb(89, 153, 217); } }
        public static Color Mint { get { return Color.FromArgb(187, 236, 255); } }
        public static Color Input { get { return Color.FromArgb(5, 10, 18); } }
    }

    internal sealed class MoonForm : Form
    {
        private const int WM_NCHITTEST = 0x84;
        private const int HTCLIENT = 1;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

        private readonly string dataFolder;
        private readonly string favoritesFile;
        private readonly string recentFile;
        private readonly List<GameEntry> favorites = new List<GameEntry>();
        private readonly List<GameEntry> recent = new List<GameEntry>();

        private StarFieldPanel starField;
        private Panel titleBar;
        private Panel launchCard;
        private Panel libraryCard;
        private Panel experienceFrame;
        private TextBox experienceBox;
        private Label statusLabel;
        private Label themeButton;
        private FlowLayoutPanel favoritesList;
        private FlowLayoutPanel recentList;
        private Label favoriteCount;
        private Label clearRecentLabel;
        private Button launchButton;
        private Button copyButton;
        private Button graphicsButton;
        private Button saveButton;
        private Button signInButton;
        private Button toolsButton;
        private readonly List<Label> labels = new List<Label>();
        private readonly List<Panel> cards = new List<Panel>();
        private Timer entranceTimer;
        private string validPlaceId = "";

        public MoonForm()
        {
            dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoonlightLauncher");
            favoritesFile = Path.Combine(dataFolder, "favorites.dat");
            recentFile = Path.Combine(dataFolder, "recent.dat");

            Text = "Moonlight";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(900, 700);
            Size = new Size(1040, 760);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            ShowInTaskbar = true;

            LoadSavedItems();
            BuildWindow();
            RenderLists();
            AppPreferences.ApplyTextScale(this);
            SetTheme();

            Opacity = AppPreferences.ReducedMotion ? 1.0 : 0.0;
            entranceTimer = new Timer();
            entranceTimer.Interval = 18;
            entranceTimer.Tick += delegate
            {
                if (Opacity < 0.98) Opacity += 0.075;
                else
                {
                    Opacity = 1.0;
                    entranceTimer.Stop();
                }
            };
            Shown += delegate
            {
                if (!AppPreferences.ReducedMotion) entranceTimer.Start();
                else Opacity = 1.0;
                if (!AppPreferences.FirstRunCheckShown)
                {
                    AppPreferences.FirstRunCheckShown = true;
                    AppPreferences.Save();
                    using (ControlCenterForm controlCenter = new ControlCenterForm()) controlCenter.ShowDialog(this);
                }
            };
        }

        private void BuildWindow()
        {
            starField = new StarFieldPanel();
            starField.Dock = DockStyle.Fill;
            Controls.Add(starField);

            TableLayoutPanel page = new TableLayoutPanel();
            page.Dock = DockStyle.Fill;
            page.BackColor = Color.Transparent;
            page.Padding = new Padding(26, 83, 26, 15);
            page.ColumnCount = 1;
            page.RowCount = 3;
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 126F));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

            Panel intro = BuildIntro();
            page.Controls.Add(intro, 0, 0);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.BackColor = Color.Transparent;
            grid.ColumnCount = 2;
            grid.RowCount = 1;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 59F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 41F));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            launchCard = new Panel();
            launchCard.Dock = DockStyle.Fill;
            launchCard.Margin = new Padding(0, 0, 9, 0);
            launchCard.Paint += PaintCardBorder;
            cards.Add(launchCard);
            BuildLaunchCard();
            grid.Controls.Add(launchCard, 0, 0);

            libraryCard = new Panel();
            libraryCard.Dock = DockStyle.Fill;
            libraryCard.Margin = new Padding(9, 0, 0, 0);
            libraryCard.Paint += PaintCardBorder;
            cards.Add(libraryCard);
            BuildLibraryCard();
            grid.Controls.Add(libraryCard, 1, 0);

            page.Controls.Add(grid, 0, 1);
            page.Controls.Add(BuildPrivacyNote(), 0, 2);
            Controls.Add(page);
            page.BringToFront();

            titleBar = BuildTitleBar();
            Controls.Add(titleBar);
            titleBar.BringToFront();
            PerformLayout();
        }

        private Panel BuildTitleBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 68;
            bar.BackColor = Color.FromArgb(9, 12, 17);
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };
            bar.MouseDown += DragWindow;

            MoonLogo logo = new MoonLogo();
            logo.Location = new Point(22, 13);
            logo.Size = new Size(46, 46);
            bar.Controls.Add(logo);

            Label brand = MakeLabel("MOONLIGHT", 12F, FontStyle.Bold, Theme.Text);
            brand.Location = new Point(80, 15);
            brand.Size = new Size(190, 23);
            brand.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
            brand.MouseDown += DragWindow;
            bar.Controls.Add(brand);

            Label sub = MakeLabel("Launch · tune · play", 8F, FontStyle.Regular, Theme.Soft);
            sub.Location = new Point(81, 39);
            sub.Size = new Size(220, 17);
            sub.MouseDown += DragWindow;
            bar.Controls.Add(sub);

            FounderBadge founderBadge = new FounderBadge();
            founderBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            founderBadge.Size = new Size(162, 48);
            founderBadge.Location = new Point(Width - 521, 10);
            founderBadge.MouseDown += DragWindow;
            bar.Controls.Add(founderBadge);

            themeButton = MakeLabel("☾", 15F, FontStyle.Regular, Theme.Accent);
            themeButton.TextAlign = ContentAlignment.MiddleCenter;
            themeButton.Cursor = Cursors.Default;
            themeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            themeButton.Size = new Size(38, 34);
            themeButton.Location = new Point(Width - 350, 19);
            bar.Controls.Add(themeButton);

            toolsButton = CreateButton("⚙", ButtonKind.Quiet);
            toolsButton.AccessibleName = "Setup, preferences, and updates";
            toolsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            toolsButton.Size = new Size(38, 34);
            toolsButton.Location = new Point(Width - 301, 19);
            toolsButton.Click += delegate { OpenControlCenter(); };
            bar.Controls.Add(toolsButton);

            signInButton = CreateButton("Sign in on Roblox", ButtonKind.Secondary);
            signInButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            signInButton.Size = new Size(142, 36);
            signInButton.Location = new Point(Width - 252, 18);
            signInButton.Click += delegate { OpenOfficialLogin(); };
            bar.Controls.Add(signInButton);

            Button minimize = CreateWindowButton("—", false);
            minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            minimize.Size = new Size(37, 34);
            minimize.Location = new Point(Width - 96, 19);
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            bar.Controls.Add(minimize);

            Button close = CreateWindowButton("×", true);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Size = new Size(37, 34);
            close.Location = new Point(Width - 51, 19);
            close.Click += delegate { Close(); };
            bar.Controls.Add(close);

            bar.Resize += delegate
            {
                founderBadge.Left = bar.ClientSize.Width - 521;
                themeButton.Left = bar.ClientSize.Width - 350;
                toolsButton.Left = bar.ClientSize.Width - 301;
                signInButton.Left = bar.ClientSize.Width - 252;
                minimize.Left = bar.ClientSize.Width - 96;
                close.Left = bar.ClientSize.Width - 51;
            };
            return bar;
        }

        private Panel BuildIntro()
        {
            Panel intro = new Panel();
            intro.Dock = DockStyle.Fill;
            intro.BackColor = Color.Transparent;

            Label title = MakeLabel("Find your next world.", 29F, FontStyle.Bold, Theme.Text);
            title.Location = new Point(-2, 8);
            title.Size = new Size(650, 51);
            title.Font = new Font("Segoe UI", 29F, FontStyle.Bold, GraphicsUnit.Point);
            intro.Controls.Add(title);

            Label desc = MakeLabel("A faster path from place link to play.", 10F, FontStyle.Regular, Theme.Muted);
            desc.Location = new Point(1, 65);
            desc.Size = new Size(650, 28);
            intro.Controls.Add(desc);

            MoonHeroArt artwork = new MoonHeroArt();
            artwork.Size = new Size(150, 116);
            artwork.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            artwork.Location = new Point(Math.Max(0, intro.ClientSize.Width - artwork.Width - 5), 0);
            intro.Controls.Add(artwork);
            intro.Resize += delegate { artwork.Left = Math.Max(0, intro.ClientSize.Width - artwork.Width - 5); };
            return intro;
        }

        private void BuildLaunchCard()
        {
            Label kicker = MakeLabel("Quick launch", 8.5F, FontStyle.Bold, Theme.AccentDeep);
            kicker.Location = new Point(22, 18);
            kicker.Size = new Size(220, 17);
            launchCard.Controls.Add(kicker);

            Label heading = MakeLabel("Launch an experience", 20F, FontStyle.Bold, Theme.Text);
            heading.Location = new Point(22, 38);
            heading.Size = new Size(380, 32);
            launchCard.Controls.Add(heading);

            Label help = MakeLabel("Use a place ID or a link from roblox.com/games.", 9F, FontStyle.Regular, Theme.Muted);
            help.Location = new Point(23, 75);
            help.Size = new Size(520, 25);
            launchCard.Controls.Add(help);

            Label inputLabel = MakeLabel("Experience link or place ID", 8.5F, FontStyle.Bold, Theme.Muted);
            inputLabel.Location = new Point(23, 119);
            inputLabel.Size = new Size(290, 18);
            launchCard.Controls.Add(inputLabel);

            experienceFrame = new Panel();
            experienceFrame.Location = new Point(22, 142);
            experienceFrame.Size = new Size(420, 42);
            experienceFrame.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            experienceFrame.BackColor = Theme.Input;
            experienceFrame.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color border = experienceBox != null && experienceBox.Focused ? Theme.MoonBlue : Theme.Border;
                using (Pen pen = new Pen(border, experienceBox != null && experienceBox.Focused ? 1.6F : 1F))
                using (GraphicsPath path = RoundedRectangle(new Rectangle(0, 0, Math.Max(1, experienceFrame.Width - 1), Math.Max(1, experienceFrame.Height - 1)), 10))
                    e.Graphics.DrawPath(pen, path);
            };

            experienceBox = new TextBox();
            experienceBox.Location = new Point(14, 10);
            experienceBox.Size = new Size(390, 23);
            experienceBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            experienceBox.BackColor = Theme.Input;
            experienceBox.ForeColor = Theme.Text;
            experienceBox.BorderStyle = BorderStyle.None;
            experienceBox.AccessibleName = "Experience link or place ID";
            experienceBox.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
            experienceBox.TextChanged += ExperienceTextChanged;
            experienceBox.GotFocus += delegate { experienceFrame.Invalidate(); };
            experienceBox.LostFocus += delegate { experienceFrame.Invalidate(); };
            experienceFrame.Controls.Add(experienceBox);
            experienceFrame.Resize += delegate { experienceBox.Width = Math.Max(120, experienceFrame.ClientSize.Width - 28); };
            launchCard.Controls.Add(experienceFrame);

            Label privacy = MakeLabel("No Roblox password, cookie, or token is requested or stored by Moonlight.", 7.4F, FontStyle.Regular, Theme.Soft);
            privacy.Location = new Point(23, 188);
            privacy.Size = new Size(550, 24);
            launchCard.Controls.Add(privacy);

            launchButton = CreateButton("Open on Roblox   ↗", ButtonKind.Primary);
            launchButton.Location = new Point(22, 220);
            launchButton.Size = new Size(190, 42);
            launchButton.Enabled = false;
            launchButton.Click += delegate { if (validPlaceId.Length > 0) LaunchExperience(validPlaceId, "Experience " + validPlaceId); };
            launchCard.Controls.Add(launchButton);

            copyButton = CreateButton("Copy official link", ButtonKind.Secondary);
            copyButton.Location = new Point(221, 220);
            copyButton.Size = new Size(146, 42);
            copyButton.Enabled = false;
            copyButton.Click += delegate { if (validPlaceId.Length > 0) CopyExperienceLink(validPlaceId); };
            launchCard.Controls.Add(copyButton);

            graphicsButton = CreateButton("Graphics settings", ButtonKind.Secondary);
            graphicsButton.Location = new Point(376, 220);
            graphicsButton.Size = new Size(150, 42);
            graphicsButton.Click += delegate
            {
                using (GraphicsForm graphics = new GraphicsForm()) graphics.ShowDialog(this);
            };
            launchCard.Controls.Add(graphicsButton);

            statusLabel = MakeLabel("Paste an ID or experience link to get started.", 8F, FontStyle.Regular, Theme.Muted);
            statusLabel.Location = new Point(23, 271);
            statusLabel.Size = new Size(550, 36);
            launchCard.Controls.Add(statusLabel);

            Panel divider = new Panel();
            divider.BackColor = Theme.Border;
            divider.Location = new Point(22, 318);
            divider.Size = new Size(500, 1);
            divider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            launchCard.Controls.Add(divider);

            Label saveHeading = MakeLabel("Keep a shortcut", 11F, FontStyle.Bold, Theme.Text);
            saveHeading.Location = new Point(23, 334);
            saveHeading.Size = new Size(240, 21);
            launchCard.Controls.Add(saveHeading);

            Label saveDesc = MakeLabel("Favorites and recent IDs are stored on this PC only.", 7.5F, FontStyle.Regular, Theme.Soft);
            saveDesc.Location = new Point(23, 359);
            saveDesc.Size = new Size(380, 22);
            launchCard.Controls.Add(saveDesc);

            saveButton = CreateButton("☆  Save favorite", ButtonKind.Secondary);
            saveButton.Location = new Point(22, 391);
            saveButton.Size = new Size(163, 37);
            saveButton.Enabled = false;
            saveButton.Click += delegate { SaveCurrentFavorite(); };
            launchCard.Controls.Add(saveButton);

            launchCard.Resize += delegate { LayoutLaunchControls(); };
        }

        private void LayoutLaunchControls()
        {
            if (launchCard == null) return;
            int width = launchCard.ClientSize.Width;
            int inner = Math.Max(220, width - 46);
            foreach (Control control in launchCard.Controls)
            {
                if (control == experienceFrame) control.Width = inner;
                else if (control.Text.StartsWith("No Roblox password")) control.Width = inner;
                else if (control == statusLabel) control.Width = inner;
                else if (control is Panel && control.Height == 1) control.Width = inner;
            }

            if (width < 540)
            {
                int half = Math.Max(100, (inner - 8) / 2);
                launchButton.Location = new Point(22, 220);
                launchButton.Size = new Size(inner, 40);
                copyButton.Location = new Point(22, 269);
                copyButton.Size = new Size(half, 38);
                graphicsButton.Location = new Point(30 + half, 269);
                graphicsButton.Size = new Size(half, 38);
                statusLabel.Location = new Point(23, 316);
                foreach (Control control in launchCard.Controls) if (control is Panel && control.Height == 1) control.Top = 359;
                foreach (Control control in launchCard.Controls)
                {
                    if (control.Text == "Keep a shortcut") control.Top = 374;
                    else if (control.Text.StartsWith("Favorites and recent")) control.Top = 399;
                    else if (control == saveButton) control.Top = 429;
                }
            }
            else
            {
                launchButton.Location = new Point(22, 220);
                launchButton.Size = new Size(190, 42);
                copyButton.Location = new Point(221, 220);
                copyButton.Size = new Size(146, 42);
                graphicsButton.Location = new Point(376, 220);
                graphicsButton.Size = new Size(150, 42);
                statusLabel.Location = new Point(23, 271);
                foreach (Control control in launchCard.Controls) if (control is Panel && control.Height == 1) control.Top = 318;
                foreach (Control control in launchCard.Controls)
                {
                    if (control.Text == "Keep a shortcut") control.Top = 334;
                    else if (control.Text.StartsWith("Favorites and recent")) control.Top = 359;
                    else if (control == saveButton) control.Top = 391;
                }
            }
        }

        private void BuildLibraryCard()
        {
            Label kicker = MakeLabel("On this device", 8.5F, FontStyle.Bold, Theme.AccentDeep);
            kicker.Location = new Point(20, 18);
            kicker.Size = new Size(200, 17);
            libraryCard.Controls.Add(kicker);

            Label heading = MakeLabel("Saved games", 19F, FontStyle.Bold, Theme.Text);
            heading.Location = new Point(20, 38);
            heading.Size = new Size(220, 32);
            libraryCard.Controls.Add(heading);

            favoriteCount = MakeLabel("0", 8F, FontStyle.Bold, Theme.Accent);
            favoriteCount.TextAlign = ContentAlignment.MiddleCenter;
            favoriteCount.BackColor = Theme.CardAlt;
            favoriteCount.Location = new Point(220, 42);
            favoriteCount.Size = new Size(28, 25);
            libraryCard.Controls.Add(favoriteCount);

            Label favHeading = MakeLabel("Favorites", 8F, FontStyle.Bold, Theme.Muted);
            favHeading.Location = new Point(21, 82);
            favHeading.Size = new Size(160, 17);
            libraryCard.Controls.Add(favHeading);

            favoritesList = CreateListPanel();
            favoritesList.Location = new Point(19, 103);
            favoritesList.Size = new Size(300, 130);
            favoritesList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            libraryCard.Controls.Add(favoritesList);

            Panel divider = new Panel();
            divider.BackColor = Theme.Border;
            divider.Location = new Point(20, 243);
            divider.Size = new Size(300, 1);
            divider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            libraryCard.Controls.Add(divider);

            Label recentHeading = MakeLabel("Recently opened", 8F, FontStyle.Bold, Theme.Muted);
            recentHeading.Location = new Point(21, 258);
            recentHeading.Size = new Size(175, 17);
            libraryCard.Controls.Add(recentHeading);

            clearRecentLabel = MakeLabel("Clear", 7.5F, FontStyle.Bold, Theme.Accent);
            clearRecentLabel.TextAlign = ContentAlignment.MiddleRight;
            clearRecentLabel.Cursor = Cursors.Hand;
            clearRecentLabel.Location = new Point(240, 256);
            clearRecentLabel.Size = new Size(66, 20);
            clearRecentLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            clearRecentLabel.Click += delegate { ClearRecent(); };
            libraryCard.Controls.Add(clearRecentLabel);

            recentList = CreateListPanel();
            recentList.Location = new Point(19, 280);
            recentList.Size = new Size(300, 130);
            recentList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            libraryCard.Controls.Add(recentList);

            libraryCard.Resize += delegate { LayoutLibraryControls(); };
        }

        private FlowLayoutPanel CreateListPanel()
        {
            FlowLayoutPanel panel = new FlowLayoutPanel();
            panel.FlowDirection = FlowDirection.TopDown;
            panel.WrapContents = false;
            panel.AutoScroll = true;
            panel.BackColor = Theme.Card;
            panel.Padding = new Padding(0);
            panel.Margin = new Padding(0);
            panel.Resize += delegate
            {
                foreach (Control row in panel.Controls) row.Width = Math.Max(180, panel.ClientSize.Width - 23);
            };
            return panel;
        }

        private void LayoutLibraryControls()
        {
            if (libraryCard == null) return;
            int width = Math.Max(220, libraryCard.ClientSize.Width - 40);
            if (favoriteCount != null) favoriteCount.Left = width - 8;
            foreach (Control control in libraryCard.Controls)
            {
                if (control == favoritesList) control.Width = width;
                else if (control == recentList) { control.Width = width; control.Height = Math.Max(95, libraryCard.ClientSize.Height - 310); }
                else if (control is Panel && control.Height == 1) control.Width = width;
                else if (control == clearRecentLabel) control.Left = width - 45;
            }
            if (favoritesList != null) foreach (Control row in favoritesList.Controls) row.Width = Math.Max(180, favoritesList.ClientSize.Width - 23);
            if (recentList != null) foreach (Control row in recentList.Controls) row.Width = Math.Max(180, recentList.ClientSize.Width - 23);
        }

        private Panel BuildPrivacyNote()
        {
            Panel note = new Panel();
            note.Dock = DockStyle.Fill;
            note.BackColor = Color.Transparent;
            Label noteText = MakeLabel("Sign in at roblox.com. Moonlight does not read your password, cookies, or tokens.", 7.8F, FontStyle.Regular, Theme.Muted);
            noteText.Dock = DockStyle.Fill;
            noteText.Padding = new Padding(0, 0, 150, 0);
            noteText.TextAlign = ContentAlignment.MiddleLeft;
            note.Controls.Add(noteText);

            Label watermark = MakeLabel("© 2026 MELANDRO", 7F, FontStyle.Bold, Theme.Soft);
            watermark.TextAlign = ContentAlignment.MiddleRight;
            watermark.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            watermark.Size = new Size(135, 40);
            watermark.Location = new Point(Width - 190, 4);
            note.Controls.Add(watermark);
            note.Resize += delegate { watermark.Left = note.ClientSize.Width - watermark.Width; };
            return note;
        }

        private void PaintCardBorder(object sender, PaintEventArgs e)
        {
            Panel panel = (Panel)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Theme.Border))
            using (GraphicsPath path = RoundedRectangle(new Rectangle(0, 0, Math.Max(1, panel.Width - 1), Math.Max(1, panel.Height - 1)), 17))
            {
                e.Graphics.DrawPath(pen, path);
            }
                using (LinearGradientBrush highlight = new LinearGradientBrush(new Rectangle(20, 1, Math.Max(1, panel.Width - 40), 2), Color.FromArgb(90, Theme.AccentDeep), Color.FromArgb(0, Theme.AccentDeep), 0F))
                    e.Graphics.FillRectangle(highlight, 20, 1, Math.Max(1, panel.Width - 40), 2);
        }

        internal static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoEllipsis = true;
            labels.Add(label);
            return label;
        }

        private Button CreateButton(string text, ButtonKind kind)
        {
            MoonButton button = new MoonButton(text, kind);
            button.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point);
            button.Cursor = Cursors.Hand;
            return button;
        }

        private Button CreateWindowButton(string text, bool close)
        {
            Button button = new Button();
            button.Text = text;
            button.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.Transparent;
            button.ForeColor = Theme.Muted;
            button.Cursor = Cursors.Hand;
            button.MouseEnter += delegate { button.BackColor = close ? Color.FromArgb(170, 57, 73) : Theme.CardAlt; button.ForeColor = Theme.Text; };
            button.MouseLeave += delegate { button.BackColor = Color.Transparent; button.ForeColor = Theme.Muted; };
            return button;
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg != WM_NCHITTEST || WindowState == FormWindowState.Maximized) return;

            Point point = PointToClient(new Point((int)message.LParam & 0xffff, ((int)message.LParam >> 16) & 0xffff));
            int border = 7;
            bool left = point.X <= border;
            bool right = point.X >= ClientSize.Width - border;
            bool top = point.Y <= border;
            bool bottom = point.Y >= ClientSize.Height - border;
            if (top && left) message.Result = new IntPtr(HTTOPLEFT);
            else if (top && right) message.Result = new IntPtr(HTTOPRIGHT);
            else if (bottom && left) message.Result = new IntPtr(HTBOTTOMLEFT);
            else if (bottom && right) message.Result = new IntPtr(HTBOTTOMRIGHT);
            else if (left) message.Result = new IntPtr(HTLEFT);
            else if (right) message.Result = new IntPtr(HTRIGHT);
            else if (top) message.Result = new IntPtr(HTTOP);
            else if (bottom) message.Result = new IntPtr(HTBOTTOM);
            else message.Result = new IntPtr(HTCLIENT);
        }

        private void ExperienceTextChanged(object sender, EventArgs e)
        {
            string id;
            string error;
            if (TryParseExperience(experienceBox.Text, out id, out error))
            {
                validPlaceId = id;
                launchButton.Enabled = true;
                copyButton.Enabled = true;
                saveButton.Enabled = true;
                statusLabel.ForeColor = Theme.Mint;
                statusLabel.Text = "Ready to open experience " + id + " on Roblox's official website.";
            }
            else
            {
                validPlaceId = "";
                launchButton.Enabled = false;
                copyButton.Enabled = false;
                saveButton.Enabled = false;
                statusLabel.ForeColor = Theme.Muted;
                statusLabel.Text = experienceBox.Text.Trim().Length == 0 ? "Paste an ID or experience link to get started." : "Enter a numeric place ID or a direct roblox.com/games link.";
            }
        }

        private static bool TryParseExperience(string value, out string id, out string error)
        {
            id = "";
            error = "";
            string input = (value ?? "").Trim();
            if (Regex.IsMatch(input, "^\\d{1,20}$")) { id = input; return true; }

            Uri uri;
            if (!Uri.TryCreate(input, UriKind.Absolute, out uri))
            {
                error = "Enter a numeric place ID or a full Roblox experience link.";
                return false;
            }
            string host = uri.Host.ToLowerInvariant();
            if (host != "roblox.com" && host != "www.roblox.com" && host != "m.roblox.com")
            {
                error = "Use roblox.com or enter the place ID.";
                return false;
            }
            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            {
                error = "Use a standard Roblox website link.";
                return false;
            }
            Match match = Regex.Match(uri.AbsolutePath, "^/games/(\\d{1,20})(?:/|$)", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                error = "That link does not contain a Roblox experience place ID.";
                return false;
            }
            id = match.Groups[1].Value;
            return true;
        }

        private string ExperienceUrl(string id)
        {
            return "https://www.roblox.com/games/" + Uri.EscapeDataString(id);
        }

        private void LaunchExperience(string id, string name)
        {
            AddRecent(id, name);
            try
            {
                Process.Start(new ProcessStartInfo(ExperienceUrl(id)) { UseShellExecute = true });
                statusLabel.ForeColor = Theme.Mint;
                statusLabel.Text = "Opening Roblox's official experience page in your browser.";
            }
            catch (Exception ex)
            {
                statusLabel.ForeColor = Color.FromArgb(226, 121, 140);
                statusLabel.Text = "Couldn't open your browser: " + ex.Message;
            }
        }

        private void OpenOfficialLogin()
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://www.roblox.com/login") { UseShellExecute = true });
                statusLabel.ForeColor = Theme.Mint;
                statusLabel.Text = "Sign-in opened on roblox.com. Moonlight never sees your password or session.";
            }
            catch (Exception ex)
            {
                statusLabel.ForeColor = Color.FromArgb(226, 121, 140);
                statusLabel.Text = "Couldn't open your browser: " + ex.Message;
            }
        }

        private void OpenControlCenter()
        {
            using (ControlCenterForm controlCenter = new ControlCenterForm()) controlCenter.ShowDialog(this);
        }

        private void CopyExperienceLink(string id)
        {
            try
            {
                Clipboard.SetText(ExperienceUrl(id));
                statusLabel.ForeColor = Theme.Mint;
                statusLabel.Text = "Official Roblox experience link copied.";
            }
            catch
            {
                statusLabel.ForeColor = Color.FromArgb(226, 121, 140);
                statusLabel.Text = "Windows couldn't access the clipboard. Try again.";
            }
        }

        private void SaveCurrentFavorite()
        {
            if (validPlaceId.Length == 0) return;
            foreach (GameEntry item in favorites)
            {
                if (item.Id == validPlaceId)
                {
                    statusLabel.Text = "That experience is already saved in Favorites.";
                    return;
                }
            }

            string name = PromptForName("Experience " + validPlaceId);
            if (name == null) return;
            if (name.Trim().Length == 0) name = "Experience " + validPlaceId;
            favorites.Insert(0, new GameEntry(validPlaceId, name.Trim()));
            if (favorites.Count > 40) favorites.RemoveAt(favorites.Count - 1);
            SaveItems(favoritesFile, favorites);
            RenderLists();
            statusLabel.ForeColor = Theme.Mint;
            statusLabel.Text = "Favorite saved locally on this PC.";
        }

        private string PromptForName(string initial)
        {
            using (Form prompt = new Form())
            using (TextBox box = new TextBox())
            using (Label label = new Label())
            using (Panel titleBar = new Panel())
            using (MoonLogo logo = new MoonLogo())
            using (Label title = new Label())
            using (Button save = new MoonButton("Save favorite", ButtonKind.Primary))
            using (Button cancel = new MoonButton("Cancel", ButtonKind.Secondary))
            {
                prompt.Text = "Moonlight · Save favorite";
                prompt.FormBorderStyle = FormBorderStyle.None;
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.ClientSize = new Size(440, 220);
                prompt.MinimizeBox = false;
                prompt.MaximizeBox = false;
                prompt.BackColor = Theme.Card;
                prompt.ForeColor = Theme.Text;
                prompt.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
                prompt.Paint += delegate(object sender, PaintEventArgs e)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Pen edge = new Pen(Theme.Border))
                    using (GraphicsPath outline = RoundedRectangle(new Rectangle(0, 0, prompt.Width - 1, prompt.Height - 1), 16))
                        e.Graphics.DrawPath(edge, outline);
                };

                titleBar.BackColor = Color.FromArgb(8, 11, 16);
                titleBar.Location = new Point(1, 1);
                titleBar.Size = new Size(438, 57);
                prompt.Controls.Add(titleBar);
                logo.Location = new Point(13, 7);
                logo.Size = new Size(42, 42);
                titleBar.Controls.Add(logo);
                title.Text = "SAVE A SHORTCUT";
                title.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
                title.ForeColor = Theme.Text;
                title.BackColor = Color.Transparent;
                title.Location = new Point(65, 18);
                title.Size = new Size(240, 23);
                titleBar.Controls.Add(title);

                label.Text = "Choose a name. This shortcut stays on this PC.";
                label.AutoSize = true;
                label.Location = new Point(22, 79);
                label.ForeColor = Theme.Text;
                label.BackColor = Color.Transparent;
                box.Location = new Point(22, 111);
                box.Size = new Size(396, 31);
                box.Text = initial;
                box.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
                box.BackColor = Theme.Input;
                box.ForeColor = Theme.Text;
                box.BorderStyle = BorderStyle.FixedSingle;
                box.AccessibleName = "Favorite shortcut name";
                save.DialogResult = DialogResult.OK;
                save.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
                save.Location = new Point(237, 164);
                save.Size = new Size(108, 38);
                cancel.DialogResult = DialogResult.Cancel;
                cancel.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
                cancel.Location = new Point(354, 164);
                cancel.Size = new Size(64, 38);
                prompt.Controls.Add(label);
                prompt.Controls.Add(box);
                prompt.Controls.Add(save);
                prompt.Controls.Add(cancel);
                prompt.AcceptButton = save;
                prompt.CancelButton = cancel;
                DialogResult result = prompt.ShowDialog(this);
                return result == DialogResult.OK ? box.Text : null;
            }
        }

        private void AddRecent(string id, string name)
        {
            recent.RemoveAll(delegate(GameEntry entry) { return entry.Id == id; });
            recent.Insert(0, new GameEntry(id, name));
            if (recent.Count > 8) recent.RemoveRange(8, recent.Count - 8);
            SaveItems(recentFile, recent);
            RenderLists();
        }

        private void ClearRecent()
        {
            if (recent.Count == 0) return;
            if (MessageBox.Show(this, "Clear the recently opened list on this PC?", "Moonlight", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            recent.Clear();
            SaveItems(recentFile, recent);
            RenderLists();
        }

        private void LoadSavedItems()
        {
            LoadItems(favoritesFile, favorites, 40);
            LoadItems(recentFile, recent, 8);
        }

        private static void LoadItems(string path, List<GameEntry> target, int maxCount)
        {
            if (!File.Exists(path)) return;
            try
            {
                string[] lines = File.ReadAllLines(path);
                foreach (string line in lines)
                {
                    string[] fields = line.Split('\t');
                    if (fields.Length != 2 || !Regex.IsMatch(fields[0], "^\\d{1,20}$")) continue;
                    string name;
                    try { name = Encoding.UTF8.GetString(Convert.FromBase64String(fields[1])); }
                    catch { name = "Experience " + fields[0]; }
                    target.Add(new GameEntry(fields[0], name));
                    if (target.Count >= maxCount) break;
                }
            }
            catch { }
        }

        private void SaveItems(string path, List<GameEntry> items)
        {
            try
            {
                Directory.CreateDirectory(dataFolder);
                List<string> lines = new List<string>();
                foreach (GameEntry item in items)
                {
                    string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(item.Name ?? ""));
                    lines.Add(item.Id + "\t" + encoded);
                }
                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
            }
            catch
            {
                statusLabel.ForeColor = Color.FromArgb(226, 121, 140);
                statusLabel.Text = "Moonlight could not save local shortcuts. Check Windows folder permissions.";
            }
        }

        private void RenderLists()
        {
            if (favoritesList == null || recentList == null) return;
            ForgetRowLabels(favoritesList);
            ForgetRowLabels(recentList);
            favoritesList.SuspendLayout();
            recentList.SuspendLayout();
            favoritesList.Controls.Clear();
            recentList.Controls.Clear();
            favoriteCount.Text = favorites.Count.ToString();
            clearRecentLabel.Visible = recent.Count > 0;

            if (favorites.Count == 0) favoritesList.Controls.Add(CreateEmptyRow("No favorites yet", "Save a place from the launch card."));
            else foreach (GameEntry item in favorites) favoritesList.Controls.Add(CreateGameRow(item, true));

            if (recent.Count == 0) recentList.Controls.Add(CreateEmptyRow("Nothing opened yet", "Your recent places will appear here."));
            else foreach (GameEntry item in recent) recentList.Controls.Add(CreateGameRow(item, false));

            LayoutLibraryControls();
            favoritesList.ResumeLayout();
            recentList.ResumeLayout();
        }

        private void ForgetRowLabels(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                Label label = child as Label;
                if (label != null) labels.Remove(label);
                if (child.HasChildren) ForgetRowLabels(child);
            }
        }

        private Control CreateEmptyRow(string heading, string detail)
        {
            Panel empty = new Panel();
            empty.BackColor = Theme.CardAlt;
            empty.Margin = new Padding(0, 0, 0, 7);
            empty.Size = new Size(Math.Max(180, favoritesList.ClientSize.Width - 23), 58);

            Label glyph = MakeLabel("✦", 15F, FontStyle.Bold, Theme.AccentDeep);
            glyph.TextAlign = ContentAlignment.MiddleCenter;
            glyph.Location = new Point(8, 9);
            glyph.Size = new Size(34, 38);
            empty.Controls.Add(glyph);

            Label title = MakeLabel(heading, 8.5F, FontStyle.Bold, Theme.Text);
            title.Location = new Point(50, 9);
            title.Size = new Size(Math.Max(130, empty.Width - 60), 18);
            title.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            empty.Controls.Add(title);

            Label caption = MakeLabel(detail, 7.5F, FontStyle.Regular, Theme.Soft);
            caption.Location = new Point(50, 30);
            caption.Size = new Size(Math.Max(130, empty.Width - 60), 17);
            caption.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            empty.Controls.Add(caption);
            empty.Resize += delegate
            {
                title.Width = Math.Max(130, empty.ClientSize.Width - 60);
                caption.Width = Math.Max(130, empty.ClientSize.Width - 60);
            };
            return empty;
        }

        private Control CreateGameRow(GameEntry item, bool isFavorite)
        {
            Panel row = new Panel();
            row.BackColor = Theme.CardAlt;
            row.Margin = new Padding(0, 0, 0, 7);
            row.Height = 56;
            row.Width = Math.Max(180, (isFavorite ? favoritesList : recentList).ClientSize.Width - 23);
            row.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = RoundedRectangle(new Rectangle(0, 0, Math.Max(1, row.Width - 1), Math.Max(1, row.Height - 1)), 10))
                using (Pen border = new Pen(Theme.Border)) e.Graphics.DrawPath(border, path);
                using (SolidBrush marker = new SolidBrush(Theme.AccentDeep)) e.Graphics.FillRectangle(marker, 1, 13, 2, row.Height - 26);
            };

            Label name = MakeLabel(item.Name, 8F, FontStyle.Bold, Theme.Text);
            name.Location = new Point(10, 8);
            name.Size = new Size(Math.Max(80, row.Width - (isFavorite ? 125 : 75)), 18);
            name.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            name.Text = item.Name;
            row.Controls.Add(name);

            Label id = MakeLabel("PLACE ID  " + item.Id, 6.5F, FontStyle.Regular, Theme.Soft);
            id.Location = new Point(10, 30);
            id.Size = new Size(140, 15);
            row.Controls.Add(id);

            Button open = CreateMiniButton("Open", ButtonKind.Secondary);
            open.Size = new Size(48, 28);
            open.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            open.Location = new Point(row.Width - (isFavorite ? 105 : 58), 14);
            open.Click += delegate { LaunchExperience(item.Id, item.Name); };
            row.Controls.Add(open);

            if (isFavorite)
            {
                Button remove = CreateMiniButton("×", ButtonKind.Quiet);
                remove.Size = new Size(30, 28);
                remove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                remove.Location = new Point(row.Width - 48, 14);
                remove.Click += delegate
                {
                    favorites.RemoveAll(delegate(GameEntry entry) { return entry.Id == item.Id; });
                    SaveItems(favoritesFile, favorites);
                    RenderLists();
                };
                row.Controls.Add(remove);
            }

            row.Resize += delegate
            {
                name.Width = Math.Max(80, row.Width - (isFavorite ? 125 : 75));
                open.Left = row.Width - (isFavorite ? 105 : 58);
                foreach (Control control in row.Controls)
                {
                    if (control is Button && control.Text == "×") control.Left = row.Width - 48;
                }
            };
            return row;
        }

        private Button CreateMiniButton(string text, ButtonKind kind)
        {
            Button button = new MoonButton(text, kind);
            button.Font = new Font("Segoe UI", 7F, FontStyle.Bold, GraphicsUnit.Point);
            button.Cursor = Cursors.Hand;
            return button;
        }

        private void SetTheme()
        {
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            if (starField != null) starField.Invalidate();
            if (titleBar != null) titleBar.BackColor = Color.FromArgb(8, 11, 16);
            foreach (Panel card in cards) { card.BackColor = Theme.Card; card.Invalidate(); }
            foreach (Label label in labels)
            {
                string text = label.Text ?? "";
                if (text.StartsWith("✦") || text == "Quick launch" || text == "On this device" || text == "Favorites" || text == "Recently opened") label.ForeColor = Theme.AccentDeep;
                else if (text.StartsWith("©")) label.ForeColor = Theme.Muted;
                else if (text.StartsWith("Launch · tune") || text.StartsWith("Your games, graphics") || text.StartsWith("A faster path") || text.StartsWith("No Roblox password") || text.StartsWith("Enter a place ID") || text.StartsWith("Favorites and recent") || text.StartsWith("Sign in only")) label.ForeColor = Theme.Soft;
                else if (text.StartsWith("Ready to open") || text.StartsWith("Official Roblox") || text.StartsWith("Favorite saved")) label.ForeColor = Theme.Mint;
                else if (text.StartsWith("Paste an ID") || text.StartsWith("Enter a numeric")) label.ForeColor = Theme.Muted;
                else label.ForeColor = Theme.Text;
                if (label.Parent == favoritesList || label.Parent == recentList) label.BackColor = Theme.CardAlt;
            }
            if (experienceBox != null) { experienceBox.BackColor = Theme.Input; experienceBox.ForeColor = Theme.Text; }
            if (experienceFrame != null) experienceFrame.Invalidate();
            if (favoritesList != null) favoritesList.BackColor = Theme.Card;
            if (recentList != null) recentList.BackColor = Theme.Card;
            if (themeButton != null) { themeButton.Text = "☾"; themeButton.ForeColor = Theme.AccentDeep; }
            foreach (Control control in Controls) RefreshButtonTheme(control);
            if (launchCard != null) { launchCard.Invalidate(); libraryCard.Invalidate(); }
            if (favoritesList != null) RenderLists();
        }

        private void RefreshButtonTheme(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                MoonButton button = child as MoonButton;
                if (button != null) button.Invalidate();
                if (child.HasChildren) RefreshButtonTheme(child);
            }
        }
    }

    internal sealed class MoonToggle : Control
    {
        private readonly Timer animation;
        private bool checkedValue;
        private float position;

        public event EventHandler CheckedChanged;

        public MoonToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.CheckButton;
            animation = new Timer();
            animation.Interval = 15;
            animation.Tick += delegate
            {
                float target = checkedValue ? 1F : 0F;
                position += (target - position) * 0.35F;
                if (Math.Abs(target - position) < 0.015F) { position = target; animation.Stop(); }
                Invalidate();
            };
        }

        public bool Checked
        {
            get { return checkedValue; }
            set
            {
                if (checkedValue == value) return;
                checkedValue = value;
                position = AppPreferences.ReducedMotion ? (checkedValue ? 1F : 0F) : position;
                if (AppPreferences.ReducedMotion) { animation.Stop(); Invalidate(); }
                else animation.Start();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(1, 4, Math.Max(50, Width - 3), Math.Max(23, Height - 9));
            Color off = Color.FromArgb(45, 69, 98);
            Color on = Theme.AccentDeep;
            Color trackColor = Blend(off, on, position);
            using (SolidBrush brush = new SolidBrush(trackColor))
            using (GraphicsPath path = MoonForm.RoundedRectangle(track, track.Height / 2)) g.FillPath(brush, path);
            int diameter = Math.Max(17, track.Height - 6);
            int left = track.Left + 3 + (int)((track.Width - diameter - 6) * position);
            Rectangle knob = new Rectangle(left, track.Top + 3, diameter, diameter);
            using (SolidBrush brush = new SolidBrush(checkedValue ? Theme.Background : Theme.Text)) g.FillEllipse(brush, knob);
            if (Focused && ShowFocusCues)
            {
                Rectangle focus = Rectangle.Inflate(track, -2, -2);
                ControlPaint.DrawFocusRectangle(g, focus);
            }
        }

        private static Color Blend(Color a, Color b, float amount)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * amount), (int)(a.G + (b.G - a.G) * amount), (int)(a.B + (b.B - a.B) * amount));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) animation.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class MoonLogo : Control
    {
        public MoonLogo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Theme.CardAlt;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = MoonForm.RoundedRectangle(bounds, 13))
            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Color.FromArgb(31, 49, 71), Color.FromArgb(7, 13, 22), 35F))
            {
                g.FillPath(background, path);
                using (Pen border = new Pen(Color.FromArgb(89, 132, 177))) g.DrawPath(border, path);
            }
            using (SolidBrush moon = new SolidBrush(Color.FromArgb(247, 247, 249)))
            using (SolidBrush cut = new SolidBrush(Theme.Card))
            {
                g.FillEllipse(moon, 12, 10, 25, 25);
                g.FillEllipse(cut, 20, 7, 23, 23);
            }
            using (SolidBrush star = new SolidBrush(Color.FromArgb(220, 220, 223)))
            {
                g.FillEllipse(star, 9, 31, 2, 2);
                g.FillEllipse(star, 37, 34, 2, 2);
                g.FillEllipse(star, 36, 10, 2, 2);
            }
        }
    }

    internal sealed class FlagModePicker : Control
    {
        private int selectedState;
        private readonly string[] captions = new string[] { "AUTO", "ON", "OFF" };

        public FlagModePicker()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleDescription = "Select Auto, On, or Off for this allowlisted setting.";
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public int SelectedState
        {
            get { return selectedState; }
            set
            {
                int normalized = Math.Max(0, Math.Min(2, value));
                if (selectedState == normalized) return;
                selectedState = normalized;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Width < 3) return;
            Focus();
            SelectedState = Math.Max(0, Math.Min(2, e.X * 3 / Width));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                SelectedState = (selectedState + (e.KeyCode == Keys.Right ? 1 : 2)) % 3;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, 1, Math.Max(1, Width - 1), Math.Max(1, Height - 2));
            using (GraphicsPath backgroundPath = MoonForm.RoundedRectangle(track, 8))
            using (SolidBrush background = new SolidBrush(Theme.Input))
            using (Pen border = new Pen(Theme.Border))
            {
                g.FillPath(background, backgroundPath);
                g.DrawPath(border, backgroundPath);
            }

            int segmentWidth = Math.Max(1, (track.Width - 6) / 3);
            Rectangle chosen = new Rectangle(track.X + 3 + selectedState * segmentWidth, track.Y + 3, segmentWidth - 1, Math.Max(1, track.Height - 6));
            Color selectedFill = selectedState == 1 ? Theme.AccentDeep : (selectedState == 2 ? Color.FromArgb(70, 89, 115) : Theme.CardAlt);
            Color selectedText = selectedState == 1 ? Theme.Background : Theme.Text;
            using (GraphicsPath selectedPath = MoonForm.RoundedRectangle(chosen, 6))
            using (SolidBrush fill = new SolidBrush(selectedFill)) g.FillPath(fill, selectedPath);

            for (int i = 0; i < captions.Length; i++)
            {
                Rectangle segment = new Rectangle(track.X + 3 + i * segmentWidth, track.Y, segmentWidth, track.Height);
                Color text = i == selectedState ? selectedText : Theme.Soft;
                TextRenderer.DrawText(g, captions[i], Font, segment, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(track, -2, -2));
        }
    }

    internal sealed class MoonHeroArt : Control
    {
        private readonly Timer animation;
        private float phase;

        public MoonHeroArt()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "Moon and stars";
            animation = new Timer();
            animation.Interval = 34;
            animation.Tick += delegate { phase += 0.028F; Invalidate(); };
            VisibleChanged += delegate
            {
                if (Visible && !AppPreferences.ReducedMotion) animation.Start();
                else animation.Stop();
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(1F, Math.Min(Width / 150F, Height / 116F));
            float cx = Width * 0.58F;
            float cy = Height * 0.48F;
            float breathe = 0.975F + 0.035F * (0.5F + 0.5F * (float)Math.Sin(phase));
            float r = 31F * scale * breathe;

            using (Pen orbit = new Pen(Color.FromArgb(45, 183, 205, 229), 1F))
            {
                g.DrawEllipse(orbit, cx - 49F * scale, cy - 21F * scale, 98F * scale, 42F * scale);
                g.DrawArc(orbit, cx - 44F * scale, cy - 38F * scale, 88F * scale, 77F * scale, 210F, 126F);
            }

            for (int i = 3; i >= 0; i--)
            {
                float halo = (r + (4 - i) * 8F * scale) * 2F;
                int alpha = 7 + i * 3 + (int)(2F * (0.5F + 0.5F * (float)Math.Sin(phase * 1.7F)));
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(alpha, 174, 203, 232)))
                    g.FillEllipse(glow, cx - halo / 2F, cy - halo / 2F, halo, halo);
            }

            RectangleF moon = new RectangleF(cx - r, cy - r, r * 2F, r * 2F);
            using (LinearGradientBrush surface = new LinearGradientBrush(moon, Color.FromArgb(248, 250, 253), Color.FromArgb(145, 166, 193), 42F))
                g.FillEllipse(surface, moon);

            using (SolidBrush crater = new SolidBrush(Color.FromArgb(50, 97, 115, 139)))
            {
                g.FillEllipse(crater, cx - 15F * scale, cy - 14F * scale, 8F * scale, 6F * scale);
                g.FillEllipse(crater, cx + 7F * scale, cy - 7F * scale, 11F * scale, 8F * scale);
                g.FillEllipse(crater, cx - 7F * scale, cy + 12F * scale, 6F * scale, 5F * scale);
            }

            using (Pen light = new Pen(Color.FromArgb(100, 246, 250, 255), 1F))
                g.DrawArc(light, cx - r + 2F, cy - r + 2F, r * 2F - 4F, r * 2F - 4F, 198F, 126F);

            using (SolidBrush star = new SolidBrush(Theme.Accent))
            {
                g.FillEllipse(star, 16F * scale, 26F * scale, 3F * scale, 3F * scale);
                g.FillEllipse(star, 35F * scale, 85F * scale, 2.3F * scale, 2.3F * scale);
                g.FillEllipse(star, 124F * scale, 37F * scale, 2.7F * scale, 2.7F * scale);
                g.FillEllipse(star, 115F * scale, 91F * scale, 2F * scale, 2F * scale);
            }

            float orbitAngle = phase * 0.56F;
            float orbitX = cx + (float)Math.Cos(orbitAngle) * 49F * scale;
            float orbitY = cy + (float)Math.Sin(orbitAngle) * 21F * scale;
            using (SolidBrush satellite = new SolidBrush(Color.FromArgb(235, 245, 250, 255)))
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(38, 185, 211, 240)))
            {
                g.FillEllipse(halo, orbitX - 4F * scale, orbitY - 4F * scale, 8F * scale, 8F * scale);
                g.FillEllipse(satellite, orbitX - 1.5F * scale, orbitY - 1.5F * scale, 3F * scale, 3F * scale);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) animation.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class FounderBadge : Control
    {
        private readonly Image portrait;
        private readonly Font labelFont;
        private readonly Font ownerFont;

        public FounderBadge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            AccessibleRole = AccessibleRole.Grouping;
            AccessibleName = "Moonlight project owner: Melandro";
            labelFont = new Font("Segoe UI", 6.5F, FontStyle.Bold, GraphicsUnit.Point);
            ownerFont = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            portrait = LoadPortrait();
        }

        private static Image LoadPortrait()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MoonlightLauncher.FounderAvatar.jpg"))
                {
                    if (stream == null) return null;
                    using (Bitmap source = new Bitmap(stream)) return new Bitmap(source);
                }
            }
            catch { return null; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (GraphicsPath outer = MoonForm.RoundedRectangle(bounds, 13))
            using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(22, 35, 49), Theme.Card, 90F))
            using (Pen edge = new Pen(Color.FromArgb(105, Theme.MoonBlue)))
            {
                g.FillPath(fill, outer);
                g.DrawPath(edge, outer);
            }

            Rectangle imageBounds = new Rectangle(5, 5, Math.Max(1, Height - 10), Math.Max(1, Height - 10));
            using (GraphicsPath imageClip = MoonForm.RoundedRectangle(imageBounds, 10))
            {
                GraphicsState state = g.Save();
                g.SetClip(imageClip);
                if (portrait != null)
                {
                    float scale = Math.Max((float)imageBounds.Width / portrait.Width, (float)imageBounds.Height / portrait.Height);
                    float drawWidth = portrait.Width * scale;
                    float drawHeight = portrait.Height * scale;
                    RectangleF target = new RectangleF(imageBounds.X + (imageBounds.Width - drawWidth) / 2F, imageBounds.Y + (imageBounds.Height - drawHeight) / 2F, drawWidth, drawHeight);
                    g.DrawImage(portrait, target);
                }
                else
                {
                    using (SolidBrush fallback = new SolidBrush(Theme.CardAlt)) g.FillRectangle(fallback, imageBounds);
                    TextRenderer.DrawText(g, "☾", ownerFont, imageBounds, Theme.AccentDeep, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                g.Restore(state);
                using (Pen imageEdge = new Pen(Color.FromArgb(165, Theme.AccentDeep))) g.DrawPath(imageEdge, imageClip);
            }

            Rectangle textBounds = new Rectangle(imageBounds.Right + 9, 8, Math.Max(20, Width - imageBounds.Right - 17), Height - 16);
            Rectangle eyebrow = new Rectangle(textBounds.X, textBounds.Y + 1, textBounds.Width, 12);
            Rectangle owner = new Rectangle(textBounds.X, textBounds.Y + 14, textBounds.Width, 19);
            TextRenderer.DrawText(g, "PROJECT OWNER", labelFont, eyebrow, Theme.AccentDeep, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "MELANDRO", ownerFont, owner, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (portrait != null) portrait.Dispose();
                labelFont.Dispose();
                ownerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal enum ButtonKind { Primary, Secondary, Quiet }

    internal sealed class MoonButton : Button
    {
        private readonly ButtonKind kind;
        private readonly Timer hoverTimer;
        private float hoverAmount;
        private bool hovering;

        public MoonButton(string text, ButtonKind buttonKind)
        {
            Text = text;
            kind = buttonKind;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            hoverTimer = new Timer();
            hoverTimer.Interval = 15;
            hoverTimer.Tick += delegate
            {
                hoverAmount += hovering ? 0.14F : -0.14F;
                if (hoverAmount >= 1F) { hoverAmount = 1F; hoverTimer.Stop(); }
                if (hoverAmount <= 0F) { hoverAmount = 0F; hoverTimer.Stop(); }
                Invalidate();
            };
            MouseEnter += delegate
            {
                hovering = true;
                if (AppPreferences.ReducedMotion) { hoverAmount = 0F; Invalidate(); }
                else hoverTimer.Start();
            };
            MouseLeave += delegate
            {
                hovering = false;
                if (AppPreferences.ReducedMotion) { hoverAmount = 0F; Invalidate(); }
                else hoverTimer.Start();
            };
            EnabledChanged += delegate { Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            Color top;
            Color bottom;
            Color text;
            if (kind == ButtonKind.Primary)
            {
                top = Color.FromArgb(248, 252, 255);
                bottom = Color.FromArgb(181, 216, 247);
                text = Color.FromArgb(6, 17, 29);
            }
            else if (kind == ButtonKind.Quiet)
            {
                top = Color.FromArgb(15, 24, 37);
                bottom = top;
                text = Theme.Muted;
            }
            else
            {
                top = Color.FromArgb(30, 47, 68);
                bottom = Color.FromArgb(15, 25, 39);
                text = Theme.Text;
            }
            if (hoverAmount > 0F)
            {
                Color glow = kind == ButtonKind.Primary ? Color.White : Theme.MoonBlue;
                top = Blend(top, glow, hoverAmount * 0.14F);
                bottom = Blend(bottom, glow, hoverAmount * 0.12F);
            }
            if (!Enabled)
            {
                top = Blend(Theme.CardAlt, Theme.Background, 0.24F);
                bottom = top;
                text = Theme.Muted;
            }
            using (GraphicsPath path = MoonForm.RoundedRectangle(rect, 10))
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, top, bottom, 90F))
            using (Pen border = new Pen(Theme.Border))
            {
                g.FillPath(brush, path);
                if (kind != ButtonKind.Primary) g.DrawPath(border, path);
            }
            TextRenderer.DrawText(g, Text, Font, rect, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues)
            {
                Rectangle focus = Rectangle.Inflate(rect, -5, -5);
                ControlPaint.DrawFocusRectangle(g, focus);
            }
        }

        private static Color Blend(Color a, Color b, float amount)
        {
            return Color.FromArgb((int)(a.A + (b.A - a.A) * amount), (int)(a.R + (b.R - a.R) * amount), (int)(a.G + (b.G - a.G) * amount), (int)(a.B + (b.B - a.B) * amount));
        }
    }

    internal sealed class StarFieldPanel : Panel
    {
        private sealed class Star
        {
            public float X;
            public float Y;
            public float Size;
            public float Phase;
            public float Speed;
        }

        private readonly List<Star> stars = new List<Star>();
        private readonly Random random = new Random(17);
        private readonly Timer animation;
        private float tick;

        public StarFieldPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            for (int i = 0; i < 48; i++)
            {
                stars.Add(new Star { X = (float)random.NextDouble(), Y = (float)random.NextDouble(), Size = 0.7F + (float)random.NextDouble() * 1.7F, Phase = (float)random.NextDouble() * 6.28F, Speed = 0.3F + (float)random.NextDouble() * 0.7F });
            }
            animation = new Timer();
            animation.Interval = 72;
            animation.Tick += delegate { tick += 0.052F; Invalidate(); };
            if (!AppPreferences.ReducedMotion) animation.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = ClientRectangle;
            if (rect.Width < 1 || rect.Height < 1) return;
            Color bg1 = Theme.Background;
            Color bg2 = Color.FromArgb(10, 18, 29);
            using (LinearGradientBrush bg = new LinearGradientBrush(rect, bg1, bg2, 35F)) g.FillRectangle(bg, rect);

            RectangleF glowRect = new RectangleF(Width * 0.62F, -Height * 0.55F, Width * 0.72F, Height * 1.2F);
            using (PathGradientBrush glow = new PathGradientBrush(CreateEllipsePoints(glowRect)))
            {
                glow.CenterColor = Color.FromArgb(42, 119, 174, 232);
                Color[] edgeColors = new Color[16];
                for (int i = 0; i < edgeColors.Length; i++) edgeColors[i] = Color.FromArgb(0, bg1);
                glow.SurroundColors = edgeColors;
                g.FillEllipse(glow, glowRect);
            }

            foreach (Star star in stars)
            {
                float alpha = 0.24F + 0.58F * (0.5F + 0.5F * (float)Math.Sin(tick * star.Speed + star.Phase));
                int a = (int)(alpha * 210);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(a, Theme.Accent)))
                    g.FillEllipse(brush, star.X * Width, star.Y * Height, star.Size, star.Size);
            }

            if (((int)(tick * 7)) % 97 < 4)
            {
                float x = (tick * 52F) % Math.Max(1, Width);
                using (Pen trail = new Pen(Color.FromArgb(145, Theme.AccentDeep), 1.2F))
                    g.DrawLine(trail, x, 40, x - 24, 54);
            }
        }

        private static PointF[] CreateEllipsePoints(RectangleF rect)
        {
            PointF[] points = new PointF[16];
            for (int i = 0; i < points.Length; i++)
            {
                double angle = i * Math.PI * 2 / points.Length;
                points[i] = new PointF(rect.X + rect.Width / 2F + (float)Math.Cos(angle) * rect.Width / 2F, rect.Y + rect.Height / 2F + (float)Math.Sin(angle) * rect.Height / 2F);
            }
            return points;
        }
    }

    internal sealed class GraphicsForm : Form
    {
        private const int WM_NCHITTEST = 0x84;
        private const int HTCLIENT = 1;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

        private sealed class FlagDefinition
        {
            public string Section;
            public string Key;
            public string Description;
            public bool IsBoolean;

            public FlagDefinition(string section, string key, string description, bool isBoolean)
            {
                Section = section;
                Key = key;
                Description = description;
                IsBoolean = isBoolean;
            }
        }

        private sealed class FlagEditorRow
        {
            public FlagDefinition Definition;
            public FlagModePicker BooleanValue;
            public TextBox IntegerValue;
        }

        private static readonly FlagDefinition[] AllowedFlags = new FlagDefinition[]
        {
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistance", "Overall geometry detail switching distance.", false),
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistanceL12", "Geometry detail distance between levels 1 and 2.", false),
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistanceL23", "Geometry detail distance between levels 2 and 3.", false),
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistanceL34", "Geometry detail distance between levels 3 and 4.", false),
            new FlagDefinition("Rendering", "FFlagHandleAltEnterFullscreenManually", "Controls manual Alt+Enter fullscreen handling.", true),
            new FlagDefinition("Rendering", "DFFlagTextureQualityOverrideEnabled", "Enables the local texture quality override below.", true),
            new FlagDefinition("Rendering", "DFIntTextureQualityOverride", "Texture quality override value.", false),
            new FlagDefinition("Rendering", "FIntDebugForceMSAASamples", "Rendering antialiasing sample count.", false),
            new FlagDefinition("Rendering", "DFFlagDisableDPIScale", "Disables Roblox interface DPI scaling.", true),
            new FlagDefinition("Rendering", "FFlagDebugGraphicsPreferD3D11", "Prefer the Direct3D 11 graphics backend.", true),
            new FlagDefinition("Rendering", "FFlagDebugSkyGray", "Use the gray debug sky. This can change how an experience looks.", true),
            new FlagDefinition("Rendering", "DFFlagDebugPauseVoxelizer", "Pause voxelizer updates (debug option; may affect visuals).", true),
            new FlagDefinition("Rendering", "DFIntDebugFRMQualityLevelOverride", "Rendering quality level override.", false),
            new FlagDefinition("Rendering", "FIntFRMMaxGrassDistance", "Maximum grass rendering distance.", false),
            new FlagDefinition("Rendering", "FIntFRMMinGrassDistance", "Minimum grass rendering distance.", false),
            new FlagDefinition("Rendering", "FFlagDebugGraphicsPreferVulkan", "Prefer the Vulkan graphics backend.", true),
            new FlagDefinition("Rendering", "FFlagDebugGraphicsPreferOpenGL", "Prefer the OpenGL graphics backend.", true),
            new FlagDefinition("User interface", "FIntGrassMovementReducedMotionFactor", "Reduced grass movement factor.", false)
        };

        private readonly Dictionary<string, FlagEditorRow> editors = new Dictionary<string, FlagEditorRow>();
        private readonly ToolTip toolTip = new ToolTip();
        private FlowLayoutPanel flagList;
        private Panel advancedPanel;
        private Panel simplePanel;
        private Panel simpleDivider;
        private Panel titleBar;
        private Label clientPathLabel;
        private Label statusLabel;
        private Label textureStateLabel;
        private Button applyButton;
        private Button advancedButton;
        private MoonToggle lowTextureToggle;
        private MoonToggle altEnterToggle;
        private ComboBox graphicsBackend;
        private ComboBox profileSelector;
        private Label profileDescription;
        private Panel fullscreenTile;
        private Panel backendTile;
        private TextBox flagSearchBox;
        private Timer entranceAnimation;
        private Point entranceTarget;
        private int entranceFrame;
        private bool advancedMode;
        private bool updatingProfile;
        private string clientVersionDirectory;
        private string configFilePath;

        public GraphicsForm()
        {
            Text = "Moonlight — Graphics studio";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(760, 600);
            Size = new Size(820, 660);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BuildInterface();
            DetectClient();
            LoadCurrentSettings();
            ApplyQuickProfileDescription();
            AppPreferences.ApplyTextScale(this);
            Opacity = AppPreferences.ReducedMotion ? 1.0 : 0.0;
            entranceAnimation = new Timer();
            entranceAnimation.Interval = 15;
            entranceAnimation.Tick += delegate
            {
                entranceFrame++;
                float progress = Math.Min(1F, entranceFrame / 14F);
                float eased = 1F - (float)Math.Pow(1F - progress, 3);
                Opacity = eased;
                Location = new Point(entranceTarget.X, entranceTarget.Y + (int)((1F - eased) * 12F));
                if (progress >= 1F)
                {
                    Location = entranceTarget;
                    entranceAnimation.Stop();
                }
            };
            Shown += delegate
            {
                entranceTarget = Location;
                if (AppPreferences.ReducedMotion)
                {
                    Opacity = 1.0;
                    Location = entranceTarget;
                    return;
                }
                Location = new Point(entranceTarget.X, entranceTarget.Y + 12);
                entranceAnimation.Start();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && entranceAnimation != null) entranceAnimation.Dispose();
            base.Dispose(disposing);
        }

        private void BuildInterface()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Color.Transparent;
            layout.Padding = new Padding(22, 82, 22, 18);
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 132F));

            Panel intro = new Panel();
            intro.Dock = DockStyle.Fill;
            intro.BackColor = Color.Transparent;

            Label eyebrow = MakeGraphicsLabel("Graphics studio", 8.5F, FontStyle.Bold, Theme.AccentDeep);
            eyebrow.Location = new Point(0, 0);
            eyebrow.Size = new Size(360, 18);
            intro.Controls.Add(eyebrow);

            Label title = MakeGraphicsLabel("Tune your Roblox client.", 23F, FontStyle.Bold, Theme.Text);
            title.Location = new Point(0, 21);
            title.Size = new Size(470, 34);
            intro.Controls.Add(title);

            Label blurb = MakeGraphicsLabel("Simple presets first. Fine controls when you want them.", 9F, FontStyle.Regular, Theme.Muted);
            blurb.Location = new Point(1, 57);
            blurb.Size = new Size(500, 20);
            intro.Controls.Add(blurb);

            clientPathLabel = MakeGraphicsLabel("Looking for the official Roblox desktop client…", 8F, FontStyle.Regular, Theme.Soft);
            clientPathLabel.Location = new Point(1, 82);
            clientPathLabel.Size = new Size(540, 18);
            intro.Controls.Add(clientPathLabel);

            MoonHeroArt introArt = new MoonHeroArt();
            introArt.Size = new Size(120, 105);
            introArt.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            introArt.Location = new Point(Math.Max(0, intro.ClientSize.Width - introArt.Width - 3), -1);
            intro.Controls.Add(introArt);
            intro.Resize += delegate { introArt.Left = Math.Max(0, intro.ClientSize.Width - introArt.Width - 3); };

            simplePanel = new Panel();
            simplePanel.Dock = DockStyle.Fill;
            simplePanel.BackColor = Theme.Card;
            simplePanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, simplePanel.Width - 1), Math.Max(1, simplePanel.Height - 1));
                using (GraphicsPath path = MoonForm.RoundedRectangle(bounds, 18))
                using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(21, 29, 41), Theme.Card, 80F))
                using (Pen border = new Pen(Theme.Border))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(border, path);
                }
                using (LinearGradientBrush glow = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, simplePanel.Width), 1), Color.FromArgb(105, Theme.AccentDeep), Color.FromArgb(0, Theme.AccentDeep), 0F))
                    e.Graphics.FillRectangle(glow, 22, 1, Math.Max(1, simplePanel.Width - 44), 2);
            };

            MoonHeroArt presetArt = new MoonHeroArt();
            presetArt.Location = new Point(18, 51);
            presetArt.Size = new Size(112, 108);
            simplePanel.Controls.Add(presetArt);

            Label profileLabel = MakeGraphicsLabel("GRAPHICS PROFILE", 8F, FontStyle.Bold, Theme.AccentDeep);
            profileLabel.Location = new Point(143, 37);
            profileLabel.Size = new Size(260, 18);
            simplePanel.Controls.Add(profileLabel);

            Label presetTitle = MakeGraphicsLabel("Low texture mode", 18F, FontStyle.Bold, Theme.Text);
            presetTitle.Location = new Point(141, 59);
            presetTitle.Size = new Size(400, 30);
            simplePanel.Controls.Add(presetTitle);

            Label presetDescription = MakeGraphicsLabel("Choose a quick starting point. Preview the exact local settings before applying.", 9F, FontStyle.Regular, Theme.Muted);
            presetDescription.Location = new Point(143, 96);
            presetDescription.Size = new Size(430, 40);
            simplePanel.Controls.Add(presetDescription);
            profileDescription = presetDescription;

            profileSelector = new ComboBox();
            profileSelector.DropDownStyle = ComboBoxStyle.DropDownList;
            profileSelector.FlatStyle = FlatStyle.Flat;
            profileSelector.Items.Add("Balanced");
            profileSelector.Items.Add("Low textures");
            profileSelector.Items.Add("Custom");
            profileSelector.SelectedIndex = 0;
            profileSelector.BackColor = Theme.Input;
            profileSelector.ForeColor = Theme.Text;
            profileSelector.Font = new Font("Segoe UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
            profileSelector.AccessibleName = "Graphics profile preset";
            profileSelector.Location = new Point(143, 136);
            profileSelector.Size = new Size(220, 26);
            profileSelector.SelectedIndexChanged += delegate
            {
                if (!updatingProfile) ApplyQuickProfileSelection();
            };
            simplePanel.Controls.Add(profileSelector);

            lowTextureToggle = new MoonToggle();
            lowTextureToggle.Location = new Point(600, 69);
            lowTextureToggle.Size = new Size(62, 36);
            lowTextureToggle.AccessibleName = "Low texture mode";
            simplePanel.Controls.Add(lowTextureToggle);

            textureStateLabel = MakeGraphicsLabel("Off", 8.5F, FontStyle.Bold, Theme.Muted);
            textureStateLabel.TextAlign = ContentAlignment.MiddleCenter;
            textureStateLabel.Location = new Point(596, 112);
            textureStateLabel.Size = new Size(70, 21);
            simplePanel.Controls.Add(textureStateLabel);
            lowTextureToggle.CheckedChanged += delegate
            {
                textureStateLabel.Text = lowTextureToggle.Checked ? "ON" : "OFF";
                textureStateLabel.ForeColor = lowTextureToggle.Checked ? Theme.AccentDeep : Theme.Muted;
                if (!updatingProfile) MarkQuickProfileCustom();
            };

            Label restartNote = MakeGraphicsLabel("Takes effect after you restart Roblox.", 8F, FontStyle.Regular, Theme.Soft);
            restartNote.Location = new Point(374, 139);
            restartNote.Size = new Size(245, 20);
            simplePanel.Controls.Add(restartNote);

            simpleDivider = new Panel();
            simpleDivider.BackColor = Theme.Border;
            simpleDivider.Height = 1;
            simpleDivider.Width = Math.Max(250, simplePanel.ClientSize.Width - 44);
            simpleDivider.Location = new Point(22, 191);
            simpleDivider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            simplePanel.Controls.Add(simpleDivider);

            Label explainTitle = MakeGraphicsLabel("QUICK FLAG SWITCHES", 8F, FontStyle.Bold, Theme.AccentDeep);
            explainTitle.Location = new Point(24, 207);
            explainTitle.Size = new Size(230, 18);
            simplePanel.Controls.Add(explainTitle);

            Label explainText = MakeGraphicsLabel("Roblox may ignore local overrides; changes apply after restart.", 8F, FontStyle.Regular, Theme.Muted);
            explainText.Location = new Point(24, 231);
            explainText.Size = new Size(570, 20);
            simplePanel.Controls.Add(explainText);

            fullscreenTile = CreateQuickTile();
            fullscreenTile.Location = new Point(22, 254);
            fullscreenTile.Size = new Size(350, 52);
            simplePanel.Controls.Add(fullscreenTile);

            Label fullscreenTitle = MakeGraphicsLabel("Alt + Enter full screen", 8F, FontStyle.Bold, Theme.Text);
            fullscreenTitle.Location = new Point(12, 7);
            fullscreenTitle.Size = new Size(220, 17);
            fullscreenTile.Controls.Add(fullscreenTitle);

            Label fullscreenDescription = MakeGraphicsLabel("Manual key handling", 7F, FontStyle.Regular, Theme.Soft);
            fullscreenDescription.Location = new Point(12, 26);
            fullscreenDescription.Size = new Size(210, 15);
            fullscreenTile.Controls.Add(fullscreenDescription);

            altEnterToggle = new MoonToggle();
            altEnterToggle.Location = new Point(285, 9);
            altEnterToggle.Size = new Size(50, 32);
            altEnterToggle.AccessibleName = "Alt plus Enter fullscreen override";
            altEnterToggle.CheckedChanged += delegate { if (!updatingProfile) MarkQuickProfileCustom(); };
            fullscreenTile.Controls.Add(altEnterToggle);

            backendTile = CreateQuickTile();
            backendTile.Location = new Point(384, 254);
            backendTile.Size = new Size(350, 52);
            simplePanel.Controls.Add(backendTile);

            Label backendTitle = MakeGraphicsLabel("Graphics backend", 8F, FontStyle.Bold, Theme.Text);
            backendTitle.Location = new Point(12, 7);
            backendTitle.Size = new Size(170, 17);
            backendTile.Controls.Add(backendTitle);

            Label backendDescription = MakeGraphicsLabel("Default, Vulkan, or OpenGL", 7F, FontStyle.Regular, Theme.Soft);
            backendDescription.Location = new Point(12, 26);
            backendDescription.Size = new Size(180, 15);
            backendTile.Controls.Add(backendDescription);

            graphicsBackend = new ComboBox();
            graphicsBackend.DropDownStyle = ComboBoxStyle.DropDownList;
            graphicsBackend.FlatStyle = FlatStyle.Flat;
            graphicsBackend.Items.Add("Default");
            graphicsBackend.Items.Add("Vulkan");
            graphicsBackend.Items.Add("OpenGL");
            graphicsBackend.SelectedIndex = 0;
            graphicsBackend.BackColor = Theme.Input;
            graphicsBackend.ForeColor = Theme.Text;
            graphicsBackend.Font = new Font("Segoe UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
            graphicsBackend.AccessibleName = "Graphics backend override";
            graphicsBackend.SelectedIndexChanged += delegate { if (!updatingProfile) MarkQuickProfileCustom(); };
            backendTile.Controls.Add(graphicsBackend);

            simplePanel.Resize += delegate
            {
                LayoutQuickControls();
                explainText.Width = Math.Max(250, simplePanel.ClientSize.Width - 48);
            };

            Shown += delegate { LayoutQuickControls(); };

            flagList = new FlowLayoutPanel();
            flagList.Dock = DockStyle.Fill;
            flagList.FlowDirection = FlowDirection.TopDown;
            flagList.WrapContents = false;
            flagList.AutoScroll = true;
            flagList.BackColor = Color.Transparent;
            flagList.Padding = new Padding(0, 3, 8, 3);
            string lastSection = "";
            foreach (FlagDefinition definition in AllowedFlags)
            {
                if (definition.Section != lastSection)
                {
                    Label section = MakeGraphicsLabel(definition.Section, 7.5F, FontStyle.Bold, Theme.AccentDeep);
                    section.Height = 24;
                    section.Margin = new Padding(2, 5, 0, 0);
                    section.Width = 800;
                    flagList.Controls.Add(section);
                    lastSection = definition.Section;
                }
                FlagEditorRow row = CreateEditorRow(definition);
                editors.Add(definition.Key, row);
                flagList.Controls.Add(CreateFlagRow(row));
            }

            advancedPanel = new Panel();
            advancedPanel.Dock = DockStyle.Fill;
            advancedPanel.BackColor = Color.Transparent;

            Panel searchFrame = new Panel();
            searchFrame.Dock = DockStyle.Top;
            searchFrame.Height = 46;
            searchFrame.BackColor = Color.Transparent;

            Label searchLabel = MakeGraphicsLabel("⌕", 16F, FontStyle.Regular, Theme.AccentDeep);
            searchLabel.TextAlign = ContentAlignment.MiddleCenter;
            searchLabel.Location = new Point(3, 5);
            searchLabel.Size = new Size(36, 32);
            searchFrame.Controls.Add(searchLabel);

            flagSearchBox = new TextBox();
            flagSearchBox.Location = new Point(40, 8);
            flagSearchBox.Size = new Size(500, 27);
            flagSearchBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            flagSearchBox.BackColor = Theme.Input;
            flagSearchBox.ForeColor = Theme.Text;
            flagSearchBox.BorderStyle = BorderStyle.FixedSingle;
            flagSearchBox.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            flagSearchBox.AccessibleName = "Search FastFlag names and descriptions";
            flagSearchBox.TextChanged += delegate { ApplyFlagFilter(); };
            searchFrame.Controls.Add(flagSearchBox);

            Label searchHint = MakeGraphicsLabel("Search allowlisted settings", 7.5F, FontStyle.Regular, Theme.Soft);
            searchHint.Location = new Point(43, 34);
            searchHint.Size = new Size(260, 16);
            searchFrame.Controls.Add(searchHint);
            flagList.Top = searchFrame.Bottom;
            advancedPanel.Controls.Add(flagList);
            advancedPanel.Controls.Add(searchFrame);
            advancedPanel.Visible = false;

            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Color.Transparent;
            statusLabel = MakeGraphicsLabel("Settings are unchanged.", 8.5F, FontStyle.Regular, Theme.Muted);
            statusLabel.Location = new Point(0, 0);
            statusLabel.Size = new Size(700, 22);
            statusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            footer.Controls.Add(statusLabel);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Location = new Point(0, 28);
            actions.Size = new Size(700, 42);
            actions.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            actions.BackColor = Color.Transparent;
            actions.WrapContents = false;

            applyButton = new MoonButton("Apply", ButtonKind.Primary);
            applyButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
            applyButton.Size = new Size(122, 40);
            applyButton.Click += delegate { ApplySettings(); };
            actions.Controls.Add(applyButton);

            Button restore = new MoonButton("Restore original", ButtonKind.Secondary);
            restore.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
            restore.Size = new Size(146, 40);
            restore.Click += delegate { RestoreBackup(); };
            actions.Controls.Add(restore);

            advancedButton = new MoonButton("More settings", ButtonKind.Quiet);
            advancedButton.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
            advancedButton.Size = new Size(138, 40);
            advancedButton.Click += delegate { ToggleAdvancedView(); };
            actions.Controls.Add(advancedButton);

            Button help = new MoonButton("Graphics help", ButtonKind.Secondary);
            help.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
            help.Size = new Size(126, 40);
            help.Click += delegate { OpenGraphicsHelp(); };
            actions.Controls.Add(help);
            footer.Controls.Add(actions);

            Label note = MakeGraphicsLabel("Close Roblox before applying. Restore original returns to your saved settings.", 7.8F, FontStyle.Regular, Theme.Soft);
            note.Location = new Point(0, 78);
            note.Size = new Size(700, 34);
            note.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            footer.Controls.Add(note);

            layout.Controls.Add(intro, 0, 0);
            layout.Controls.Add(simplePanel, 0, 1);
            layout.Controls.Add(advancedPanel, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            Controls.Add(layout);

            titleBar = BuildGraphicsTitleBar();
            Controls.Add(titleBar);
            titleBar.BringToFront();
        }

        private Panel CreateQuickTile()
        {
            Panel tile = new Panel();
            tile.BackColor = Theme.Card;
            tile.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, tile.Width - 1), Math.Max(1, tile.Height - 1));
                using (GraphicsPath path = MoonForm.RoundedRectangle(bounds, 10))
                using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(23, 32, 45), Theme.Card, 90F))
                using (Pen edge = new Pen(Theme.Border))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(edge, path);
                }
            };
            return tile;
        }

        private void LayoutQuickControls()
        {
            if (simplePanel == null || lowTextureToggle == null || textureStateLabel == null) return;
            int width = simplePanel.ClientSize.Width;
            int inner = Math.Max(250, width - 44);
            if (profileSelector != null) profileSelector.Width = Math.Max(190, Math.Min(220, width - 395));
            if (profileDescription != null) profileDescription.Width = Math.Max(300, Math.Min(430, width - 210));
            if (simpleDivider != null)
            {
                simpleDivider.Left = 22;
                simpleDivider.Width = inner;
            }
            lowTextureToggle.Left = Math.Max(520, width - lowTextureToggle.Width - 24);
            textureStateLabel.Left = Math.Max(510, width - textureStateLabel.Width - 20);

            int tileGap = 12;
            int tileWidth = Math.Max(250, (inner - tileGap) / 2);
            if (fullscreenTile != null)
            {
                fullscreenTile.Left = 22;
                fullscreenTile.Width = tileWidth;
                MoonToggle toggle = null;
                foreach (Control child in fullscreenTile.Controls)
                {
                    MoonToggle candidate = child as MoonToggle;
                    if (candidate != null) { toggle = candidate; break; }
                    if (child.Text == "Alt + Enter full screen") child.Width = Math.Max(150, tileWidth - 80);
                }
                if (toggle != null) toggle.Left = tileWidth - toggle.Width - 12;
            }
            if (backendTile != null)
            {
                backendTile.Left = 22 + tileWidth + tileGap;
                backendTile.Width = tileWidth;
                foreach (Control child in backendTile.Controls)
                {
                    if (child.Text == "Default, Vulkan, or OpenGL") child.Width = Math.Max(92, tileWidth - 172);
                }
                if (graphicsBackend != null)
                {
                    graphicsBackend.Left = tileWidth - 140;
                    graphicsBackend.Width = 128;
                }
            }
        }

        private void ApplyQuickProfileSelection()
        {
            if (profileSelector == null) return;
            updatingProfile = true;
            if (profileSelector.SelectedIndex == 0)
            {
                lowTextureToggle.Checked = false;
                altEnterToggle.Checked = false;
                graphicsBackend.SelectedIndex = 0;
                profileDescription.Text = "Balanced clears Moonlight's quick overrides and keeps other settings untouched.";
            }
            else if (profileSelector.SelectedIndex == 1)
            {
                lowTextureToggle.Checked = true;
                altEnterToggle.Checked = false;
                graphicsBackend.SelectedIndex = 0;
                profileDescription.Text = "Low textures applies the allowlisted texture override at level 1. Roblox may ignore it.";
            }
            else
            {
                profileDescription.Text = "Custom keeps your switch and renderer choices. Preview the exact keys before applying.";
            }
            updatingProfile = false;
        }

        private void MarkQuickProfileCustom()
        {
            if (updatingProfile || profileSelector == null) return;
            updatingProfile = true;
            profileSelector.SelectedIndex = 2;
            profileDescription.Text = "Custom keeps your switch and renderer choices. Preview the exact keys before applying.";
            updatingProfile = false;
        }

        private void SelectProfileFromCurrentSettings()
        {
            if (profileSelector == null) return;
            bool lowTextures = lowTextureToggle.Checked;
            bool custom = altEnterToggle.Checked || graphicsBackend.SelectedIndex != 0;
            updatingProfile = true;
            profileSelector.SelectedIndex = custom ? 2 : (lowTextures ? 1 : 0);
            updatingProfile = false;
            ApplyQuickProfileDescription();
        }

        private void ApplyQuickProfileDescription()
        {
            if (profileDescription == null || profileSelector == null) return;
            if (profileSelector.SelectedIndex == 0) profileDescription.Text = "Balanced clears Moonlight's quick overrides and keeps other settings untouched.";
            else if (profileSelector.SelectedIndex == 1) profileDescription.Text = "Low textures applies the allowlisted texture override at level 1. Roblox may ignore it.";
            else profileDescription.Text = "Custom keeps your switch and renderer choices. Preview the exact keys before applying.";
        }

        private Panel BuildGraphicsTitleBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 64;
            bar.BackColor = Color.FromArgb(8, 11, 16);
            bar.MouseDown += DragGraphicsWindow;
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen line = new Pen(Theme.Border)) e.Graphics.DrawLine(line, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };

            MoonLogo logo = new MoonLogo();
            logo.Location = new Point(18, 10);
            logo.Size = new Size(42, 42);
            bar.Controls.Add(logo);

            Label brand = MakeGraphicsLabel("MOONLIGHT", 10F, FontStyle.Bold, Theme.Text);
            brand.Location = new Point(72, 12);
            brand.Size = new Size(180, 19);
            brand.MouseDown += DragGraphicsWindow;
            bar.Controls.Add(brand);

            Label caption = MakeGraphicsLabel("Graphics studio", 8F, FontStyle.Regular, Theme.Soft);
            caption.Location = new Point(72, 33);
            caption.Size = new Size(200, 17);
            caption.MouseDown += DragGraphicsWindow;
            bar.Controls.Add(caption);

            Button close = new MoonButton("×", ButtonKind.Quiet);
            close.Font = new Font("Segoe UI", 13F, FontStyle.Regular, GraphicsUnit.Point);
            close.Size = new Size(38, 34);
            close.Location = new Point(Width - 52, 15);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Click += delegate { Close(); };
            bar.Controls.Add(close);
            return bar;
        }

        private void DragGraphicsWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg != WM_NCHITTEST || WindowState == FormWindowState.Maximized) return;

            Point point = PointToClient(new Point((int)message.LParam & 0xffff, ((int)message.LParam >> 16) & 0xffff));
            int border = 7;
            bool left = point.X <= border;
            bool right = point.X >= ClientSize.Width - border;
            bool top = point.Y <= border;
            bool bottom = point.Y >= ClientSize.Height - border;
            if (top && left) message.Result = new IntPtr(HTTOPLEFT);
            else if (top && right) message.Result = new IntPtr(HTTOPRIGHT);
            else if (bottom && left) message.Result = new IntPtr(HTBOTTOMLEFT);
            else if (bottom && right) message.Result = new IntPtr(HTBOTTOMRIGHT);
            else if (left) message.Result = new IntPtr(HTLEFT);
            else if (right) message.Result = new IntPtr(HTRIGHT);
            else if (top) message.Result = new IntPtr(HTTOP);
            else if (bottom) message.Result = new IntPtr(HTBOTTOM);
            else message.Result = new IntPtr(HTCLIENT);
        }

        private void ToggleAdvancedView()
        {
            advancedMode = !advancedMode;
            simplePanel.Visible = !advancedMode;
            advancedPanel.Visible = advancedMode;
            advancedButton.Text = advancedMode ? "Simple view" : "More settings";
            applyButton.Text = advancedMode ? "Apply selected" : "Apply profile";
            if (advancedMode)
            {
                MinimumSize = new Size(820, 620);
                Size = new Size(980, 700);
            }
            else
            {
                MinimumSize = new Size(760, 600);
                Size = new Size(820, 660);
            }
        }

        private void ApplyFlagFilter()
        {
            if (flagList == null || flagSearchBox == null) return;
            string query = flagSearchBox.Text.Trim();
            flagList.SuspendLayout();

            foreach (Control control in flagList.Controls)
            {
                Panel row = control as Panel;
                FlagDefinition definition = row == null ? null : row.Tag as FlagDefinition;
                if (definition != null)
                {
                    bool matches = query.Length == 0 || definition.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || definition.Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || definition.Section.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    row.Visible = matches;
                }
            }

            for (int i = 0; i < flagList.Controls.Count; i++)
            {
                Label section = flagList.Controls[i] as Label;
                if (section == null) continue;
                bool anyVisible = false;
                for (int j = i + 1; j < flagList.Controls.Count; j++)
                {
                    if (flagList.Controls[j] is Label) break;
                    if (flagList.Controls[j].Visible) { anyVisible = true; break; }
                }
                section.Visible = anyVisible;
            }

            flagList.ResumeLayout(true);
        }

        private FlagEditorRow CreateEditorRow(FlagDefinition definition)
        {
            FlagEditorRow row = new FlagEditorRow();
            row.Definition = definition;
            if (definition.IsBoolean)
            {
                row.BooleanValue = new FlagModePicker();
                row.BooleanValue.Size = new Size(150, 28);
                row.BooleanValue.Font = new Font("Segoe UI", 7F, FontStyle.Bold, GraphicsUnit.Point);
                row.BooleanValue.AccessibleName = definition.Key + " setting";
            }
            else
            {
                row.IntegerValue = new TextBox();
                row.IntegerValue.BackColor = Theme.Input;
                row.IntegerValue.ForeColor = Theme.Text;
                row.IntegerValue.BorderStyle = BorderStyle.FixedSingle;
                row.IntegerValue.Font = new Font("Segoe UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
            }
            return row;
        }

        private Panel CreateFlagRow(FlagEditorRow row)
        {
            Panel card = new Panel();
            card.Height = row.Definition.IsBoolean ? 68 : 72;
            card.Width = Math.Max(700, flagList.ClientSize.Width - 26);
            card.Margin = new Padding(0, 0, 0, 7);
            card.BackColor = Theme.Card;
            card.Tag = row.Definition;
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, card.Width - 1), Math.Max(1, card.Height - 1));
                using (GraphicsPath path = MoonForm.RoundedRectangle(bounds, 12))
                using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(18, 24, 34), Theme.Card, 0F))
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(pen, path);
                }
            };

            Label key = MakeGraphicsLabel(row.Definition.Key, 8.5F, FontStyle.Bold, Theme.Text);
            key.Location = new Point(16, 10);
            key.Size = new Size(Math.Max(300, card.Width - 208), 20);
            key.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Controls.Add(key);

            Label description = MakeGraphicsLabel(row.Definition.Description, 7.8F, FontStyle.Regular, Theme.Muted);
            description.Location = new Point(16, 34);
            description.Size = new Size(Math.Max(300, card.Width - 208), 22);
            description.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Controls.Add(description);
            toolTip.SetToolTip(key, "This exact name is on Roblox's published local-client FastFlag allowlist.");

            if (row.Definition.IsBoolean)
            {
                row.BooleanValue.Location = new Point(card.Width - 167, 20);
                row.BooleanValue.Size = new Size(150, 28);
                row.BooleanValue.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                card.Controls.Add(row.BooleanValue);
            }
            else
            {
                row.IntegerValue.Location = new Point(card.Width - 167, 20);
                row.IntegerValue.Size = new Size(150, 30);
                row.IntegerValue.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                toolTip.SetToolTip(row.IntegerValue, "Optional: enter a 32-bit integer. Leave blank to keep Roblox's current value.");
                card.Controls.Add(row.IntegerValue);
            }

            card.Resize += delegate
            {
                key.Width = Math.Max(300, card.ClientSize.Width - 208);
                description.Width = Math.Max(300, card.ClientSize.Width - 208);
                Control editor = row.BooleanValue != null ? (Control)row.BooleanValue : (Control)row.IntegerValue;
                editor.Left = card.ClientSize.Width - 167;
            };
            flagList.Resize += delegate { card.Width = Math.Max(700, flagList.ClientSize.Width - 26); };
            return card;
        }

        private Label MakeGraphicsLabel(string text, float size, FontStyle style, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoEllipsis = true;
            return label;
        }

        private void DetectClient()
        {
            RobloxClientInfo client = RobloxClientLocator.FindLatest();
            if (client == null)
            {
                clientVersionDirectory = null;
                configFilePath = null;
                clientPathLabel.Text = "Roblox desktop client not found. Install the official client, then reopen this page.";
                applyButton.Enabled = false;
                return;
            }

            clientVersionDirectory = client.DirectoryPath;
            configFilePath = client.ConfigFilePath;
            clientPathLabel.Text = "Client detected · " + client.VersionName + " · local settings only";
            applyButton.Enabled = true;
        }

        private void LoadCurrentSettings()
        {
            if (lowTextureToggle != null) lowTextureToggle.Checked = false;
            if (altEnterToggle != null) altEnterToggle.Checked = false;
            if (graphicsBackend != null) graphicsBackend.SelectedIndex = 0;
            foreach (FlagEditorRow row in editors.Values)
            {
                if (row.Definition.IsBoolean) row.BooleanValue.SelectedState = 0;
                else row.IntegerValue.Text = "";
            }
            if (String.IsNullOrEmpty(configFilePath) || !File.Exists(configFilePath)) return;
            try
            {
                Dictionary<string, object> settings = ReadSettings(configFilePath);
                foreach (KeyValuePair<string, FlagEditorRow> pair in editors)
                {
                    object value;
                    if (!settings.TryGetValue(pair.Key, out value) || value == null) continue;
                    if (pair.Value.Definition.IsBoolean)
                    {
                        string text = Convert.ToString(value, CultureInfo.InvariantCulture);
                        if (text.Equals("true", StringComparison.OrdinalIgnoreCase)) pair.Value.BooleanValue.SelectedState = 1;
                        else if (text.Equals("false", StringComparison.OrdinalIgnoreCase)) pair.Value.BooleanValue.SelectedState = 2;
                    }
                    else pair.Value.IntegerValue.Text = Convert.ToString(value, CultureInfo.InvariantCulture);
                }
                object enabledValue;
                object qualityValue;
                bool enabled = settings.TryGetValue("DFFlagTextureQualityOverrideEnabled", out enabledValue) && Convert.ToString(enabledValue, CultureInfo.InvariantCulture).Equals("true", StringComparison.OrdinalIgnoreCase);
                bool lowQuality = settings.TryGetValue("DFIntTextureQualityOverride", out qualityValue) && Convert.ToString(qualityValue, CultureInfo.InvariantCulture) == "1";
                if (lowTextureToggle != null) lowTextureToggle.Checked = enabled && lowQuality;
                object altEnterValue;
                bool manualFullscreen = settings.TryGetValue("FFlagHandleAltEnterFullscreenManually", out altEnterValue) && Convert.ToString(altEnterValue, CultureInfo.InvariantCulture).Equals("true", StringComparison.OrdinalIgnoreCase);
                if (altEnterToggle != null) altEnterToggle.Checked = manualFullscreen;
                object vulkanValue;
                object openGlValue;
                bool vulkan = settings.TryGetValue("FFlagDebugGraphicsPreferVulkan", out vulkanValue) && Convert.ToString(vulkanValue, CultureInfo.InvariantCulture).Equals("true", StringComparison.OrdinalIgnoreCase);
                bool openGl = settings.TryGetValue("FFlagDebugGraphicsPreferOpenGL", out openGlValue) && Convert.ToString(openGlValue, CultureInfo.InvariantCulture).Equals("true", StringComparison.OrdinalIgnoreCase);
                if (graphicsBackend != null) graphicsBackend.SelectedIndex = vulkan ? 1 : (openGl ? 2 : 0);
                SelectProfileFromCurrentSettings();
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Could not read the existing settings file: " + ex.Message;
                statusLabel.ForeColor = Color.FromArgb(235, 190, 190);
            }
        }

        private static Dictionary<string, object> ReadSettings(string path)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 1024 * 1024;
            Dictionary<string, object> settings = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8));
            return settings ?? new Dictionary<string, object>();
        }

        private void ApplySettings()
        {
            if (String.IsNullOrEmpty(configFilePath))
            {
                statusLabel.Text = "Install Roblox from roblox.com, then reopen Graphics.";
                return;
            }
            if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
            {
                statusLabel.Text = "Close Roblox first; settings are applied for the next launch.";
                return;
            }

            Dictionary<string, string> changes = new Dictionary<string, string>();
            List<string> removals = new List<string>();
            if (!advancedMode)
            {
                if (lowTextureToggle.Checked)
                {
                    changes["DFFlagTextureQualityOverrideEnabled"] = "True";
                    changes["DFIntTextureQualityOverride"] = "1";
                }
                else
                {
                    removals.Add("DFFlagTextureQualityOverrideEnabled");
                    removals.Add("DFIntTextureQualityOverride");
                }

                if (altEnterToggle.Checked) changes["FFlagHandleAltEnterFullscreenManually"] = "True";
                else removals.Add("FFlagHandleAltEnterFullscreenManually");

                if (graphicsBackend.SelectedIndex == 1)
                {
                    changes["FFlagDebugGraphicsPreferVulkan"] = "True";
                    changes["FFlagDebugGraphicsPreferOpenGL"] = "False";
                }
                else if (graphicsBackend.SelectedIndex == 2)
                {
                    changes["FFlagDebugGraphicsPreferVulkan"] = "False";
                    changes["FFlagDebugGraphicsPreferOpenGL"] = "True";
                }
                else
                {
                    removals.Add("FFlagDebugGraphicsPreferVulkan");
                    removals.Add("FFlagDebugGraphicsPreferOpenGL");
                }
            }
            else
            {
                foreach (FlagEditorRow row in editors.Values)
                {
                    if (row.Definition.IsBoolean)
                    {
                        if (row.BooleanValue.SelectedState == 1) changes[row.Definition.Key] = "True";
                        else if (row.BooleanValue.SelectedState == 2) changes[row.Definition.Key] = "False";
                    }
                    else if (row.IntegerValue.Text.Trim().Length > 0)
                    {
                        int parsed;
                        if (!Int32.TryParse(row.IntegerValue.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                        {
                            statusLabel.Text = "Enter a valid 32-bit integer for " + row.Definition.Key + ".";
                            return;
                        }
                        changes[row.Definition.Key] = parsed.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }
            if (changes.Count == 0 && removals.Count == 0)
            {
                statusLabel.Text = "Choose at least one override before applying.";
                return;
            }
            if (!ConfirmSettingsPreview(changes, removals)) return;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(configFilePath));
                BackupOriginalConfig();
                Dictionary<string, object> settings = File.Exists(configFilePath) ? ReadSettings(configFilePath) : new Dictionary<string, object>();
                foreach (string key in removals) settings.Remove(key);
                foreach (KeyValuePair<string, string> change in changes) settings[change.Key] = change.Value;
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = 1024 * 1024;
                string temporary = configFilePath + ".moonlight.tmp";
                File.WriteAllText(temporary, serializer.Serialize(settings), new UTF8Encoding(false));
                if (File.Exists(configFilePath)) File.Replace(temporary, configFilePath, null);
                else File.Move(temporary, configFilePath);
                statusLabel.ForeColor = Theme.Muted;
                statusLabel.Text = advancedMode
                    ? "Applied " + changes.Count + " allowlisted settings. Restart Roblox to use them."
                    : (changes.Count == 0 ? "Quick overrides cleared. Restart Roblox to use the defaults." : "Quick settings saved. Restart Roblox to use them.");
            }
            catch (Exception ex)
            {
                statusLabel.ForeColor = Color.FromArgb(235, 190, 190);
                statusLabel.Text = "Could not apply settings: " + ex.Message;
            }
        }

        private bool ConfirmSettingsPreview(Dictionary<string, string> changes, List<string> removals)
        {
            StringBuilder preview = new StringBuilder();
            preview.AppendLine(advancedMode ? "Moonlight will apply these selected allowlisted values:" : "Moonlight will change these local quick settings:");
            List<string> keys = new List<string>(changes.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys) preview.AppendLine("  " + key + " = " + changes[key]);
            removals.Sort(StringComparer.Ordinal);
            foreach (string key in removals) preview.AppendLine("  " + key + " → remove override (Roblox default)");
            preview.AppendLine();
            preview.Append("Other keys in your settings file are preserved. Continue?");
            return MessageBox.Show(this, preview.ToString(), "Preview settings", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private string BackupBasePath()
        {
            byte[] hash;
            using (SHA256 algorithm = SHA256.Create()) hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(clientVersionDirectory ?? ""));
            string shortHash = BitConverter.ToString(hash).Replace("-", "").Substring(0, 20);
            string backupFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoonlightLauncher", "RobloxBackups");
            return Path.Combine(backupFolder, "ClientAppSettings-" + shortHash);
        }

        private void BackupOriginalConfig()
        {
            string backupBase = BackupBasePath();
            string backupFile = backupBase + ".json";
            string absentMarker = backupBase + ".missing";
            Directory.CreateDirectory(Path.GetDirectoryName(backupBase));
            if (File.Exists(backupFile) || File.Exists(absentMarker)) return;
            if (File.Exists(configFilePath)) File.Copy(configFilePath, backupFile, false);
            else File.WriteAllText(absentMarker, "No ClientAppSettings.json existed before Moonlight applied settings.", Encoding.UTF8);
        }

        private void RestoreBackup()
        {
            if (String.IsNullOrEmpty(configFilePath) || String.IsNullOrEmpty(clientVersionDirectory)) return;
            if (Process.GetProcessesByName("RobloxPlayerBeta").Length > 0)
            {
                statusLabel.Text = "Close Roblox before restoring the settings backup.";
                return;
            }
            string backupBase = BackupBasePath();
            string backupFile = backupBase + ".json";
            string absentMarker = backupBase + ".missing";
            if (!File.Exists(backupFile) && !File.Exists(absentMarker))
            {
                statusLabel.Text = "No Moonlight backup exists for this Roblox version.";
                return;
            }
            if (MessageBox.Show(this, "Restore the ClientAppSettings.json backup saved before Moonlight's first apply? This replaces the current settings file.", "Restore settings backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                if (File.Exists(backupFile))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(configFilePath));
                    File.Copy(backupFile, configFilePath, true);
                    File.Delete(backupFile);
                }
                else if (File.Exists(configFilePath)) File.Delete(configFilePath);
                if (File.Exists(absentMarker)) File.Delete(absentMarker);
                LoadCurrentSettings();
                statusLabel.Text = "Original local settings restored. Roblox will read them next launch.";
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Could not restore backup: " + ex.Message;
            }
        }

        private void OpenGraphicsHelp()
        {
            try { Process.Start(new ProcessStartInfo("https://en.help.roblox.com/hc/en-us/articles/203314310-Graphics-Quality") { UseShellExecute = true }); }
            catch (Exception ex) { statusLabel.Text = "Could not open Roblox graphics help: " + ex.Message; }
        }
    }
}

