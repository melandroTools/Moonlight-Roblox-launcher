// Copyright (c) 2026 Melandro. All rights reserved.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal static class AppPreferences
    {
        private sealed class PreferenceRecord
        {
            public bool ReducedMotion;
            public float TextScale = 1F;
            public bool FirstRunCheckShown;
        }

        private static readonly string PreferencesPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MoonlightLauncher", "preferences.json");

        public static bool ReducedMotion { get; set; }
        public static float TextScale { get; set; }
        public static bool FirstRunCheckShown { get; set; }

        static AppPreferences()
        {
            TextScale = 1F;
        }

        public static void Load()
        {
            if (!File.Exists(PreferencesPath)) return;
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                PreferenceRecord record = serializer.Deserialize<PreferenceRecord>(File.ReadAllText(PreferencesPath, Encoding.UTF8));
                if (record == null) return;
                ReducedMotion = record.ReducedMotion;
                TextScale = record.TextScale < 0.85F || record.TextScale > 1.15F ? 1F : record.TextScale;
                FirstRunCheckShown = record.FirstRunCheckShown;
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Could not read preferences: " + ex);
                ReducedMotion = false;
                TextScale = 1F;
                FirstRunCheckShown = false;
            }
        }

        public static void Save()
        {
            try
            {
                string folder = Path.GetDirectoryName(PreferencesPath);
                Directory.CreateDirectory(folder);
                PreferenceRecord record = new PreferenceRecord
                {
                    ReducedMotion = ReducedMotion,
                    TextScale = TextScale,
                    FirstRunCheckShown = FirstRunCheckShown
                };
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                File.WriteAllText(PreferencesPath, serializer.Serialize(record), new UTF8Encoding(false));
            }
            catch (Exception ex) { Diagnostics.Write("Could not save preferences: " + ex); }
        }

        public static void ApplyTextScale(Control root)
        {
            if (root == null || Math.Abs(TextScale - 1F) < 0.01F) return;
            ApplyTextScaleRecursive(root);
        }

        private static void ApplyTextScaleRecursive(Control control)
        {
            try
            {
                Font current = control.Font;
                control.Font = new Font(current.FontFamily, Math.Max(6F, current.Size * TextScale), current.Style, GraphicsUnit.Point);
            }
            catch { }
            foreach (Control child in control.Controls) ApplyTextScaleRecursive(child);
        }
    }

    internal sealed class RobloxClientInfo
    {
        public string DirectoryPath;
        public string VersionName;
        public string ConfigFilePath;
    }

    internal static class RobloxClientLocator
    {
        public static RobloxClientInfo FindLatest()
        {
            string versionsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
            DirectoryInfo newest = null;
            try
            {
                if (!Directory.Exists(versionsPath)) return null;
                foreach (string path in Directory.GetDirectories(versionsPath, "version-*"))
                {
                    if (!File.Exists(Path.Combine(path, "RobloxPlayerBeta.exe"))) continue;
                    DirectoryInfo candidate = new DirectoryInfo(path);
                    if (newest == null || candidate.LastWriteTimeUtc > newest.LastWriteTimeUtc) newest = candidate;
                }
            }
            catch (Exception ex) { Diagnostics.Write("Roblox client detection failed: " + ex); }
            if (newest == null) return null;
            return new RobloxClientInfo
            {
                DirectoryPath = newest.FullName,
                VersionName = newest.Name,
                ConfigFilePath = Path.Combine(newest.FullName, "ClientSettings", "ClientAppSettings.json")
            };
        }
    }

    internal sealed class DiagnosticItem
    {
        public string Name;
        public string State;
        public string Detail;

        public DiagnosticItem(string name, string state, string detail)
        {
            Name = name;
            State = state;
            Detail = detail;
        }
    }

    internal static class LocalDiagnostics
    {
        public static List<DiagnosticItem> Collect()
        {
            List<DiagnosticItem> items = new List<DiagnosticItem>();
            RobloxClientInfo client = RobloxClientLocator.FindLatest();
            if (client == null)
            {
                items.Add(new DiagnosticItem("Roblox desktop client", "FIX", "Not found. Install Roblox from roblox.com, then run this check again."));
                items.Add(new DiagnosticItem("Graphics settings", "WAIT", "Unavailable until the official desktop client is installed."));
            }
            else
            {
                items.Add(new DiagnosticItem("Roblox desktop client", "READY", "Found the official client (" + client.VersionName + ")."));
                if (!File.Exists(client.ConfigFilePath))
                {
                    items.Add(new DiagnosticItem("Graphics settings", "READY", "No override file exists yet. Moonlight creates it only when you apply settings."));
                }
                else
                {
                    try
                    {
                        JavaScriptSerializer serializer = new JavaScriptSerializer();
                        serializer.MaxJsonLength = 1024 * 1024;
                        serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(client.ConfigFilePath, Encoding.UTF8));
                        items.Add(new DiagnosticItem("Graphics settings", "READY", "The current local settings file contains valid JSON."));
                    }
                    catch
                    {
                        items.Add(new DiagnosticItem("Graphics settings", "FIX", "The local settings file is invalid JSON. Use Restore original in Graphics Studio if needed."));
                    }
                }
            }

            string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoonlightLauncher");
            string backupFolder = Path.Combine(dataFolder, "RobloxBackups");
            int backupCount = 0;
            try
            {
                if (Directory.Exists(backupFolder))
                    backupCount = Directory.GetFiles(backupFolder, "ClientAppSettings-*").Length;
            }
            catch { }
            items.Add(new DiagnosticItem("Settings backup", backupCount > 0 ? "READY" : "NOTE",
                backupCount > 0 ? "A restore point is available." : "Moonlight creates a local restore point before the first settings change."));
            items.Add(new DiagnosticItem("Account sign-in", "INFO", "Sign-in opens Roblox in your browser. Moonlight does not read passwords, cookies, or session tokens."));
            items.Add(new DiagnosticItem("Account linking", "INFO", "In-app linking needs a registered Roblox OAuth client ID; none is configured in this build."));
            return items;
        }

        public static string BuildReport()
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine("Moonlight setup report");
            report.AppendLine("App version: " + Assembly.GetExecutingAssembly().GetName().Version);
            report.AppendLine("Windows: " + Environment.OSVersion.VersionString);
            report.AppendLine("Collected: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();
            foreach (DiagnosticItem item in Collect())
                report.AppendLine(item.State + "  " + item.Name + " — " + item.Detail);
            report.AppendLine();
            report.AppendLine("This report omits account credentials, cookies, tokens, and full local file paths.");
            return report.ToString();
        }
    }

    internal sealed class UpdateManifest
    {
        public string Version { get; set; }
        public string Notes { get; set; }
        public string ExeUrl { get; set; }
        public string ExeSha256 { get; set; }
        public string ZipUrl { get; set; }
        public string ZipSha256 { get; set; }
    }

    internal sealed class ControlCenterForm : Form
    {
        private const string ManifestUrl = "https://raw.githubusercontent.com/melandroTools/Moonlight-Roblox-launcher/main/updates/latest.json";
        private readonly TextBox reportBox;
        private readonly Label checkStatus;
        private readonly Label preferenceStatus;
        private readonly Label updateStatus;
        private readonly TextBox releaseNotes;
        private readonly Button downloadExeButton;
        private readonly Button downloadZipButton;
        private readonly Button checkUpdateButton;
        private readonly CheckBox reduceMotionBox;
        private readonly ComboBox textScaleBox;
        private UpdateManifest latestManifest;
        private WebClient manifestClient;
        private WebClient downloadClient;
        private string pendingDownloadPath;
        private string pendingDownloadHash;

        public ControlCenterForm()
        {
            Text = "Moonlight — Control center";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(870, 740);
            ClientSize = new Size(890, 760);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Theme.Background;
            body.AutoScroll = true;
            Controls.Add(body);

            Panel diagnosticsCard = CreateCard();
            diagnosticsCard.Location = new Point(22, 16);
            diagnosticsCard.Size = new Size(820, 176);
            diagnosticsCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            body.Controls.Add(diagnosticsCard);

            Label diagnosticsTitle = MakeLabel("Setup check", 11F, FontStyle.Bold, Theme.Text);
            diagnosticsTitle.Location = new Point(18, 13);
            diagnosticsTitle.Size = new Size(300, 24);
            diagnosticsCard.Controls.Add(diagnosticsTitle);
            Button refresh = CreateButton("Run check", ButtonKind.Secondary);
            refresh.Location = new Point(676, 10);
            refresh.Size = new Size(124, 34);
            refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            refresh.Click += delegate { RefreshDiagnostics(); };
            diagnosticsCard.Controls.Add(refresh);

            reportBox = new TextBox();
            reportBox.Multiline = true;
            reportBox.ReadOnly = true;
            reportBox.ScrollBars = ScrollBars.Vertical;
            reportBox.BackColor = Theme.Input;
            reportBox.ForeColor = Theme.Muted;
            reportBox.BorderStyle = BorderStyle.FixedSingle;
            reportBox.Location = new Point(18, 49);
            reportBox.Size = new Size(780, 76);
            reportBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            reportBox.AccessibleName = "Local setup check results";
            diagnosticsCard.Controls.Add(reportBox);
            Button copyReport = CreateButton("Copy report", ButtonKind.Quiet);
            copyReport.Location = new Point(18, 134);
            copyReport.Size = new Size(118, 32);
            copyReport.Click += delegate { CopyDiagnostics(); };
            diagnosticsCard.Controls.Add(copyReport);
            checkStatus = MakeLabel("The report excludes credentials and full local paths.", 8F, FontStyle.Regular, Theme.Soft);
            checkStatus.Location = new Point(148, 140);
            checkStatus.Size = new Size(640, 20);
            diagnosticsCard.Controls.Add(checkStatus);

            Panel preferencesCard = CreateCard();
            preferencesCard.Location = new Point(22, 206);
            preferencesCard.Size = new Size(820, 133);
            preferencesCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            body.Controls.Add(preferencesCard);
            Label preferencesTitle = MakeLabel("Appearance & motion", 11F, FontStyle.Bold, Theme.Text);
            preferencesTitle.Location = new Point(18, 13);
            preferencesTitle.Size = new Size(330, 24);
            preferencesCard.Controls.Add(preferencesTitle);

            reduceMotionBox = new CheckBox();
            reduceMotionBox.Text = "Reduce animation and movement";
            reduceMotionBox.Checked = AppPreferences.ReducedMotion;
            reduceMotionBox.ForeColor = Theme.Text;
            reduceMotionBox.BackColor = Color.Transparent;
            reduceMotionBox.AutoSize = true;
            reduceMotionBox.Location = new Point(20, 50);
            reduceMotionBox.AccessibleName = "Reduce motion";
            reduceMotionBox.CheckedChanged += delegate { SavePreferences(); };
            preferencesCard.Controls.Add(reduceMotionBox);

            Label textScaleLabel = MakeLabel("Text size", 8.5F, FontStyle.Bold, Theme.Muted);
            textScaleLabel.Location = new Point(450, 46);
            textScaleLabel.Size = new Size(90, 26);
            preferencesCard.Controls.Add(textScaleLabel);
            textScaleBox = new ComboBox();
            textScaleBox.DropDownStyle = ComboBoxStyle.DropDownList;
            textScaleBox.Items.Add("Compact");
            textScaleBox.Items.Add("Standard");
            textScaleBox.Items.Add("Larger");
            textScaleBox.SelectedIndex = AppPreferences.TextScale < 0.95F ? 0 : (AppPreferences.TextScale > 1.04F ? 2 : 1);
            textScaleBox.Location = new Point(542, 43);
            textScaleBox.Size = new Size(150, 30);
            textScaleBox.BackColor = Theme.Input;
            textScaleBox.ForeColor = Theme.Text;
            textScaleBox.AccessibleName = "Text size";
            textScaleBox.SelectedIndexChanged += delegate { SavePreferences(); };
            preferencesCard.Controls.Add(textScaleBox);
            preferenceStatus = MakeLabel("Saved on this PC. Restart Moonlight to apply these preferences.", 8F, FontStyle.Regular, Theme.Soft);
            preferenceStatus.Location = new Point(20, 91);
            preferenceStatus.Size = new Size(750, 22);
            preferencesCard.Controls.Add(preferenceStatus);

            Panel accountCard = CreateCard();
            accountCard.Location = new Point(22, 353);
            accountCard.Size = new Size(820, 100);
            accountCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            body.Controls.Add(accountCard);
            Label accountTitle = MakeLabel("Roblox account", 11F, FontStyle.Bold, Theme.Text);
            accountTitle.Location = new Point(18, 13);
            accountTitle.Size = new Size(260, 24);
            accountCard.Controls.Add(accountTitle);
            Label accountDescription = MakeLabel("Sign-in stays on roblox.com. Moonlight does not inspect browser sessions. In-app linking can be enabled after an OAuth client ID is registered.", 8F, FontStyle.Regular, Theme.Muted);
            accountDescription.Location = new Point(20, 45);
            accountDescription.Size = new Size(610, 40);
            accountDescription.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            accountCard.Controls.Add(accountDescription);
            Button openSignIn = CreateButton("Open Roblox", ButtonKind.Secondary);
            openSignIn.Location = new Point(670, 38);
            openSignIn.Size = new Size(130, 36);
            openSignIn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            openSignIn.Click += delegate { OpenOfficialLogin(); };
            accountCard.Controls.Add(openSignIn);

            Panel updatesCard = CreateCard();
            updatesCard.Location = new Point(22, 467);
            updatesCard.Size = new Size(820, 208);
            updatesCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            body.Controls.Add(updatesCard);
            Label updatesTitle = MakeLabel("Verified updates", 11F, FontStyle.Bold, Theme.Text);
            updatesTitle.Location = new Point(18, 13);
            updatesTitle.Size = new Size(260, 24);
            updatesCard.Controls.Add(updatesTitle);
            Label currentVersion = MakeLabel("Installed version · " + Assembly.GetExecutingAssembly().GetName().Version, 8F, FontStyle.Regular, Theme.Soft);
            currentVersion.Location = new Point(20, 40);
            currentVersion.Size = new Size(280, 18);
            updatesCard.Controls.Add(currentVersion);
            updateStatus = MakeLabel("Check for an update to see release notes and verified downloads.", 8.5F, FontStyle.Regular, Theme.Muted);
            updateStatus.Location = new Point(305, 40);
            updateStatus.Size = new Size(485, 18);
            updateStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            updatesCard.Controls.Add(updateStatus);

            releaseNotes = new TextBox();
            releaseNotes.Multiline = true;
            releaseNotes.ReadOnly = true;
            releaseNotes.ScrollBars = ScrollBars.Vertical;
            releaseNotes.BackColor = Theme.Input;
            releaseNotes.ForeColor = Theme.Muted;
            releaseNotes.BorderStyle = BorderStyle.FixedSingle;
            releaseNotes.Location = new Point(18, 66);
            releaseNotes.Size = new Size(780, 70);
            releaseNotes.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            releaseNotes.Text = "Updates are downloaded from the Moonlight repository and checked against SHA-256 before you keep them. Moonlight never runs an update automatically.";
            updatesCard.Controls.Add(releaseNotes);

            checkUpdateButton = CreateButton("Check updates", ButtonKind.Primary);
            checkUpdateButton.Location = new Point(18, 153);
            checkUpdateButton.Size = new Size(142, 38);
            checkUpdateButton.Click += delegate { CheckForUpdates(); };
            updatesCard.Controls.Add(checkUpdateButton);
            downloadExeButton = CreateButton("Verified EXE", ButtonKind.Secondary);
            downloadExeButton.Location = new Point(172, 153);
            downloadExeButton.Size = new Size(142, 38);
            downloadExeButton.Enabled = false;
            downloadExeButton.Click += delegate
            {
                if (latestManifest != null) DownloadVerified(latestManifest.ExeUrl, latestManifest.ExeSha256, "Moonlight-" + latestManifest.Version + ".exe");
            };
            updatesCard.Controls.Add(downloadExeButton);
            downloadZipButton = CreateButton("Verified ZIP", ButtonKind.Secondary);
            downloadZipButton.Location = new Point(326, 153);
            downloadZipButton.Size = new Size(142, 38);
            downloadZipButton.Enabled = false;
            downloadZipButton.Click += delegate
            {
                if (latestManifest != null) DownloadVerified(latestManifest.ZipUrl, latestManifest.ZipSha256, "Moonlight-" + latestManifest.Version + ".zip");
            };
            updatesCard.Controls.Add(downloadZipButton);
            Label checksumNote = MakeLabel("SHA-256 checked · no automatic install", 7.6F, FontStyle.Regular, Theme.Soft);
            checksumNote.Location = new Point(484, 162);
            checksumNote.Size = new Size(300, 20);
            checksumNote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            updatesCard.Controls.Add(checksumNote);

            BuildTitleBar();
            RefreshDiagnostics();
            AppPreferences.ApplyTextScale(this);
            FormClosing += delegate
            {
                if (manifestClient != null) manifestClient.CancelAsync();
                if (downloadClient != null) downloadClient.CancelAsync();
            };
        }

        private void BuildTitleBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 64;
            bar.BackColor = Color.FromArgb(8, 11, 16);
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen line = new Pen(Theme.Border)) e.Graphics.DrawLine(line, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };
            MoonLogo logo = new MoonLogo();
            logo.Location = new Point(18, 10);
            logo.Size = new Size(42, 42);
            bar.Controls.Add(logo);
            Label title = MakeLabel("MOONLIGHT CONTROL CENTER", 10F, FontStyle.Bold, Theme.Text);
            title.Location = new Point(72, 12);
            title.Size = new Size(330, 20);
            bar.Controls.Add(title);
            Label subtitle = MakeLabel("Setup · preferences · updates", 8F, FontStyle.Regular, Theme.Soft);
            subtitle.Location = new Point(72, 34);
            subtitle.Size = new Size(280, 17);
            bar.Controls.Add(subtitle);
            Button close = CreateButton("×", ButtonKind.Quiet);
            close.Font = new Font("Segoe UI", 13F, FontStyle.Regular, GraphicsUnit.Point);
            close.Size = new Size(38, 34);
            close.Location = new Point(ClientSize.Width - 52, 15);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Click += delegate { Close(); };
            bar.Controls.Add(close);
            Controls.Add(bar);
            bar.BringToFront();
        }

        private Panel CreateCard()
        {
            Panel card = new Panel();
            card.BackColor = Theme.Card;
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, card.Width - 1), Math.Max(1, card.Height - 1));
                using (GraphicsPath shape = MoonForm.RoundedRectangle(bounds, 14))
                using (LinearGradientBrush fill = new LinearGradientBrush(bounds, Color.FromArgb(18, 26, 38), Theme.Card, 75F))
                using (Pen edge = new Pen(Theme.Border))
                {
                    e.Graphics.FillPath(fill, shape);
                    e.Graphics.DrawPath(edge, shape);
                }
            };
            return card;
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = new Font("Segoe UI", size, style, GraphicsUnit.Point);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoEllipsis = true;
            return label;
        }

        private Button CreateButton(string text, ButtonKind kind)
        {
            MoonButton button = new MoonButton(text, kind);
            button.Font = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
            button.Cursor = Cursors.Hand;
            return button;
        }

        private void RefreshDiagnostics()
        {
            List<DiagnosticItem> items = LocalDiagnostics.Collect();
            StringBuilder text = new StringBuilder();
            foreach (DiagnosticItem item in items)
                text.AppendLine("[" + item.State + "] " + item.Name + " · " + item.Detail);
            reportBox.Text = text.ToString().TrimEnd();
            checkStatus.Text = "Checked " + DateTime.Now.ToString("h:mm tt") + " · report contains no full paths.";
        }

        private void CopyDiagnostics()
        {
            try
            {
                Clipboard.SetText(LocalDiagnostics.BuildReport());
                checkStatus.Text = "Setup report copied. It omits credentials and full local paths.";
                checkStatus.ForeColor = Theme.Mint;
            }
            catch (Exception ex)
            {
                checkStatus.Text = "Couldn't use the clipboard: " + ex.Message;
                checkStatus.ForeColor = Color.FromArgb(235, 190, 190);
            }
        }

        private void SavePreferences()
        {
            if (reduceMotionBox == null || textScaleBox == null) return;
            AppPreferences.ReducedMotion = reduceMotionBox.Checked;
            AppPreferences.TextScale = textScaleBox.SelectedIndex == 0 ? 0.9F : (textScaleBox.SelectedIndex == 2 ? 1.08F : 1F);
            AppPreferences.Save();
            preferenceStatus.ForeColor = Theme.Muted;
            preferenceStatus.Text = "Saved on this PC. Restart Moonlight to apply these preferences.";
        }

        private void OpenOfficialLogin()
        {
            try { Process.Start(new ProcessStartInfo("https://www.roblox.com/login") { UseShellExecute = true }); }
            catch (Exception ex)
            {
                updateStatus.Text = "Could not open the browser: " + ex.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
            }
        }

        private void CheckForUpdates()
        {
            if (manifestClient != null) manifestClient.CancelAsync();
            latestManifest = null;
            downloadExeButton.Enabled = false;
            downloadZipButton.Enabled = false;
            checkUpdateButton.Enabled = false;
            updateStatus.Text = "Checking the Moonlight update manifest…";
            updateStatus.ForeColor = Theme.Muted;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                manifestClient = new WebClient();
                manifestClient.DownloadStringCompleted += ManifestDownloaded;
                manifestClient.DownloadStringAsync(new Uri(ManifestUrl));
            }
            catch (Exception ex)
            {
                checkUpdateButton.Enabled = true;
                updateStatus.Text = "Update check could not start: " + ex.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
            }
        }

        private void ManifestDownloaded(object sender, DownloadStringCompletedEventArgs e)
        {
            WebClient client = sender as WebClient;
            if (client != null)
            {
                client.DownloadStringCompleted -= ManifestDownloaded;
                client.Dispose();
                if (manifestClient == client) manifestClient = null;
            }
            checkUpdateButton.Enabled = true;
            if (e.Cancelled) return;
            if (e.Error != null)
            {
                updateStatus.Text = "Update check failed: " + e.Error.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
                return;
            }
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                latestManifest = serializer.Deserialize<UpdateManifest>(e.Result);
                Version remoteVersion;
                Version localVersion = Assembly.GetExecutingAssembly().GetName().Version;
                if (latestManifest == null || !Version.TryParse(latestManifest.Version, out remoteVersion))
                    throw new InvalidDataException("The update manifest does not contain a valid version.");
                releaseNotes.Text = String.IsNullOrWhiteSpace(latestManifest.Notes) ? "No release notes were provided." : latestManifest.Notes;
                if (remoteVersion <= localVersion)
                {
                    latestManifest = null;
                    updateStatus.Text = "You're up to date · latest public build is " + remoteVersion + ".";
                    updateStatus.ForeColor = Theme.Mint;
                    return;
                }
                if (!IsValidDownload(latestManifest.ExeUrl, latestManifest.ExeSha256) || !IsValidDownload(latestManifest.ZipUrl, latestManifest.ZipSha256))
                    throw new InvalidDataException("The manifest has an invalid download URL or SHA-256 value.");
                updateStatus.Text = "Version " + remoteVersion + " is available. Verify the file after downloading.";
                updateStatus.ForeColor = Theme.AccentDeep;
                downloadExeButton.Enabled = true;
                downloadZipButton.Enabled = true;
            }
            catch (Exception ex)
            {
                latestManifest = null;
                updateStatus.Text = "Update manifest could not be verified: " + ex.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
            }
        }

        private bool IsValidDownload(string url, string hash)
        {
            Uri parsed;
            if (!Uri.TryCreate(url, UriKind.Absolute, out parsed) || parsed.Scheme != Uri.UriSchemeHttps || parsed.Host != "github.com") return false;
            string prefix = "/melandroTools/Moonlight-Roblox-launcher/raw/refs/heads/main/downloads/";
            return parsed.AbsolutePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && (parsed.AbsolutePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || parsed.AbsolutePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                && Regex.IsMatch(hash ?? "", "^[A-Fa-f0-9]{64}$");
        }

        private void DownloadVerified(string url, string hash, string suggestedName)
        {
            Uri uri;
            if (!IsValidDownload(url, hash) || !Uri.TryCreate(url, UriKind.Absolute, out uri)
                || !uri.AbsolutePath.EndsWith(Path.GetExtension(suggestedName), StringComparison.OrdinalIgnoreCase))
            {
                updateStatus.Text = "The download link failed the security check.";
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
                return;
            }
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.FileName = suggestedName;
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                dialog.Filter = suggestedName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? "Windows application (*.exe)|*.exe" : "ZIP archive (*.zip)|*.zip";
                dialog.OverwritePrompt = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                pendingDownloadPath = dialog.FileName;
            }
            pendingDownloadHash = hash;
            checkUpdateButton.Enabled = false;
            downloadExeButton.Enabled = false;
            downloadZipButton.Enabled = false;
            updateStatus.Text = "Downloading and verifying " + Path.GetFileName(pendingDownloadPath) + "…";
            updateStatus.ForeColor = Theme.Muted;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                downloadClient = new WebClient();
                downloadClient.DownloadFileCompleted += DownloadCompleted;
                downloadClient.DownloadFileAsync(uri, pendingDownloadPath);
            }
            catch (Exception ex)
            {
                checkUpdateButton.Enabled = true;
                DeletePartialDownload();
                updateStatus.Text = "Download could not start: " + ex.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
            }
        }

        private void DownloadCompleted(object sender, System.ComponentModel.AsyncCompletedEventArgs e)
        {
            WebClient client = sender as WebClient;
            if (client != null)
            {
                client.DownloadFileCompleted -= DownloadCompleted;
                client.Dispose();
                if (downloadClient == client) downloadClient = null;
            }
            checkUpdateButton.Enabled = true;
            if (e.Cancelled || e.Error != null)
            {
                DeletePartialDownload();
                updateStatus.Text = e.Error == null ? "Download cancelled." : "Download failed: " + e.Error.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
                return;
            }
            try
            {
                string actual;
                using (SHA256 algorithm = SHA256.Create())
                using (FileStream stream = File.OpenRead(pendingDownloadPath))
                    actual = BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (!actual.Equals(pendingDownloadHash, StringComparison.OrdinalIgnoreCase))
                {
                    DeletePartialDownload();
                    throw new InvalidDataException("SHA-256 did not match the published manifest; the downloaded file was removed.");
                }
                updateStatus.Text = "Verified SHA-256 · saved " + Path.GetFileName(pendingDownloadPath) + ". Open it yourself when ready.";
                updateStatus.ForeColor = Theme.Mint;
            }
            catch (Exception ex)
            {
                updateStatus.Text = "Could not verify the download: " + ex.Message;
                updateStatus.ForeColor = Color.FromArgb(235, 190, 190);
            }
            finally
            {
                pendingDownloadPath = null;
                pendingDownloadHash = null;
            }
        }

        private void DeletePartialDownload()
        {
            try { if (!String.IsNullOrEmpty(pendingDownloadPath) && File.Exists(pendingDownloadPath)) File.Delete(pendingDownloadPath); }
            catch { }
        }
    }
}

