// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - Home, Library, Graphics, FastFlags and Settings pages.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal static class PageParts
    {
        public static Label Header(Control parent, string eyebrow, string title, string subtitle, out Label subtitleLabel)
        {
            Label e = Ui.Label(eyebrow.ToUpperInvariant(), 8.5F, FontStyle.Bold, Theme.Accent);
            e.SetBounds(4, 0, 400, 16);
            parent.Controls.Add(e);
            Label t = Ui.Label(title, 22F, FontStyle.Bold, Theme.Text);
            t.SetBounds(3, 16, 700, 38);
            parent.Controls.Add(t);
            subtitleLabel = Ui.Label(subtitle, 9.5F, FontStyle.Regular, Theme.Muted);
            subtitleLabel.SetBounds(4, 54, 900, 20);
            parent.Controls.Add(subtitleLabel);
            return t;
        }

        public static PlaceRow Row(MainForm shell, GameEntry entry, Action<GameEntry> chosen)
        {
            PlaceRow row = new PlaceRow(entry);
            row.Chosen += delegate { if (chosen != null) chosen(entry); };
            row.PlayClicked += delegate { shell.Launch(entry.Id, entry.Name, true); };
            return row;
        }

        public static string Greeting()
        {
            int hour = DateTime.Now.Hour;
            if (hour < 5) return "Night owl mode";
            if (hour < 12) return "Good morning";
            if (hour < 18) return "Good afternoon";
            return "Good evening";
        }

        public static string NameFor(MainForm shell, string id)
        {
            GameEntry favorite = shell.Games.FindFavorite(id);
            if (favorite != null) return favorite.Name;
            foreach (GameEntry entry in shell.Games.Recent) if (entry.Id == id) return entry.Name;
            return "Experience " + id;
        }
    }

    // ---------------------------------------------------------------- Home

    internal sealed class HomePage : PageBase
    {
        private readonly GlassCard hero;
        private readonly Label eyebrow;
        private readonly Label title;
        private readonly Label validation;
        private readonly GlassField field;
        private readonly MoonButton playButton;
        private readonly MoonButton openButton;
        private readonly MoonButton copyButton;
        private readonly MoonButton saveButton;
        private readonly StatTile clientTile;
        private readonly StatTile overridesTile;
        private readonly StatTile runningTile;
        private readonly StatTile backupTile;
        private readonly GlassCard recentCard;
        private readonly GlassCard favoritesCard;
        private readonly Label recentTitle;
        private readonly Label favoritesTitle;
        private readonly RowHost recentHost;
        private readonly RowHost favoritesHost;
        private string validId = "";

        public HomePage(MainForm shell) : base(shell)
        {
            hero = new GlassCard();
            hero.Radius = 28;
            hero.Lift = 0.7F;
            hero.TintAccent = true;
            hero.AnimatedRim = true;
            Controls.Add(hero);
            eyebrow = Ui.Label(PageParts.Greeting().ToUpperInvariant(), 8.5F, FontStyle.Bold, Theme.Accent);
            hero.Controls.Add(eyebrow);
            title = Ui.Label("Where to next?", 24F, FontStyle.Bold, Theme.Text);
            hero.Controls.Add(title);
            validation = Ui.Label("", 9F, FontStyle.Regular, Theme.Muted);
            validation.TextAlign = ContentAlignment.MiddleRight;
            hero.Controls.Add(validation);

            field = new GlassField();
            field.Cue = "Paste a place ID or a roblox.com/games link";
            field.Input.AccessibleName = "Experience place ID or link";
            field.Input.TextChanged += delegate { OnInputChanged(); };
            field.Input.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter && playButton.Enabled) { e.SuppressKeyPress = true; Play(AppPreferences.PlayInApp); }
            };
            hero.Controls.Add(field);

            playButton = Ui.Button("Play in Roblox", ButtonKind.Primary, 172, 42);
            playButton.Click += delegate { Play(true); };
            openButton = Ui.Button("Open page", ButtonKind.Secondary, 118, 42);
            openButton.Click += delegate { Play(false); };
            copyButton = Ui.Button("Copy link", ButtonKind.Secondary, 110, 42);
            copyButton.Click += delegate { CopyLink(); };
            saveButton = Ui.Button("Save to library", ButtonKind.Quiet, 146, 42);
            saveButton.Click += delegate { SaveFavorite(); };
            hero.Controls.Add(playButton);
            hero.Controls.Add(openButton);
            hero.Controls.Add(copyButton);
            hero.Controls.Add(saveButton);

            // Added before the hero so the hero sits on top in z-order; the list
            // cards must never cover the hero buttons or the stat tiles.
            recentCard = new GlassCard();
            recentCard.Radius = 22;
            Controls.Add(recentCard);
            favoritesCard = new GlassCard();
            favoritesCard.Radius = 22;
            Controls.Add(favoritesCard);
            recentTitle = Ui.Label("Recent", 11F, FontStyle.Bold, Theme.Text);
            recentCard.Controls.Add(recentTitle);
            favoritesTitle = Ui.Label("Favorites", 11F, FontStyle.Bold, Theme.Text);
            favoritesCard.Controls.Add(favoritesTitle);
            recentHost = new RowHost();
            recentCard.Controls.Add(recentHost);
            favoritesHost = new RowHost();
            favoritesCard.Controls.Add(favoritesHost);

            // The stat tiles are added after the two list cards, so lift them above
            // the cards in z-order; otherwise the cards cover the tiles and clip the hero.
            clientTile = NewTile("Roblox client");
            overridesTile = NewTile("FastFlag overrides");
            runningTile = NewTile("Roblox status");
            backupTile = NewTile("Restore point");
            // Pull the tiles back under the hero.
            Controls.SetChildIndex(clientTile, 1);
            Controls.SetChildIndex(overridesTile, 2);
            Controls.SetChildIndex(runningTile, 3);
            Controls.SetChildIndex(backupTile, 4);

            Shell.Games.Changed += delegate { if (Visible) FillLists(); };
            Resize += delegate { LayoutPage(); };
            OnInputChanged();
        }

        private StatTile NewTile(string caption)
        {
            StatTile tile = new StatTile();
            tile.Caption = caption;
            Controls.Add(tile);
            return tile;
        }

        private void LayoutPage()
        {
            int w = Width;
            int h = Height;
            hero.SetBounds(0, 0, w, 202);
            eyebrow.SetBounds(28, 20, w - 56, 16);
            title.SetBounds(26, 36, Math.Max(200, w - 420), 40);
            validation.SetBounds(Math.Max(240, w - 28 - 380), 48, 380, 22);
            field.SetBounds(28, 88, w - 56, 46);
            playButton.Location = new Point(28, 148);
            openButton.Location = new Point(playButton.Right + 10, 148);
            copyButton.Location = new Point(openButton.Right + 10, 148);
            saveButton.Location = new Point(copyButton.Right + 10, 148);

            int gap = 12;
            int tileWidth = (w - gap * 3) / 4;
            StatTile[] tiles = new StatTile[] { clientTile, overridesTile, runningTile, backupTile };
            for (int i = 0; i < tiles.Length; i++) tiles[i].SetBounds(i * (tileWidth + gap), 214, tileWidth, 92);

            int listTop = 318;
            int listHeight = Math.Max(120, h - listTop);
            int half = (w - gap) / 2;
            recentCard.SetBounds(0, listTop, half, listHeight);
            favoritesCard.SetBounds(half + gap, listTop, w - half - gap, listHeight);
            recentTitle.SetBounds(22, 14, 200, 24);
            favoritesTitle.SetBounds(22, 14, 200, 24);
            recentHost.SetBounds(12, 46, recentCard.Width - 24, recentCard.Height - 56);
            favoritesHost.SetBounds(12, 46, favoritesCard.Width - 24, favoritesCard.Height - 56);
        }

        private string lastClipboard = "";

        public void TryFillFromClipboard()
        {
            if (!Visible || field.Input.Text.Trim().Length > 0) return;
            try
            {
                if (!Clipboard.ContainsText()) return;
                string text = Clipboard.GetText().Trim();
                if (text.Length < 6 || text.Length > 300 || text == lastClipboard) return;
                string id;
                string error;
                if (!PlaceParser.TryParse(text, out id, out error)) return;
                lastClipboard = text;
                field.Input.Text = text;
                Shell.SetStatus("Picked up a Roblox link from your clipboard.", StatusKind.Info);
            }
            catch { }
        }

        private void OnInputChanged()
        {
            string id;
            string error;
            string text = field.Input.Text;
            if (PlaceParser.TryParse(text, out id, out error))
            {
                validId = id;
                validation.ForeColor = Theme.Mint;
                validation.Text = "Place " + id + (Shell.Games.IsFavorite(id) ? "  ·  in your library" : "");
            }
            else
            {
                validId = "";
                validation.ForeColor = text.Trim().Length == 0 ? Theme.Muted : Theme.Danger;
                validation.Text = text.Trim().Length == 0 ? "Paste a place ID or link to begin" : error;
            }
            bool ok = validId.Length > 0;
            playButton.Enabled = ok;
            openButton.Enabled = ok;
            copyButton.Enabled = ok;
            saveButton.Enabled = ok;
        }

        private void Play(bool inApp)
        {
            if (validId.Length == 0) return;
            Shell.Launch(validId, PageParts.NameFor(Shell, validId), inApp);
        }

        private void CopyLink()
        {
            if (validId.Length == 0) return;
            try
            {
                Clipboard.SetText(PlaceParser.PageUrl(validId));
                Shell.SetStatus("Experience link copied.", StatusKind.Ok);
            }
            catch (Exception ex) { Shell.SetStatus("Couldn't use the clipboard: " + ex.Message, StatusKind.Error); }
        }

        private void SaveFavorite()
        {
            if (validId.Length == 0) return;
            if (Shell.Games.IsFavorite(validId)) { Shell.SetStatus("That place is already in your library.", StatusKind.Info); return; }
            string name = Dialogs.Prompt(Shell, "Save to library", "Give this experience a name", PageParts.NameFor(Shell, validId));
            if (name == null) return;
            if (Shell.Games.AddFavorite(validId, name)) Shell.SetStatus("Saved \"" + name + "\" to your library.", StatusKind.Ok);
            else Shell.SetStatus("Your library is full (" + GameStore.MaxFavorites + "). Remove one first.", StatusKind.Warn);
            OnInputChanged();
        }

        public override void OnShown()
        {
            eyebrow.Text = PageParts.Greeting().ToUpperInvariant();
            LayoutPage();
            RefreshTiles();
            FillLists();
        }

        private void RefreshTiles()
        {
            Shell.Flags.Refresh();
            if (Shell.Flags.HasClient)
            {
                string version = Shell.Flags.Client.VersionName ?? "";
                if (version.Length > 22) version = version.Substring(0, 22);
                clientTile.Set("Ready", version, Theme.Mint);
            }
            else clientTile.Set("Not found", "Install Roblox from roblox.com", Theme.Warn);

            int active = 0;
            try { active = Shell.Flags.ReadCatalogValues().Count; } catch { }
            int pending = Shell.PendingChangeCount();
            overridesTile.Set(active == 0 ? "None" : active + " active", pending > 0 ? pending + " unsaved in Moonlight" : "Everything is saved", pending > 0 ? Theme.Warn : Theme.Text);

            bool running = Shell.RobloxRunning;
            runningTile.Set(running ? "Running" : "Closed", running ? "Close it before applying" : "Safe to apply changes", running ? Theme.Warn : Theme.Mint);
            bool backup = Shell.Flags.HasBackup;
            backupTile.Set(backup ? "Ready" : "Not yet", backup ? "Restore original is available" : "Created on your first apply", backup ? Theme.Mint : Theme.Muted);
        }

        private void FillLists()
        {
            List<Control> recent = new List<Control>();
            for (int i = 0; i < Shell.Games.Recent.Count && i < 8; i++)
                recent.Add(PageParts.Row(Shell, Shell.Games.Recent[i], delegate(GameEntry entry) { field.Input.Text = entry.Id; }));
            if (recent.Count == 0) recent.Add(Empty("Nothing opened yet", "Places you play will show up here."));
            recentHost.SetRows(recent, true);

            List<Control> favorites = new List<Control>();
            for (int i = 0; i < Shell.Games.Favorites.Count && i < 8; i++)
                favorites.Add(PageParts.Row(Shell, Shell.Games.Favorites[i], delegate(GameEntry entry) { field.Input.Text = entry.Id; }));
            if (favorites.Count == 0) favorites.Add(Empty("No favorites yet", "Use Save to library to keep a place here."));
            favoritesHost.SetRows(favorites, true);
        }

        internal static Control Empty(string title, string hint)
        {
            EmptyRow row = new EmptyRow(title, hint);
            return row;
        }
    }

    internal sealed class EmptyRow : Control
    {
        private readonly string hint;

        public EmptyRow(string title, string hintText)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Text = title;
            hint = hintText;
            Height = 64;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.Quality(e.Graphics);
            using (Font a = Theme.Ui(10F, FontStyle.Bold))
            using (Font b = Theme.Ui(8.5F, FontStyle.Regular))
            using (SolidBrush ba = new SolidBrush(Theme.Muted))
            using (SolidBrush bb = new SolidBrush(Theme.Soft))
            {
                e.Graphics.DrawString(Text, a, ba, 10, 10);
                e.Graphics.DrawString(hint, b, bb, 10, 32);
            }
        }
    }

    // ------------------------------------------------------------- Library

    internal sealed class LibraryPage : PageBase
    {
        private readonly Label subtitle;
        private readonly GlassCard favoritesCard;
        private readonly GlassCard recentCard;
        private readonly Label favoritesTitle;
        private readonly Label recentTitle;
        private readonly GlassField search;
        private readonly RowHost favoritesHost;
        private readonly RowHost recentHost;
        private readonly MoonButton clearRecent;

        public LibraryPage(MainForm shell) : base(shell)
        {
            PageParts.Header(this, "Library", "Your places", "Favorites and recent experiences, stored only on this PC.", out subtitle);
            favoritesCard = new GlassCard();
            favoritesCard.Radius = 22;
            Controls.Add(favoritesCard);
            recentCard = new GlassCard();
            recentCard.Radius = 22;
            Controls.Add(recentCard);
            favoritesTitle = Ui.Label("Favorites", 11F, FontStyle.Bold, Theme.Text);
            favoritesCard.Controls.Add(favoritesTitle);
            recentTitle = Ui.Label("Recent", 11F, FontStyle.Bold, Theme.Text);
            recentCard.Controls.Add(recentTitle);
            search = new GlassField();
            search.Height = 40;
            search.Cue = "Search favorites";
            search.Input.Font = Theme.Ui(10F, FontStyle.Regular);
            search.Input.AccessibleName = "Search favorites";
            search.Input.TextChanged += delegate { FillFavorites(); };
            favoritesCard.Controls.Add(search);
            favoritesHost = new RowHost();
            favoritesCard.Controls.Add(favoritesHost);
            recentHost = new RowHost();
            recentCard.Controls.Add(recentHost);
            clearRecent = Ui.Button("Clear", ButtonKind.Quiet, 80, 32);
            clearRecent.Click += delegate
            {
                if (Shell.Games.Recent.Count == 0) return;
                if (Dialogs.Confirm(Shell, "Clear recent", "Remove all recently opened places from this PC?", "Clear", true))
                    Shell.Games.ClearRecent();
            };
            recentCard.Controls.Add(clearRecent);
            Shell.Games.Changed += delegate { if (Visible) Fill(); };
            Resize += delegate { LayoutPage(); };
        }

        private void LayoutPage()
        {
            int gap = 12;
            int top = 84;
            int height = Math.Max(160, Height - top);
            int leftWidth = (int)((Width - gap) * 0.58F);
            favoritesCard.SetBounds(0, top, leftWidth, height);
            recentCard.SetBounds(leftWidth + gap, top, Width - leftWidth - gap, height);
            favoritesTitle.SetBounds(22, 16, 200, 24);
            search.SetBounds(16, 48, favoritesCard.Width - 32, 40);
            favoritesHost.SetBounds(12, 98, favoritesCard.Width - 24, favoritesCard.Height - 108);
            recentTitle.SetBounds(22, 16, 200, 24);
            clearRecent.Location = new Point(recentCard.Width - 90, 12);
            recentHost.SetBounds(12, 52, recentCard.Width - 24, recentCard.Height - 62);
        }

        public override void OnShown()
        {
            LayoutPage();
            Fill();
        }

        private void Fill()
        {
            FillFavorites();
            FillRecent();
            subtitle.Text = Shell.Games.Favorites.Count + " favorite" + (Shell.Games.Favorites.Count == 1 ? "" : "s") + "  ·  " + Shell.Games.Recent.Count + " recent  ·  stored only on this PC.";
        }

        private void FillFavorites()
        {
            string query = search.Input.Text.Trim();
            List<Control> rows = new List<Control>();
            foreach (GameEntry entry in Shell.Games.Favorites)
            {
                if (query.Length > 0 && entry.Name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) < 0 && entry.Id.IndexOf(query, StringComparison.Ordinal) < 0) continue;
                PlaceRow row = PageParts.Row(Shell, entry, null);
                row.CanRename = true;
                row.CanRemove = true;
                GameEntry captured = entry;
                row.RenameClicked += delegate
                {
                    string name = Dialogs.Prompt(Shell, "Rename favorite", "New name", captured.Name);
                    if (name != null) Shell.Games.Rename(captured.Id, name);
                };
                row.RemoveClicked += delegate
                {
                    Shell.Games.RemoveFavorite(captured.Id);
                    Shell.SetStatus("Removed \"" + captured.Name + "\" from your library.", StatusKind.Info);
                };
                rows.Add(row);
            }
            if (rows.Count == 0)
                rows.Add(HomePage.Empty(query.Length > 0 ? "No matches" : "No favorites yet", query.Length > 0 ? "Try a different name or ID." : "Save a place from Home or the star in Recent."));
            favoritesHost.SetRows(rows, true);
        }

        private void FillRecent()
        {
            List<Control> rows = new List<Control>();
            foreach (GameEntry entry in Shell.Games.Recent)
            {
                PlaceRow row = PageParts.Row(Shell, entry, null);
                row.CanFavorite = true;
                row.IsFavorite = Shell.Games.IsFavorite(entry.Id);
                GameEntry captured = entry;
                row.FavoriteClicked += delegate
                {
                    if (Shell.Games.IsFavorite(captured.Id)) Shell.Games.RemoveFavorite(captured.Id);
                    else if (!Shell.Games.AddFavorite(captured.Id, captured.Name)) Shell.SetStatus("Your library is full. Remove one first.", StatusKind.Warn);
                };
                rows.Add(row);
            }
            if (rows.Count == 0) rows.Add(HomePage.Empty("Nothing opened yet", "Places you play will show up here."));
            recentHost.SetRows(rows, true);
            clearRecent.Visible = Shell.Games.Recent.Count > 0;
        }
    }

    // ------------------------------------------------------------ Graphics

    internal sealed class GraphicsPage : PageBase
    {
        private const string AltEnterKey = "FFlagHandleAltEnterFullscreenManually";
        private const string DpiKey = "DFFlagDisableDPIScale";
        private const string D3dKey = "FFlagDebugGraphicsPreferD3D11";
        private const string VulkanKey = "FFlagDebugGraphicsPreferVulkan";
        private const string OpenGlKey = "FFlagDebugGraphicsPreferOpenGL";
        private const string MsaaKey = "FIntDebugForceMSAASamples";
        private const string TextureOnKey = "DFFlagTextureQualityOverrideEnabled";
        private const string TextureKey = "DFIntTextureQualityOverride";
        private static readonly string[] MsaaValues = new string[] { null, "1", "2", "4", "8" };

        private readonly Label subtitle;
        private readonly List<PresetTile> tiles = new List<PresetTile>();
        private readonly GlassCard switches;
        private readonly MoonToggle altEnter;
        private readonly MoonToggle dpi;
        private readonly SegmentPicker backend;
        private readonly SegmentPicker msaa;
        private readonly SegmentPicker texture;
        private readonly Label[] rowLabels = new Label[5];
        private readonly Label[] rowHints = new Label[5];
        private readonly MoonButton applyButton;
        private readonly MoonButton restoreButton;
        private readonly MoonButton reloadButton;
        private readonly MoonButton guideButton;
        private readonly Label pendingLabel;
        private bool refreshing;

        public GraphicsPage(MainForm shell) : base(shell)
        {
            PageParts.Header(this, "Graphics studio", "Tune your client", "Pick a preset, then fine-tune. Changes apply next time Roblox starts.", out subtitle);

            for (int i = 0; i < FlagPreset.All.Length; i++)
            {
                FlagPreset preset = FlagPreset.All[i];
                PresetTile tile = new PresetTile(preset.Name, preset.Tagline);
                FlagPreset captured = preset;
                tile.Click += delegate { Shell.Pending.ApplyPreset(captured); };
                tiles.Add(tile);
                Controls.Add(tile);
            }
            PresetTile custom = new PresetTile("Custom", "Your own mix");
            custom.Interactive = false;
            custom.Cursor = Cursors.Default;
            tiles.Add(custom);
            Controls.Add(custom);

            switches = new GlassCard();
            switches.Radius = 22;
            Controls.Add(switches);

            string[] labels = new string[] { "Graphics backend", "Antialiasing", "Texture quality", "Alt + Enter full screen", "Disable UI DPI scaling" };
            string[] hints = new string[] { "Which renderer Roblox prefers.", "Sample count for edge smoothing.", "Override the texture detail level.", "Let Roblox handle the shortcut manually.", "Skip Windows display scaling inside Roblox." };
            for (int i = 0; i < 5; i++)
            {
                rowLabels[i] = Ui.Label(labels[i], 10.5F, FontStyle.Bold, Theme.Text);
                rowHints[i] = Ui.Label(hints[i], 8.5F, FontStyle.Regular, Theme.Soft);
                switches.Controls.Add(rowLabels[i]);
                switches.Controls.Add(rowHints[i]);
            }

            backend = new SegmentPicker();
            backend.Items = new string[] { "Default", "Direct3D 11", "Vulkan", "OpenGL" };
            backend.AccessibleName = "Graphics backend override";
            backend.SelectedIndexChanged += delegate { if (!refreshing) SetBackend(backend.SelectedIndex); };
            msaa = new SegmentPicker();
            msaa.Items = new string[] { "Auto", "1x", "2x", "4x", "8x" };
            msaa.AccessibleName = "Antialiasing samples";
            msaa.SelectedIndexChanged += delegate { if (!refreshing) Shell.Pending.Set(MsaaKey, MsaaValues[msaa.SelectedIndex]); };
            texture = new SegmentPicker();
            texture.Items = new string[] { "Auto", "Level 1", "Level 2", "Level 3" };
            texture.AccessibleName = "Texture quality override";
            texture.SelectedIndexChanged += delegate { if (!refreshing) SetTexture(texture.SelectedIndex); };
            altEnter = new MoonToggle();
            altEnter.AccessibleName = "Alt plus Enter fullscreen override";
            altEnter.CheckedChanged += delegate { if (!refreshing) Shell.Pending.Set(AltEnterKey, altEnter.Checked ? "True" : null); };
            dpi = new MoonToggle();
            dpi.AccessibleName = "Disable DPI scaling";
            dpi.CheckedChanged += delegate { if (!refreshing) Shell.Pending.Set(DpiKey, dpi.Checked ? "True" : null); };
            switches.Controls.Add(backend);
            switches.Controls.Add(msaa);
            switches.Controls.Add(texture);
            switches.Controls.Add(altEnter);
            switches.Controls.Add(dpi);

            applyButton = Ui.Button("Preview & apply", ButtonKind.Primary, 180, 44);
            applyButton.Click += delegate { Shell.ApplyPending(); };
            restoreButton = Ui.Button("Restore original", ButtonKind.Secondary, 160, 44);
            restoreButton.Click += delegate { Shell.RestoreOriginal(); };
            reloadButton = Ui.Button("Reload from Roblox", ButtonKind.Quiet, 160, 44);
            reloadButton.Click += delegate { Shell.Reload(); };
            guideButton = Ui.Button("Roblox graphics guide", ButtonKind.Quiet, 190, 44);
            guideButton.Click += delegate { Shell.OpenExternal("https://en.help.roblox.com/hc/en-us/articles/203314310-Graphics-Quality"); };
            pendingLabel = Ui.Label("", 9F, FontStyle.Regular, Theme.Muted);
            pendingLabel.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(applyButton);
            Controls.Add(restoreButton);
            Controls.Add(reloadButton);
            Controls.Add(guideButton);
            Controls.Add(pendingLabel);

            Shell.Pending.Changed += delegate { if (Visible) RefreshFromState(); };
            Resize += delegate { LayoutPage(); };
        }

        private void SetBackend(int index)
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            if (index == 1) { values[D3dKey] = "True"; values[VulkanKey] = "False"; values[OpenGlKey] = "False"; }
            else if (index == 2) { values[VulkanKey] = "True"; values[D3dKey] = "False"; values[OpenGlKey] = "False"; }
            else if (index == 3) { values[OpenGlKey] = "True"; values[D3dKey] = "False"; values[VulkanKey] = "False"; }
            Shell.Pending.SetMany(values, new string[] { D3dKey, VulkanKey, OpenGlKey });
        }

        private void SetTexture(int index)
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            if (index > 0) { values[TextureOnKey] = "True"; values[TextureKey] = index.ToString(); }
            Shell.Pending.SetMany(values, new string[] { TextureOnKey, TextureKey });
        }

        private void LayoutPage()
        {
            int gap = 12;
            int tileWidth = (Width - gap * (tiles.Count - 1)) / tiles.Count;
            for (int i = 0; i < tiles.Count; i++) tiles[i].SetBounds(i * (tileWidth + gap), 84, tileWidth, 78);

            int top = 174;
            int bottomBar = 56;
            switches.SetBounds(0, top, Width, Math.Max(250, Height - top - bottomBar));
            int rowHeight = Math.Max(48, Math.Min(62, (switches.Height - 20) / 5));
            Control[] controls = new Control[] { backend, msaa, texture, altEnter, dpi };
            for (int i = 0; i < 5; i++)
            {
                int y = 10 + i * rowHeight;
                rowLabels[i].SetBounds(26, y + 6, Math.Max(100, Width - 460), 22);
                rowHints[i].SetBounds(26, y + 27, Math.Max(100, Width - 460), 18);
                Control c = controls[i];
                if (c is SegmentPicker)
                {
                    c.Size = new Size(i == 0 ? 400 : 330, 34);
                    c.Location = new Point(switches.Width - c.Width - 24, y + (rowHeight - 34) / 2);
                }
                else c.Location = new Point(switches.Width - c.Width - 24, y + (rowHeight - c.Height) / 2);
            }

            int barTop = Height - 46;
            applyButton.Location = new Point(0, barTop);
            restoreButton.Location = new Point(applyButton.Right + 10, barTop);
            reloadButton.Location = new Point(restoreButton.Right + 6, barTop);
            guideButton.Location = new Point(reloadButton.Right + 2, barTop);
            int labelLeft = guideButton.Right + 10;
            pendingLabel.SetBounds(labelLeft, barTop, Math.Max(60, Width - labelLeft), 44);
        }

        public override void OnShown()
        {
            LayoutPage();
            RefreshFromState();
        }

        private void RefreshFromState()
        {
            refreshing = true;
            FlagState state = Shell.Pending;
            int match = state.MatchingPreset();
            for (int i = 0; i < tiles.Count; i++) tiles[i].Selected = match >= 0 ? i == match : i == tiles.Count - 1;
            foreach (PresetTile tile in tiles) tile.Invalidate(true);

            altEnter.SetCheckedSilently(state.Get(AltEnterKey) == "True");
            dpi.SetCheckedSilently(state.Get(DpiKey) == "True");
            int backendIndex = 0;
            if (state.Get(VulkanKey) == "True") backendIndex = 2;
            else if (state.Get(OpenGlKey) == "True") backendIndex = 3;
            else if (state.Get(D3dKey) == "True") backendIndex = 1;
            backend.SetSelectedSilently(backendIndex);
            int msaaIndex = 0;
            for (int i = 1; i < MsaaValues.Length; i++) if (MsaaValues[i] == state.Get(MsaaKey)) msaaIndex = i;
            msaa.SetSelectedSilently(msaaIndex);
            int textureIndex = 0;
            int parsed;
            if (state.Get(TextureOnKey) == "True" && Int32.TryParse(state.Get(TextureKey), out parsed) && parsed >= 1 && parsed <= 3) textureIndex = parsed;
            texture.SetSelectedSilently(textureIndex);
            refreshing = false;

            Shell.Flags.Refresh();
            subtitle.Text = Shell.Flags.HasClient
                ? "Client " + Shell.Flags.Client.VersionName + "  ·  allowlisted local settings only  ·  applied on the next Roblox launch."
                : "Roblox desktop client not found. Install it from roblox.com, then reopen this page.";
            applyButton.Enabled = Shell.Flags.HasClient;
            restoreButton.Enabled = Shell.Flags.HasClient && Shell.Flags.HasBackup;
            int pending = Shell.PendingChangeCount();
            pendingLabel.Text = pending == 0 ? "No pending changes" : pending + " pending change" + (pending == 1 ? "" : "s");
            pendingLabel.ForeColor = pending == 0 ? Theme.Muted : Theme.Warn;
        }
    }

    // ------------------------------------------------------------ FastFlags

    internal sealed class FlagsPage : PageBase
    {
        private readonly Label subtitle;
        private readonly GlassCard listCard;
        private readonly GlassField search;
        private readonly RowHost host;
        private readonly Dictionary<string, FlagRow> rows = new Dictionary<string, FlagRow>();
        private readonly Dictionary<string, SectionRow> sections = new Dictionary<string, SectionRow>();
        private readonly MoonButton applyButton;
        private readonly MoonButton importButton;
        private readonly MoonButton exportButton;
        private readonly MoonButton profilesButton;
        private readonly MoonButton resetButton;
        private readonly Label pendingLabel;
        private bool refreshing;

        public FlagsPage(MainForm shell) : base(shell)
        {
            PageParts.Header(this, "FastFlags", "Fine-grained control", "Only Roblox's published local-client allowlist appears here. Roblox may ignore overrides.", out subtitle);
            listCard = new GlassCard();
            listCard.Radius = 22;
            Controls.Add(listCard);
            search = new GlassField();
            search.Height = 40;
            search.Cue = "Search allowlisted settings";
            search.Input.Font = Theme.Ui(10F, FontStyle.Regular);
            search.Input.AccessibleName = "Search FastFlag names and descriptions";
            search.Input.TextChanged += delegate { ApplyFilter(); };
            listCard.Controls.Add(search);
            host = new RowHost();
            host.Gap = 0;
            listCard.Controls.Add(host);

            foreach (FlagDefinition definition in FlagCatalog.All)
            {
                if (!sections.ContainsKey(definition.Section)) sections[definition.Section] = new SectionRow(definition.Section);
                FlagRow row = new FlagRow(definition);
                FlagRow captured = row;
                row.ValueChanged += delegate
                {
                    if (refreshing) return;
                    Shell.Pending.Set(captured.Definition.Key, captured.Value);
                };
                rows[definition.Key] = row;
            }

            applyButton = Ui.Button("Preview & apply", ButtonKind.Primary, 170, 44);
            applyButton.Click += delegate { Shell.ApplyPending(); };
            importButton = Ui.Button("Import", ButtonKind.Secondary, 100, 44);
            importButton.Click += delegate { ImportFlags(); };
            exportButton = Ui.Button("Export", ButtonKind.Secondary, 100, 44);
            exportButton.Click += delegate { ExportFlags(); };
            profilesButton = Ui.Button("Profiles", ButtonKind.Secondary, 120, 44);
            profilesButton.Click += delegate { ShowProfiles(); };
            resetButton = Ui.Button("Reset all", ButtonKind.Quiet, 110, 44);
            resetButton.Click += delegate { Shell.Pending.Clear(); Shell.SetStatus("Cleared every override in Moonlight. Apply to write it to Roblox.", StatusKind.Info); };
            pendingLabel = Ui.Label("", 9F, FontStyle.Regular, Theme.Muted);
            pendingLabel.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(applyButton);
            Controls.Add(importButton);
            Controls.Add(exportButton);
            Controls.Add(profilesButton);
            Controls.Add(resetButton);
            Controls.Add(pendingLabel);

            Shell.Pending.Changed += delegate { if (Visible) RefreshFromState(); };
            Resize += delegate { LayoutPage(); };
            ApplyFilter();
        }

        private void LayoutPage()
        {
            int bottomBar = 56;
            listCard.SetBounds(0, 84, Width, Math.Max(200, Height - 84 - bottomBar));
            search.SetBounds(16, 14, listCard.Width - 32, 40);
            host.SetBounds(12, 64, listCard.Width - 24, listCard.Height - 74);
            int barTop = Height - 46;
            applyButton.Location = new Point(0, barTop);
            importButton.Location = new Point(applyButton.Right + 10, barTop);
            exportButton.Location = new Point(importButton.Right + 6, barTop);
            profilesButton.Location = new Point(exportButton.Right + 6, barTop);
            resetButton.Location = new Point(profilesButton.Right + 6, barTop);
            int labelLeft = resetButton.Right + 10;
            pendingLabel.SetBounds(labelLeft, barTop, Math.Max(60, Width - labelLeft), 44);
        }

        public override void OnShown()
        {
            LayoutPage();
            RefreshFromState();
        }

        private void ApplyFilter()
        {
            string query = search.Input.Text.Trim();
            List<Control> visible = new List<Control>();
            string lastSection = null;
            foreach (FlagDefinition definition in FlagCatalog.All)
            {
                if (query.Length > 0
                    && definition.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && definition.Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (definition.Section != lastSection)
                {
                    visible.Add(sections[definition.Section]);
                    lastSection = definition.Section;
                }
                visible.Add(rows[definition.Key]);
            }
            if (visible.Count == 0) visible.Add(HomePage.Empty("No matching settings", "Try part of a name like \"grass\" or \"texture\"."));
            host.SetRows(visible, false);
        }

        private void RefreshFromState()
        {
            refreshing = true;
            foreach (KeyValuePair<string, FlagRow> pair in rows)
            {
                string want = Shell.Pending.Get(pair.Key);
                if (pair.Value.Value != want) pair.Value.SetValue(want);
            }
            refreshing = false;
            Shell.Flags.Refresh();
            applyButton.Enabled = Shell.Flags.HasClient;
            int pending = Shell.PendingChangeCount();
            pendingLabel.Text = pending == 0 ? "No pending changes" : pending + " pending change" + (pending == 1 ? "" : "s");
            pendingLabel.ForeColor = pending == 0 ? Theme.Muted : Theme.Warn;
        }

        private void ImportFlags()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Import FastFlag settings";
                dialog.Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*";
                if (dialog.ShowDialog(Shell) != DialogResult.OK) return;
                try
                {
                    FileInfo info = new FileInfo(dialog.FileName);
                    if (info.Length > 1024 * 1024) { Shell.SetStatus("That file is too large to be a FastFlag list.", StatusKind.Warn); return; }
                    Dictionary<string, string> accepted;
                    ImportResult result = FlagJson.Import(File.ReadAllText(dialog.FileName, Encoding.UTF8), out accepted);
                    Shell.Pending.SetMany(accepted, null);
                    ReportImport(result, "file");
                }
                catch (Exception ex) { Shell.SetStatus("Couldn't import that file: " + ex.Message, StatusKind.Error); }
            }
        }

        private void ReportImport(ImportResult result, string source)
        {
            if (result.Skipped.Count == 0)
            {
                Shell.SetStatus("Loaded " + result.Accepted + " setting" + (result.Accepted == 1 ? "" : "s") + " from the " + source + ". Preview & apply to write them.", StatusKind.Ok);
                return;
            }
            StringBuilder text = new StringBuilder();
            text.AppendLine("Loaded " + result.Accepted + " setting(s).");
            text.AppendLine();
            text.AppendLine("These " + result.Skipped.Count + " entries were skipped because they are not on");
            text.AppendLine("Roblox's local-client allowlist (or have an invalid value):");
            text.AppendLine();
            for (int i = 0; i < result.Skipped.Count && i < 40; i++) text.AppendLine("  " + result.Skipped[i]);
            if (result.Skipped.Count > 40) text.AppendLine("  ...and " + (result.Skipped.Count - 40) + " more");
            Dialogs.Confirm(Shell, "Import finished", text.ToString(), "OK", false);
            Shell.SetStatus("Loaded " + result.Accepted + ", skipped " + result.Skipped.Count + " that aren't allowlisted.", StatusKind.Warn);
        }

        private void ExportFlags()
        {
            if (Shell.Pending.Count == 0) { Shell.SetStatus("There are no overrides to export yet.", StatusKind.Info); return; }
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Export FastFlag settings";
                dialog.Filter = "JSON files (*.json)|*.json";
                dialog.FileName = "moonlight-fastflags.json";
                if (dialog.ShowDialog(Shell) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dialog.FileName, FlagJson.Serialize(Shell.Pending.Snapshot()), new UTF8Encoding(false));
                    Shell.SetStatus("Exported " + Shell.Pending.Count + " settings.", StatusKind.Ok);
                }
                catch (Exception ex) { Shell.SetStatus("Couldn't save the file: " + ex.Message, StatusKind.Error); }
            }
        }

        private void ShowProfiles()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new MoonColorTable());
            menu.BackColor = Color.FromArgb(18, 23, 42);
            menu.ForeColor = Theme.Text;
            menu.Font = Theme.Ui(9.5F, FontStyle.Regular);
            ToolStripMenuItem save = new ToolStripMenuItem("Save current as profile...");
            save.Click += delegate { SaveProfile(); };
            menu.Items.Add(save);
            List<string> names = Shell.Profiles.List();
            if (names.Count > 0) menu.Items.Add(new ToolStripSeparator());
            foreach (string name in names)
            {
                string captured = name;
                ToolStripMenuItem item = new ToolStripMenuItem(name);
                ToolStripMenuItem load = new ToolStripMenuItem("Load");
                load.Click += delegate { LoadProfile(captured); };
                ToolStripMenuItem delete = new ToolStripMenuItem("Delete");
                delete.Click += delegate
                {
                    Shell.Profiles.Delete(captured);
                    Shell.SetStatus("Deleted profile \"" + captured + "\".", StatusKind.Info);
                };
                item.DropDownItems.Add(load);
                item.DropDownItems.Add(delete);
                item.DropDown.BackColor = menu.BackColor;
                item.DropDown.ForeColor = Theme.Text;
                item.DropDown.Renderer = menu.Renderer;
                menu.Items.Add(item);
            }
            menu.Show(profilesButton, new Point(0, -menu.GetPreferredSize(Size.Empty).Height - 4));
        }

        private void SaveProfile()
        {
            string name = Dialogs.Prompt(Shell, "Save profile", "Profile name", "My settings");
            if (name == null) return;
            string safe = ProfileStore.SafeName(name);
            if (safe.Length == 0) { Shell.SetStatus("Use letters, numbers, spaces, - or _ in the profile name.", StatusKind.Warn); return; }
            if (Shell.Profiles.Save(safe, Shell.Pending.Snapshot())) Shell.SetStatus("Saved profile \"" + safe + "\".", StatusKind.Ok);
            else Shell.SetStatus("Couldn't save the profile.", StatusKind.Error);
        }

        private void LoadProfile(string name)
        {
            ImportResult result;
            Dictionary<string, string> values = Shell.Profiles.Load(name, out result);
            Shell.Pending.ReplaceAll(values);
            ReportImport(result, "profile \"" + name + "\"");
        }
    }

    internal sealed class MoonColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(18, 23, 42); } }
        public override Color MenuBorder { get { return Color.FromArgb(70, 255, 255, 255); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(0, 0, 0, 0); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(70, 120, 110, 255); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(70, 120, 110, 255); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(70, 120, 110, 255); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(18, 23, 42); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(18, 23, 42); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(18, 23, 42); } }
        public override Color SeparatorDark { get { return Color.FromArgb(60, 255, 255, 255); } }
        public override Color SeparatorLight { get { return Color.FromArgb(0, 0, 0, 0); } }
    }
}
