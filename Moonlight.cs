// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight is an unofficial launcher utility. It opens Roblox's official website
// and never edits the Roblox app or handles Roblox credentials.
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

[assembly: AssemblyTitle("Moonlight")]
[assembly: AssemblyDescription("Unofficial Roblox experience launcher")]
[assembly: AssemblyCompany("Melandro")]
[assembly: AssemblyProduct("Moonlight")]
[assembly: AssemblyCopyright("Copyright © 2026 Melandro")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace MoonlightLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs args)
            {
                Diagnostics.Write("WinForms exception: " + args.Exception);
                MessageBox.Show("Moonlight hit a startup error. Details were saved to the temporary log file.\r\n\r\n" + args.Exception.Message, "Moonlight", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs args)
            {
                Diagnostics.Write("Unhandled exception: " + args.ExceptionObject);
            };
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                MoonForm form = new MoonForm();
                Application.Run(form);
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Main catch: " + ex);
                MessageBox.Show("Moonlight could not start. Details were saved to the temporary log file.\r\n\r\n" + ex.Message, "Moonlight", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

    internal static class Theme
    {
        public static bool Light;

        public static Color Background { get { return Light ? Color.FromArgb(241, 241, 247) : Color.FromArgb(8, 8, 13); } }
        public static Color Card { get { return Light ? Color.FromArgb(252, 252, 255) : Color.FromArgb(20, 20, 29); } }
        public static Color CardAlt { get { return Light ? Color.FromArgb(244, 243, 250) : Color.FromArgb(27, 27, 39); } }
        public static Color Text { get { return Light ? Color.FromArgb(27, 27, 38) : Color.FromArgb(244, 242, 250); } }
        public static Color Muted { get { return Light ? Color.FromArgb(91, 91, 108) : Color.FromArgb(171, 169, 185); } }
        public static Color Soft { get { return Light ? Color.FromArgb(121, 120, 137) : Color.FromArgb(121, 119, 137); } }
        public static Color Accent { get { return Light ? Color.FromArgb(91, 70, 171) : Color.FromArgb(199, 184, 255); } }
        public static Color AccentDeep { get { return Light ? Color.FromArgb(72, 54, 145) : Color.FromArgb(151, 127, 235); } }
        public static Color Border { get { return Light ? Color.FromArgb(221, 219, 233) : Color.FromArgb(52, 51, 67); } }
        public static Color Mint { get { return Light ? Color.FromArgb(26, 124, 96) : Color.FromArgb(174, 235, 210); } }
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
        private TextBox experienceBox;
        private Label statusLabel;
        private Label themeButton;
        private FlowLayoutPanel favoritesList;
        private FlowLayoutPanel recentList;
        private Label favoriteCount;
        private Label clearRecentLabel;
        private Button launchButton;
        private Button copyButton;
        private Button saveButton;
        private Button signInButton;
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
            MinimumSize = new Size(930, 740);
            Size = new Size(1160, 820);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            ShowInTaskbar = true;

            LoadSavedItems();
            BuildWindow();
            RenderLists();
            SetTheme(false);

            Opacity = 0.0;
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
            Shown += delegate { entranceTimer.Start(); };
        }

        private void BuildWindow()
        {
            starField = new StarFieldPanel();
            starField.Dock = DockStyle.Fill;
            Controls.Add(starField);

            TableLayoutPanel page = new TableLayoutPanel();
            page.Dock = DockStyle.Fill;
            page.BackColor = Color.Transparent;
            page.Padding = new Padding(28, 18, 28, 18);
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
            bar.Height = 72;
            bar.BackColor = Theme.Light ? Color.FromArgb(247, 247, 252) : Color.FromArgb(13, 13, 20);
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

            Label sub = MakeLabel("UNOFFICIAL ROBLOX LAUNCHER", 7.5F, FontStyle.Bold, Theme.Soft);
            sub.Location = new Point(81, 39);
            sub.Size = new Size(220, 17);
            sub.MouseDown += DragWindow;
            bar.Controls.Add(sub);

            Label copyright = MakeLabel("© 2026 Melandro", 8F, FontStyle.Regular, Theme.Muted);
            copyright.TextAlign = ContentAlignment.MiddleRight;
            copyright.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            copyright.Size = new Size(130, 26);
            copyright.Location = new Point(Width - 480, 23);
            bar.Controls.Add(copyright);

            themeButton = MakeLabel("◐", 15F, FontStyle.Regular, Theme.Accent);
            themeButton.TextAlign = ContentAlignment.MiddleCenter;
            themeButton.Cursor = Cursors.Hand;
            themeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            themeButton.Size = new Size(38, 34);
            themeButton.Location = new Point(Width - 337, 19);
            themeButton.Click += delegate { SetTheme(!Theme.Light); };
            themeButton.MouseEnter += delegate { themeButton.ForeColor = Theme.Text; };
            themeButton.MouseLeave += delegate { themeButton.ForeColor = Theme.Accent; };
            bar.Controls.Add(themeButton);

            signInButton = CreateButton("Sign in on Roblox", ButtonKind.Secondary);
            signInButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            signInButton.Size = new Size(142, 36);
            signInButton.Location = new Point(Width - 286, 18);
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
                copyright.Left = bar.ClientSize.Width - 480;
                themeButton.Left = bar.ClientSize.Width - 337;
                signInButton.Left = bar.ClientSize.Width - 286;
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

            Label eyebrow = MakeLabel("✦   YOUR QUIETER WAY INTO ROBLOX", 8F, FontStyle.Bold, Theme.Accent);
            eyebrow.Location = new Point(1, 2);
            eyebrow.Size = new Size(420, 20);
            intro.Controls.Add(eyebrow);

            Label title = MakeLabel("Pick up where the moon takes you.", 26F, FontStyle.Bold, Theme.Text);
            title.Location = new Point(-2, 24);
            title.Size = new Size(730, 45);
            title.Font = new Font("Segoe UI", 25F, FontStyle.Bold, GraphicsUnit.Point);
            intro.Controls.Add(title);

            Label desc = MakeLabel("Paste an experience link or place ID. Moonlight opens Roblox's official page; sign-in and play stay with Roblox.", 9.2F, FontStyle.Regular, Theme.Muted);
            desc.Location = new Point(1, 77);
            desc.Size = new Size(870, 34);
            intro.Controls.Add(desc);
            return intro;
        }

        private void BuildLaunchCard()
        {
            Label kicker = MakeLabel("QUICK LAUNCH", 8F, FontStyle.Bold, Theme.Accent);
            kicker.Location = new Point(22, 18);
            kicker.Size = new Size(220, 17);
            launchCard.Controls.Add(kicker);

            Label heading = MakeLabel("Join a game", 19F, FontStyle.Bold, Theme.Text);
            heading.Location = new Point(22, 38);
            heading.Size = new Size(260, 32);
            launchCard.Controls.Add(heading);

            Label help = MakeLabel("Enter a place ID or a direct roblox.com/games link.", 8.5F, FontStyle.Regular, Theme.Muted);
            help.Location = new Point(23, 75);
            help.Size = new Size(520, 25);
            launchCard.Controls.Add(help);

            Label inputLabel = MakeLabel("EXPERIENCE LINK OR PLACE ID", 7.5F, FontStyle.Bold, Theme.Muted);
            inputLabel.Location = new Point(23, 119);
            inputLabel.Size = new Size(290, 18);
            launchCard.Controls.Add(inputLabel);

            experienceBox = new TextBox();
            experienceBox.Location = new Point(22, 141);
            experienceBox.Size = new Size(420, 39);
            experienceBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            experienceBox.BackColor = Theme.Light ? Color.FromArgb(248, 248, 252) : Color.FromArgb(10, 10, 16);
            experienceBox.ForeColor = Theme.Text;
            experienceBox.BorderStyle = BorderStyle.FixedSingle;
            experienceBox.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            experienceBox.TextChanged += ExperienceTextChanged;
            launchCard.Controls.Add(experienceBox);

            Label privacy = MakeLabel("No Roblox password, cookie, or token is requested or stored by Moonlight.", 7.4F, FontStyle.Regular, Theme.Soft);
            privacy.Location = new Point(23, 185);
            privacy.Size = new Size(550, 26);
            launchCard.Controls.Add(privacy);

            launchButton = CreateButton("Open on Roblox     ↗", ButtonKind.Primary);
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

            Label saveHeading = MakeLabel("Keep a shortcut", 10F, FontStyle.Bold, Theme.Text);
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
                if (control == experienceBox) control.Width = inner;
                else if (control.Text.StartsWith("No Roblox password")) control.Width = inner;
                else if (control == statusLabel) control.Width = inner;
                else if (control is Panel && control.Height == 1) control.Width = inner;
            }
        }

        private void BuildLibraryCard()
        {
            Label kicker = MakeLabel("YOUR DEVICE", 8F, FontStyle.Bold, Theme.Accent);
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

            Label favHeading = MakeLabel("FAVORITES", 7.5F, FontStyle.Bold, Theme.Muted);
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

            Label recentHeading = MakeLabel("RECENTLY OPENED", 7.5F, FontStyle.Bold, Theme.Muted);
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
            if (favoriteCount != null) favoriteCount.Left = width - 3;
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
            Label noteText = MakeLabel("i   Sign in only at roblox.com. Moonlight never handles your password, cookies, or tokens. Roblox manages sign-in and gameplay.", 7.5F, FontStyle.Regular, Theme.Muted);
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
            using (Button save = new Button())
            using (Button cancel = new Button())
            {
                prompt.Text = "Save favorite";
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.ClientSize = new Size(390, 145);
                prompt.MinimizeBox = false;
                prompt.MaximizeBox = false;
                prompt.BackColor = Theme.Card;
                prompt.ForeColor = Theme.Text;
                prompt.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
                label.Text = "Shortcut name (stored only on this PC):";
                label.AutoSize = true;
                label.Location = new Point(18, 19);
                label.ForeColor = Theme.Text;
                box.Location = new Point(18, 47);
                box.Size = new Size(350, 26);
                box.Text = initial;
                save.Text = "Save";
                save.DialogResult = DialogResult.OK;
                save.Location = new Point(204, 94);
                save.Size = new Size(78, 30);
                cancel.Text = "Cancel";
                cancel.DialogResult = DialogResult.Cancel;
                cancel.Location = new Point(290, 94);
                cancel.Size = new Size(78, 30);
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

            if (favorites.Count == 0) favoritesList.Controls.Add(CreateEmptyRow("No favorites yet. Save one from the launch card."));
            else foreach (GameEntry item in favorites) favoritesList.Controls.Add(CreateGameRow(item, true));

            if (recent.Count == 0) recentList.Controls.Add(CreateEmptyRow("Games you open appear here."));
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

        private Control CreateEmptyRow(string text)
        {
            Label label = MakeLabel(text, 8F, FontStyle.Regular, Theme.Soft);
            label.BackColor = Theme.CardAlt;
            label.Padding = new Padding(10, 8, 8, 5);
            label.Margin = new Padding(0, 0, 0, 7);
            label.Size = new Size(Math.Max(180, favoritesList.ClientSize.Width - 23), 48);
            return label;
        }

        private Control CreateGameRow(GameEntry item, bool isFavorite)
        {
            Panel row = new Panel();
            row.BackColor = Theme.CardAlt;
            row.Margin = new Padding(0, 0, 0, 7);
            row.Height = 56;
            row.Width = Math.Max(180, (isFavorite ? favoritesList : recentList).ClientSize.Width - 23);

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

        private void SetTheme(bool light)
        {
            Theme.Light = light;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            if (starField != null) starField.Invalidate();
            if (titleBar != null) titleBar.BackColor = light ? Color.FromArgb(247, 247, 252) : Color.FromArgb(13, 13, 20);
            foreach (Panel card in cards) { card.BackColor = Theme.Card; card.Invalidate(); }
            foreach (Label label in labels)
            {
                string text = label.Text ?? "";
                if (text.StartsWith("✦") || text == "QUICK LAUNCH" || text == "YOUR DEVICE" || text == "FAVORITES" || text == "RECENTLY OPENED") label.ForeColor = Theme.AccentDeep;
                else if (text.StartsWith("©")) label.ForeColor = Theme.Muted;
                else if (text.StartsWith("No Roblox password") || text.StartsWith("Enter a place ID") || text.StartsWith("Favorites and recent") || text.StartsWith("Sign in only")) label.ForeColor = Theme.Soft;
                else if (text.StartsWith("Ready to open") || text.StartsWith("Official Roblox") || text.StartsWith("Favorite saved")) label.ForeColor = Theme.Mint;
                else if (text.StartsWith("Paste an ID") || text.StartsWith("Enter a numeric")) label.ForeColor = Theme.Muted;
                else label.ForeColor = Theme.Text;
                if (label.Parent == favoritesList || label.Parent == recentList) label.BackColor = Theme.CardAlt;
            }
            if (experienceBox != null) { experienceBox.BackColor = light ? Color.FromArgb(248, 248, 252) : Color.FromArgb(10, 10, 16); experienceBox.ForeColor = Theme.Text; }
            if (favoritesList != null) favoritesList.BackColor = Theme.Card;
            if (recentList != null) recentList.BackColor = Theme.Card;
            if (themeButton != null) { themeButton.Text = light ? "☾" : "☼"; themeButton.ForeColor = Theme.AccentDeep; }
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

    internal sealed class MoonLogo : Control
    {
        public MoonLogo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(13, 13, 20);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = MoonForm.RoundedRectangle(bounds, 13))
            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Color.FromArgb(38, 36, 56), Color.FromArgb(13, 13, 20), 35F))
            {
                g.FillPath(background, path);
                using (Pen border = new Pen(Color.FromArgb(75, 69, 98))) g.DrawPath(border, path);
            }
            using (SolidBrush moon = new SolidBrush(Color.FromArgb(235, 231, 255)))
            using (SolidBrush cut = new SolidBrush(Theme.Light ? Color.FromArgb(247, 247, 252) : Color.FromArgb(20, 20, 29)))
            {
                g.FillEllipse(moon, 12, 10, 25, 25);
                g.FillEllipse(cut, 20, 7, 23, 23);
            }
            using (SolidBrush star = new SolidBrush(Color.FromArgb(219, 211, 255)))
            {
                g.FillEllipse(star, 9, 31, 2, 2);
                g.FillEllipse(star, 37, 34, 2, 2);
                g.FillEllipse(star, 36, 10, 2, 2);
            }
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
            MouseEnter += delegate { hovering = true; hoverTimer.Start(); };
            MouseLeave += delegate { hovering = false; hoverTimer.Start(); };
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
                top = Theme.Light ? Color.FromArgb(116, 96, 196) : Color.FromArgb(222, 214, 255);
                bottom = Theme.Light ? Color.FromArgb(91, 70, 171) : Color.FromArgb(184, 166, 255);
                text = Theme.Light ? Color.White : Color.FromArgb(26, 23, 39);
            }
            else if (kind == ButtonKind.Quiet)
            {
                top = Theme.Light ? Color.FromArgb(243, 242, 250) : Color.FromArgb(32, 31, 44);
                bottom = top;
                text = Theme.Light ? Color.FromArgb(74, 72, 92) : Color.FromArgb(190, 185, 210);
            }
            else
            {
                top = Theme.Light ? Color.FromArgb(250, 249, 255) : Color.FromArgb(38, 37, 53);
                bottom = Theme.Light ? Color.FromArgb(238, 236, 248) : Color.FromArgb(29, 28, 42);
                text = Theme.Light ? Color.FromArgb(67, 60, 104) : Color.FromArgb(220, 214, 244);
            }
            if (hoverAmount > 0F)
            {
                Color glow = kind == ButtonKind.Primary ? Color.White : Theme.AccentDeep;
                top = Blend(top, glow, hoverAmount * 0.14F);
                bottom = Blend(bottom, glow, hoverAmount * 0.12F);
            }
            if (!Enabled) { top = Blend(top, Theme.Background, 0.42F); bottom = top; text = Theme.Soft; }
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
            for (int i = 0; i < 88; i++)
            {
                stars.Add(new Star { X = (float)random.NextDouble(), Y = (float)random.NextDouble(), Size = 0.7F + (float)random.NextDouble() * 1.7F, Phase = (float)random.NextDouble() * 6.28F, Speed = 0.3F + (float)random.NextDouble() * 0.7F });
            }
            animation = new Timer();
            animation.Interval = 48;
            animation.Tick += delegate { tick += 0.035F; Invalidate(); };
            animation.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = ClientRectangle;
            if (rect.Width < 1 || rect.Height < 1) return;
            Color bg1 = Theme.Light ? Color.FromArgb(245, 245, 251) : Color.FromArgb(9, 9, 15);
            Color bg2 = Theme.Light ? Color.FromArgb(229, 228, 240) : Color.FromArgb(18, 17, 29);
            using (LinearGradientBrush bg = new LinearGradientBrush(rect, bg1, bg2, 35F)) g.FillRectangle(bg, rect);

            RectangleF glowRect = new RectangleF(Width * 0.62F, -Height * 0.55F, Width * 0.72F, Height * 1.2F);
            using (PathGradientBrush glow = new PathGradientBrush(CreateEllipsePoints(glowRect)))
            {
                glow.CenterColor = Theme.Light ? Color.FromArgb(40, 110, 94, 184) : Color.FromArgb(44, 137, 113, 222);
                Color[] edgeColors = new Color[16];
                for (int i = 0; i < edgeColors.Length; i++) edgeColors[i] = Color.FromArgb(0, bg1);
                glow.SurroundColors = edgeColors;
                g.FillEllipse(glow, glowRect);
            }

            foreach (Star star in stars)
            {
                float alpha = 0.24F + 0.58F * (0.5F + 0.5F * (float)Math.Sin(tick * star.Speed + star.Phase));
                int a = (int)(alpha * (Theme.Light ? 120 : 210));
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(a, Theme.Light ? Color.FromArgb(87, 82, 122) : Color.FromArgb(230, 226, 255))))
                    g.FillEllipse(brush, star.X * Width, star.Y * Height, star.Size, star.Size);
            }

            if (((int)(tick * 10)) % 97 < 4)
            {
                float x = (tick * 52F) % Math.Max(1, Width);
                using (Pen trail = new Pen(Color.FromArgb(Theme.Light ? 90 : 125, Theme.Light ? Color.FromArgb(114, 101, 164) : Color.FromArgb(210, 199, 255)), 1.2F))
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
}
