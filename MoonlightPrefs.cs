// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - local preferences (no account secrets are stored here).
using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;

namespace MoonlightLauncher
{
    internal static class AppPreferences
    {
        private sealed class PreferenceRecord
        {
            public bool ReducedMotion;
            public float TextScale = 1F;
            public bool FirstRunCheckShown;
            public int AccentIndex;
            public int GlassLevel = 1;
            public bool AnimatedBackdrop = true;
            public bool ShootingStars = true;
            public bool AuroraRibbons = true;
            public bool CursorGlow = true;
            public bool RimLight = true;
            public bool MoonPhase = true;
            public int StarDensity = 1;
            public int BackdropSpeed = 1;
            public int WindowOpacity;
            public int StartPage;
            public bool PlayInApp = true;
            public bool CloseAfterLaunch;
            public bool ClipboardDetect = true;
            public bool ConfirmBeforeApply = true;
            public bool CheckUpdatesOnLaunch;
            public string OAuthClientId = "";
        }

        private static readonly string PreferencesPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MoonlightLauncher", "preferences.json");

        public static bool ReducedMotion { get; set; }
        public static float TextScale { get; set; }
        public static bool FirstRunCheckShown { get; set; }
        public static int AccentIndex { get; set; }
        public static int GlassLevel { get; set; }
        public static bool AnimatedBackdrop { get; set; }
        public static bool ShootingStars { get; set; }
        public static bool AuroraRibbons { get; set; }
        public static bool CursorGlow { get; set; }
        public static bool RimLight { get; set; }
        public static bool MoonPhase { get; set; }
        public static int StarDensity { get; set; }
        public static int BackdropSpeed { get; set; }
        public static int WindowOpacity { get; set; }
        public static int StartPage { get; set; }
        public static bool PlayInApp { get; set; }
        public static bool CloseAfterLaunch { get; set; }
        public static bool ClipboardDetect { get; set; }
        public static bool ConfirmBeforeApply { get; set; }
        public static bool CheckUpdatesOnLaunch { get; set; }
        public static string OAuthClientId { get; set; }

        static AppPreferences()
        {
            Apply(new PreferenceRecord());
        }

        private static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(max, value)); }

        private static void Apply(PreferenceRecord r)
        {
            ReducedMotion = r.ReducedMotion;
            TextScale = r.TextScale < 0.85F || r.TextScale > 1.15F ? 1F : r.TextScale;
            FirstRunCheckShown = r.FirstRunCheckShown;
            AccentIndex = r.AccentIndex < 0 || r.AccentIndex >= Theme.AccentCount ? 0 : r.AccentIndex;
            GlassLevel = Clamp(r.GlassLevel, 0, 2);
            AnimatedBackdrop = r.AnimatedBackdrop;
            ShootingStars = r.ShootingStars;
            AuroraRibbons = r.AuroraRibbons;
            CursorGlow = r.CursorGlow;
            RimLight = r.RimLight;
            MoonPhase = r.MoonPhase;
            StarDensity = Clamp(r.StarDensity, 0, 2);
            BackdropSpeed = Clamp(r.BackdropSpeed, 0, 2);
            WindowOpacity = Clamp(r.WindowOpacity, 0, 2);
            StartPage = Clamp(r.StartPage, 0, 4);
            PlayInApp = r.PlayInApp;
            CloseAfterLaunch = r.CloseAfterLaunch;
            ClipboardDetect = r.ClipboardDetect;
            ConfirmBeforeApply = r.ConfirmBeforeApply;
            CheckUpdatesOnLaunch = r.CheckUpdatesOnLaunch;
            string id = (r.OAuthClientId ?? "").Trim();
            OAuthClientId = System.Text.RegularExpressions.Regex.IsMatch(id, "^[0-9]{5,40}$") ? id : "";
        }

        public static void ResetToDefaults()
        {
            bool first = FirstRunCheckShown;
            string client = OAuthClientId;
            Apply(new PreferenceRecord());
            FirstRunCheckShown = first;
            OAuthClientId = client;
        }

        public static void Load()
        {
            if (!File.Exists(PreferencesPath)) return;
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                PreferenceRecord record = serializer.Deserialize<PreferenceRecord>(File.ReadAllText(PreferencesPath, Encoding.UTF8));
                if (record != null) Apply(record);
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Could not read preferences: " + ex);
                Apply(new PreferenceRecord());
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PreferencesPath));
                PreferenceRecord r = new PreferenceRecord();
                r.ReducedMotion = ReducedMotion; r.TextScale = TextScale; r.FirstRunCheckShown = FirstRunCheckShown;
                r.AccentIndex = AccentIndex; r.GlassLevel = GlassLevel; r.AnimatedBackdrop = AnimatedBackdrop;
                r.ShootingStars = ShootingStars; r.AuroraRibbons = AuroraRibbons; r.CursorGlow = CursorGlow;
                r.RimLight = RimLight; r.MoonPhase = MoonPhase; r.StarDensity = StarDensity; r.BackdropSpeed = BackdropSpeed;
                r.WindowOpacity = WindowOpacity; r.StartPage = StartPage; r.PlayInApp = PlayInApp;
                r.CloseAfterLaunch = CloseAfterLaunch; r.ClipboardDetect = ClipboardDetect;
                r.ConfirmBeforeApply = ConfirmBeforeApply; r.CheckUpdatesOnLaunch = CheckUpdatesOnLaunch;
                r.OAuthClientId = OAuthClientId ?? "";
                File.WriteAllText(PreferencesPath, new JavaScriptSerializer().Serialize(r), new UTF8Encoding(false));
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
}
