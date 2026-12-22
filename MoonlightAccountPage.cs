// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - Account page: official Roblox OAuth sign-in, profile, player lookup, quick links.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MoonlightLauncher
{
    internal sealed class AvatarView : Control
    {
        private Bitmap image;

        public AvatarView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(96, 96);
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "Roblox avatar headshot";
        }

        public Bitmap Image
        {
            get { return image; }
            set { image = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Glass.Quality(g);
            Rectangle disc = new Rectangle(4, 4, Width - 9, Height - 9);
            using (GraphicsPath halo = new GraphicsPath())
            {
                halo.AddEllipse(-6, -6, Width + 12, Height + 12);
                using (PathGradientBrush glow = new PathGradientBrush(halo))
                {
                    glow.CenterColor = Color.FromArgb(70, Theme.A1);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, Theme.A1) };
                    g.FillPath(glow, halo);
                }
            }
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(disc);
                if (image != null)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(circle, CombineMode.Intersect);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image, disc);
                    g.Restore(state);
                }
                else
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(disc, Color.FromArgb(60, Theme.A1), Color.FromArgb(60, Theme.A2), 45F)) g.FillPath(fill, circle);
                    Glass.DrawCrescent(g, new RectangleF(disc.X + disc.Width * 0.25F, disc.Y + disc.Height * 0.25F, disc.Width * 0.5F, disc.Height * 0.5F), Theme.Accent);
                }
                using (LinearGradientBrush ring = new LinearGradientBrush(disc, Theme.A1, Theme.A2, 45F))
                using (Pen pen = new Pen(ring, 2.5F)) g.DrawPath(pen, circle);
            }
        }
    }

    internal sealed class AccountPage : PageBase
    {
        private readonly Label subtitle;
        private readonly GlassCard accountCard;
        private readonly GlassCard lookupCard;
        private readonly GlassCard linksCard;

        // signed-out group
        private readonly Label connectTitle;
        private readonly Label connectBody;
        private readonly GlassField clientField;
        private readonly GlassField redirectField;
        private readonly MoonButton copyRedirect;
        private readonly MoonButton signInButton;
        private readonly MoonButton cancelButton;
        private readonly MoonButton creatorHubButton;
        private readonly Label steps;
        private readonly List<Control> signedOutGroup = new List<Control>();

        // signed-in group
        private readonly AvatarView avatar;
        private readonly Label nameLabel;
        private readonly Label handleLabel;
        private readonly Label joinedLabel;
        private readonly StatTile friendsTile;
        private readonly StatTile followersTile;
        private readonly StatTile followingTile;
        private readonly MoonButton refreshButton;
        private readonly MoonButton signOutButton;
        private readonly MoonButton profileButton;
        private readonly Label privacyNote;
        private readonly List<Control> signedInGroup = new List<Control>();

        // lookup
        private readonly Label lookupTitle;
        private readonly GlassField lookupField;
        private readonly MoonButton lookupButton;
        private readonly AvatarView lookupAvatar;
        private readonly Label lookupName;
        private readonly Label lookupMeta;
        private readonly Label lookupCounts;
        private readonly MoonButton lookupOpen;
        private string lookupId = "";

        private readonly Label linksTitle;
        private readonly List<MoonButton> linkButtons = new List<MoonButton>();
        private bool signingIn;
        private bool cancelled;
        private bool profileLoading;

        public AccountPage(MainForm shell) : base(shell)
        {
            PageParts.Header(this, "Account", "Connect Roblox", "Sign in with Roblox's official OAuth. Your password and cookies never touch Moonlight.", out subtitle);

            accountCard = new GlassCard();
            accountCard.Radius = 24;
            accountCard.AnimatedRim = true;
            Controls.Add(accountCard);
            lookupCard = new GlassCard();
            lookupCard.Radius = 22;
            Controls.Add(lookupCard);
            linksCard = new GlassCard();
            linksCard.Radius = 22;
            Controls.Add(linksCard);

            // ---- signed out ----
            connectTitle = Ui.Label("Link your Roblox account", 14F, FontStyle.Bold, Theme.Text);
            connectBody = Ui.Label("Moonlight signs you in through roblox.com in your own browser using OAuth 2.0 with PKCE. Roblox shows its own consent screen and Moonlight only receives your public profile (name and ID). It can't see your password, cookies or session, and you can sign out and revoke access any time.", 9F, FontStyle.Regular, Theme.Muted);
            connectBody.AutoEllipsis = false;
            clientField = new GlassField();
            clientField.Height = 42;
            clientField.Cue = "OAuth client ID from the Creator Hub";
            clientField.Input.Font = Theme.Ui(10F, FontStyle.Regular);
            clientField.Input.AccessibleName = "Roblox OAuth client ID";
            clientField.Input.Text = AppPreferences.OAuthClientId;
            clientField.Input.TextChanged += delegate { UpdateButtons(); };
            redirectField = new GlassField();
            redirectField.Height = 42;
            redirectField.Input.Font = new Font("Consolas", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            redirectField.Input.Text = RobloxOAuth.RedirectUri;
            redirectField.Input.ReadOnly = true;
            redirectField.Input.AccessibleName = "Redirect URI to register";
            copyRedirect = Ui.Button("Copy", ButtonKind.Secondary, 80, 42);
            copyRedirect.Click += delegate
            {
                try { Clipboard.SetText(RobloxOAuth.RedirectUri); Shell.SetStatus("Redirect URI copied.", StatusKind.Ok); }
                catch (Exception ex) { Shell.SetStatus("Couldn't use the clipboard: " + ex.Message, StatusKind.Error); }
            };
            signInButton = Ui.Button("Sign in with Roblox", ButtonKind.Primary, 200, 46);
            signInButton.Click += delegate { BeginSignIn(); };
            cancelButton = Ui.Button("Cancel", ButtonKind.Secondary, 100, 46);
            cancelButton.Visible = false;
            cancelButton.Click += delegate { cancelled = true; RobloxOAuth.Cancel(); };
            creatorHubButton = Ui.Button("Open Creator Hub", ButtonKind.Quiet, 170, 46);
            creatorHubButton.Click += delegate { Shell.OpenExternal("https://create.roblox.com/dashboard/credentials"); };
            steps = Ui.Label("One-time setup (free):\r\n1.  Creator Hub > Credentials > create an OAuth 2.0 app (public client).\r\n2.  Add the redirect URI shown above, and the scopes openid + profile.\r\n3.  Paste its client ID here, then sign in. The client ID isn't a secret.", 8.5F, FontStyle.Regular, Theme.Soft);
            steps.AutoEllipsis = false;
            signedOutGroup.AddRange(new Control[] { connectTitle, connectBody, clientField, redirectField, copyRedirect, signInButton, cancelButton, creatorHubButton, steps });

            // ---- signed in ----
            avatar = new AvatarView();
            avatar.Size = new Size(112, 112);
            nameLabel = Ui.Label("", 18F, FontStyle.Bold, Theme.Text);
            handleLabel = Ui.Label("", 10F, FontStyle.Regular, Theme.Accent);
            joinedLabel = Ui.Label("", 9F, FontStyle.Regular, Theme.Muted);
            friendsTile = NewCountTile("Friends");
            followersTile = NewCountTile("Followers");
            followingTile = NewCountTile("Following");
            refreshButton = Ui.Button("Refresh", ButtonKind.Secondary, 110, 42);
            refreshButton.Click += delegate { LoadOwnProfile(); };
            profileButton = Ui.Button("Open my profile", ButtonKind.Secondary, 160, 42);
            profileButton.Click += delegate { if (Shell.Account != null) Shell.OpenExternal("https://www.roblox.com/users/" + Shell.Account.UserId + "/profile"); };
            signOutButton = Ui.Button("Sign out", ButtonKind.Quiet, 110, 42);
            signOutButton.Click += delegate { SignOut(); };
            privacyNote = Ui.Label("Connected with the openid + profile scopes only. Moonlight stores an encrypted token on this PC (Windows DPAPI) and revokes it when you sign out.", 8.5F, FontStyle.Regular, Theme.Soft);
            privacyNote.AutoEllipsis = false;
            signedInGroup.AddRange(new Control[] { avatar, nameLabel, handleLabel, joinedLabel, friendsTile, followersTile, followingTile, refreshButton, profileButton, signOutButton, privacyNote });

            foreach (Control c in signedOutGroup) accountCard.Controls.Add(c);
            foreach (Control c in signedInGroup) accountCard.Controls.Add(c);

            // ---- lookup ----
            lookupTitle = Ui.Label("Look up any player", 11F, FontStyle.Bold, Theme.Text);
            lookupCard.Controls.Add(lookupTitle);
            lookupField = new GlassField();
            lookupField.Height = 42;
            lookupField.Cue = "Roblox username";
            lookupField.Input.Font = Theme.Ui(10F, FontStyle.Regular);
            lookupField.Input.AccessibleName = "Roblox username to look up";
            lookupField.Input.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Lookup(); } };
            lookupCard.Controls.Add(lookupField);
            lookupButton = Ui.Button("Search", ButtonKind.Primary, 100, 42);
            lookupButton.Click += delegate { Lookup(); };
            lookupCard.Controls.Add(lookupButton);
            lookupAvatar = new AvatarView();
            lookupAvatar.Size = new Size(84, 84);
            lookupAvatar.Visible = false;
            lookupCard.Controls.Add(lookupAvatar);
            lookupName = Ui.Label("", 13F, FontStyle.Bold, Theme.Text);
            lookupMeta = Ui.Label("", 9F, FontStyle.Regular, Theme.Muted);
            lookupCounts = Ui.Label("", 9F, FontStyle.Regular, Theme.Accent);
            lookupOpen = Ui.Button("Open profile", ButtonKind.Secondary, 130, 38);
            lookupOpen.Visible = false;
            lookupOpen.Click += delegate { if (lookupId.Length > 0) Shell.OpenExternal("https://www.roblox.com/users/" + lookupId + "/profile"); };
            lookupCard.Controls.Add(lookupName);
            lookupCard.Controls.Add(lookupMeta);
            lookupCard.Controls.Add(lookupCounts);
            lookupCard.Controls.Add(lookupOpen);

            // ---- quick links (open in your own browser, using your own login there) ----
            linksTitle = Ui.Label("Quick links  ·  opens in your browser", 11F, FontStyle.Bold, Theme.Text);
            linksCard.Controls.Add(linksTitle);
            string[,] links = new string[,]
            {
                { "Avatar", "https://www.roblox.com/my/avatar" }, { "Friends", "https://www.roblox.com/users/friends" },
                { "Charts", "https://www.roblox.com/charts" }, { "Catalog", "https://www.roblox.com/catalog" },
                { "Account settings", "https://www.roblox.com/my/account" }, { "Creator Hub", "https://create.roblox.com" }
            };
            for (int i = 0; i < links.GetLength(0); i++)
            {
                MoonButton b = Ui.Button(links[i, 0], ButtonKind.Secondary, 100, 38);
                string url = links[i, 1];
                b.Click += delegate { Shell.OpenExternal(url); };
                linkButtons.Add(b);
                linksCard.Controls.Add(b);
            }


            Resize += delegate { LayoutPage(); };
        }

        private StatTile NewCountTile(string caption)
        {
            StatTile tile = new StatTile();
            tile.Caption = caption;
            tile.Radius = 16;
            tile.Value = "-";
            return tile;
        }

        private bool SignedIn { get { return Shell.Account != null && Shell.Account.IsSignedIn; } }

        private void LayoutPage()
        {
            int gap = 12;
            int top = 84;
            int leftWidth = (int)((Width - gap) * 0.56F);
            int height = Math.Max(320, Height - top);
            accountCard.SetBounds(0, top, leftWidth, height);
            int rightWidth = Width - leftWidth - gap;
            int lookupHeight = Math.Min(250, (height - gap) * 6 / 10);
            lookupCard.SetBounds(leftWidth + gap, top, rightWidth, lookupHeight);
            linksCard.SetBounds(leftWidth + gap, top + lookupHeight + gap, rightWidth, height - lookupHeight - gap);

            int w = accountCard.Width;
            // signed out
            connectTitle.SetBounds(28, 22, w - 56, 28);
            connectBody.SetBounds(28, 56, w - 56, 78);
            clientField.SetBounds(28, 142, w - 56, 42);
            redirectField.SetBounds(28, 194, w - 56 - 90, 42);
            copyRedirect.Location = new Point(w - 28 - 80, 194);
            signInButton.Location = new Point(28, 252);
            cancelButton.Location = new Point(signInButton.Right + 10, 252);
            creatorHubButton.Location = new Point(w - 28 - creatorHubButton.Width, 252);
            steps.SetBounds(28, 314, w - 56, Math.Max(60, accountCard.Height - 326));
            // signed in
            avatar.Location = new Point(28, 26);
            nameLabel.SetBounds(158, 34, w - 186, 34);
            handleLabel.SetBounds(160, 72, w - 186, 22);
            joinedLabel.SetBounds(160, 98, w - 186, 20);
            int tileWidth = (w - 56 - 24) / 3;
            StatTile[] tiles = new StatTile[] { friendsTile, followersTile, followingTile };
            for (int i = 0; i < 3; i++) tiles[i].SetBounds(28 + i * (tileWidth + 12), 150, tileWidth, 88);
            refreshButton.Location = new Point(28, 256);
            profileButton.Location = new Point(refreshButton.Right + 8, 256);
            signOutButton.Location = new Point(profileButton.Right + 8, 256);
            privacyNote.SetBounds(28, 312, w - 56, Math.Max(40, accountCard.Height - 324));

            // lookup
            int lw = lookupCard.Width;
            lookupTitle.SetBounds(22, 16, lw - 44, 24);
            lookupField.SetBounds(20, 50, Math.Max(120, lw - 40 - 118), 42);
            lookupButton.Location = new Point(lw - 20 - 104, 50);
            lookupAvatar.Location = new Point(20, 106);
            lookupName.SetBounds(116, 112, lw - 136, 26);
            lookupMeta.SetBounds(118, 140, lw - 136, 20);
            lookupCounts.SetBounds(118, 162, lw - 136, 20);
            lookupOpen.Location = new Point(118, Math.Min(190, lookupCard.Height - 52));

            // links: the title keeps its own band above the grid; buttons are clamped
            // below it so a short card can never paint a button over the heading.
            linksTitle.SetBounds(22, 16, linksCard.Width - 44, 24);
            int columns = 2;
            int bw = (linksCard.Width - 40 - 10) / columns;
            int rowHeight = 46;
            int linkTop = Math.Max(52, linksTitle.Bottom + 6);
            int available = Math.Max(rowHeight, linksCard.Height - linkTop - 12);
            int maxRows = Math.Max(1, available / rowHeight);
            for (int i = 0; i < linkButtons.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                linkButtons[i].SetBounds(20 + column * (bw + 10), linkTop + row * rowHeight, bw, 38);
                linkButtons[i].Visible = row < maxRows;
            }

        }

        public override void OnShown()
        {
            LayoutPage();
            if (clientField.Input.Text != AppPreferences.OAuthClientId && !signingIn) clientField.Input.Text = AppPreferences.OAuthClientId;
            ApplyState();
            if (SignedIn && friendsTile.Value == "-" && !profileLoading) LoadOwnProfile();
        }

        private void ApplyState()
        {
            bool signedIn = SignedIn;
            foreach (Control c in signedOutGroup) c.Visible = !signedIn;
            foreach (Control c in signedInGroup) c.Visible = signedIn;
            cancelButton.Visible = !signedIn && signingIn;
            if (signedIn)
            {
                AccountSession a = Shell.Account;
                nameLabel.Text = a.DisplayName.Length > 0 ? a.DisplayName : a.UserName;
                handleLabel.Text = "@" + a.UserName + "  ·  ID " + a.UserId;
                joinedLabel.Text = a.CreatedAt.Length > 0 ? "Joined " + FormatDate(a.CreatedAt) : "";
                subtitle.Text = "Connected as " + (a.DisplayName.Length > 0 ? a.DisplayName : a.UserName) + ". Sign out any time to revoke access.";
            }
            else subtitle.Text = "Sign in with Roblox's official OAuth. Your password and cookies never touch Moonlight.";
            UpdateButtons();
            accountCard.Invalidate(true);
        }

        private void UpdateButtons()
        {
            bool valid = Regex.IsMatch(clientField.Input.Text.Trim(), "^[0-9]{5,40}$");
            signInButton.Enabled = valid && !signingIn;
            signInButton.Text = signingIn ? "Waiting for browser..." : "Sign in with Roblox";
        }

        private static string FormatDate(string raw)
        {
            DateTime parsed;
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed)) return parsed.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
            long unix;
            if (Int64.TryParse(raw, out unix)) return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(unix).ToString("MMMM yyyy", CultureInfo.CurrentCulture);
            return raw;
        }

        private void RunOnUi(MethodInvoker action)
        {
            if (Shell.IsDisposed || !Shell.IsHandleCreated) return;
            try { Shell.BeginInvoke(action); } catch (InvalidOperationException) { }
        }

        private void BeginSignIn()
        {
            string clientId = clientField.Input.Text.Trim();
            if (!Regex.IsMatch(clientId, "^[0-9]{5,40}$")) { Shell.SetStatus("Paste your numeric OAuth client ID first.", StatusKind.Warn); return; }
            AppPreferences.OAuthClientId = clientId;
            AppPreferences.Save();
            signingIn = true;
            cancelled = false;
            cancelButton.Visible = true;
            UpdateButtons();
            Shell.SetStatus("Finish signing in on roblox.com in your browser. Moonlight is waiting for Roblox's answer.", StatusKind.Info);
            ThreadPool.QueueUserWorkItem(delegate
            {
                AccountSession session = null;
                string error = null;
                try { session = RobloxOAuth.SignIn(clientId); TokenVault.Save(session); }
                catch (Exception ex) { error = cancelled ? "Sign-in cancelled." : ex.Message; }
                RunOnUi(delegate
                {
                    signingIn = false;
                    if (session != null)
                    {
                        Shell.Account = session;
                        Shell.AccountChanged();
                        friendsTile.Value = "-";
                        Shell.SetStatus("Connected as " + (session.DisplayName.Length > 0 ? session.DisplayName : session.UserName) + ".", StatusKind.Ok);
                        ApplyState();
                        LoadOwnProfile();
                    }
                    else
                    {
                        Shell.SetStatus(error ?? "Sign-in didn't complete.", cancelled ? StatusKind.Info : StatusKind.Error);
                        ApplyState();
                    }
                });
            });
        }

        private void SignOut()
        {
            if (!Dialogs.Confirm(Shell, "Sign out", "Revoke Moonlight's access to your Roblox account and\r\nremove the stored token from this PC?", "Sign out", true)) return;
            AccountSession old = Shell.Account;
            string clientId = AppPreferences.OAuthClientId;
            Shell.Account = null;
            Shell.AccountChanged();
            TokenVault.Clear();
            friendsTile.Value = "-";
            avatar.Image = null;
            ApplyState();
            Shell.SetStatus("Signed out. Revoking access with Roblox...", StatusKind.Info);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string note = "Signed out and access revoked.";
                try { RobloxOAuth.Revoke(old, clientId); }
                catch (Exception ex) { note = "Signed out locally. Roblox couldn't confirm the revoke (" + ex.Message + ")."; }
                RunOnUi(delegate { Shell.SetStatus(note, StatusKind.Ok); });
            });
        }

        private void LoadOwnProfile()
        {
            if (!SignedIn || profileLoading) return;
            profileLoading = true;
            string id = Shell.Account.UserId;
            ThreadPool.QueueUserWorkItem(delegate
            {
                PublicProfile profile = null;
                string error = null;
                try { profile = PublicRoblox.Fetch(id); }
                catch (Exception ex) { error = ex.Message; }
                RunOnUi(delegate
                {
                    profileLoading = false;
                    if (profile == null) { Shell.SetStatus("Couldn't load your profile details: " + error, StatusKind.Warn); return; }
                    if (!SignedIn || Shell.Account.UserId != id) return;
                    avatar.Image = profile.Avatar;
                    Shell.SetAccountAvatar(profile.Avatar);
                    friendsTile.Set(Count(profile.Friends), "on Roblox", Theme.Text);
                    followersTile.Set(Count(profile.Followers), "people", Theme.Text);
                    followingTile.Set(Count(profile.Following), "accounts", Theme.Text);
                });
            });
        }

        private static string Count(int value)
        {
            return value < 0 ? "n/a" : value.ToString("N0", CultureInfo.CurrentCulture);
        }

        private void Lookup()
        {
            string name = lookupField.Input.Text.Trim();
            if (!PublicRoblox.ValidUsername(name)) { Shell.SetStatus("Roblox usernames are 3-20 letters, numbers or underscores.", StatusKind.Warn); return; }
            lookupButton.Enabled = false;
            Shell.SetStatus("Looking up " + name + "...", StatusKind.Info);
            ThreadPool.QueueUserWorkItem(delegate
            {
                PublicProfile profile = null;
                string error = null;
                try { profile = PublicRoblox.Fetch(PublicRoblox.ResolveUserId(name)); }
                catch (Exception ex) { error = ex.Message; }
                RunOnUi(delegate
                {
                    lookupButton.Enabled = true;
                    if (profile == null)
                    {
                        lookupAvatar.Visible = false;
                        lookupOpen.Visible = false;
                        lookupName.Text = "";
                        lookupMeta.Text = "";
                        lookupCounts.Text = "";
                        Shell.SetStatus("Couldn't find that player: " + error, StatusKind.Warn);
                        return;
                    }
                    lookupId = profile.UserId;
                    lookupAvatar.Image = profile.Avatar;
                    lookupAvatar.Visible = true;
                    lookupOpen.Visible = true;
                    lookupName.Text = profile.DisplayName.Length > 0 ? profile.DisplayName : profile.UserName;
                    lookupMeta.Text = "@" + profile.UserName + "  ·  ID " + profile.UserId + (profile.Created.Length > 0 ? "  ·  joined " + FormatDate(profile.Created) : "");
                    lookupCounts.Text = Count(profile.Friends) + " friends  ·  " + Count(profile.Followers) + " followers  ·  " + Count(profile.Following) + " following";
                    Shell.SetStatus("Showing public profile details for " + profile.UserName + ".", StatusKind.Ok);
                });
            });
        }
    }
}
