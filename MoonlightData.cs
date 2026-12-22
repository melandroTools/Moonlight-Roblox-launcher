// Copyright (c) 2026 Melandro. All rights reserved.
// Moonlight 2.0 - local data: favorites, FastFlag allowlist, presets, profiles, backups.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace MoonlightLauncher
{
    internal static class DataPaths
    {
        public static string Root
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoonlightLauncher"); }
        }

        public static string ProfilesFolder { get { return Path.Combine(Root, "Profiles"); } }
        public static string BackupFolder { get { return Path.Combine(Root, "RobloxBackups"); } }
    }

    internal static class PlaceParser
    {
        public static bool TryParse(string value, out string id, out string error)
        {
            id = "";
            error = "";
            string input = (value ?? "").Trim();
            if (input.Length == 0) return false;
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
                error = "Use a roblox.com link, or enter the place ID.";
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
                error = "That link does not contain an experience place ID.";
                return false;
            }
            id = match.Groups[1].Value;
            return true;
        }

        public static string PageUrl(string id)
        {
            return "https://www.roblox.com/games/" + Uri.EscapeDataString(id);
        }

        // Roblox's own registered URL protocol: the same thing the Play button on roblox.com triggers.
        public static string AppUrl(string id)
        {
            return "roblox://experiences/start?placeId=" + Uri.EscapeDataString(id);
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

    internal sealed class GameStore
    {
        public const int MaxFavorites = 60;
        public const int MaxRecent = 12;

        private readonly string favoritesFile = Path.Combine(DataPaths.Root, "favorites.dat");
        private readonly string recentFile = Path.Combine(DataPaths.Root, "recent.dat");
        public readonly List<GameEntry> Favorites = new List<GameEntry>();
        public readonly List<GameEntry> Recent = new List<GameEntry>();
        public event EventHandler Changed;

        public GameStore()
        {
            Load(favoritesFile, Favorites, MaxFavorites);
            Load(recentFile, Recent, MaxRecent);
        }

        private static void Load(string path, List<GameEntry> target, int maxCount)
        {
            if (!File.Exists(path)) return;
            try
            {
                foreach (string line in File.ReadAllLines(path))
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
            catch (Exception ex) { Diagnostics.Write("Could not read " + path + ": " + ex.Message); }
        }

        private bool Save(string path, List<GameEntry> items)
        {
            try
            {
                Directory.CreateDirectory(DataPaths.Root);
                List<string> lines = new List<string>();
                foreach (GameEntry item in items)
                    lines.Add(item.Id + "\t" + Convert.ToBase64String(Encoding.UTF8.GetBytes(item.Name ?? "")));
                File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Diagnostics.Write("Could not save " + path + ": " + ex.Message);
                return false;
            }
        }

        private void Raise() { if (Changed != null) Changed(this, EventArgs.Empty); }

        public GameEntry FindFavorite(string id)
        {
            foreach (GameEntry item in Favorites) if (item.Id == id) return item;
            return null;
        }

        public bool IsFavorite(string id) { return FindFavorite(id) != null; }

        public bool AddFavorite(string id, string name)
        {
            if (IsFavorite(id)) return true;
            if (Favorites.Count >= MaxFavorites) return false;
            Favorites.Insert(0, new GameEntry(id, String.IsNullOrEmpty(name) ? "Experience " + id : name));
            bool ok = Save(favoritesFile, Favorites);
            Raise();
            return ok;
        }

        public void RemoveFavorite(string id)
        {
            Favorites.RemoveAll(delegate(GameEntry item) { return item.Id == id; });
            Save(favoritesFile, Favorites);
            Raise();
        }

        public void Rename(string id, string name)
        {
            GameEntry item = FindFavorite(id);
            if (item == null || String.IsNullOrEmpty(name)) return;
            item.Name = name;
            Save(favoritesFile, Favorites);
            Raise();
        }

        public void AddRecent(string id, string name)
        {
            GameEntry favorite = FindFavorite(id);
            if (favorite != null) name = favorite.Name;
            Recent.RemoveAll(delegate(GameEntry item) { return item.Id == id; });
            Recent.Insert(0, new GameEntry(id, String.IsNullOrEmpty(name) ? "Experience " + id : name));
            while (Recent.Count > MaxRecent) Recent.RemoveAt(Recent.Count - 1);
            Save(recentFile, Recent);
            Raise();
        }

        public void ClearRecent()
        {
            Recent.Clear();
            Save(recentFile, Recent);
            Raise();
        }
    }

    internal enum FlagKind { Bool, Int }

    internal sealed class FlagDefinition
    {
        public string Section;
        public string Key;
        public string Description;
        public FlagKind Kind;

        public FlagDefinition(string section, string key, string description, FlagKind kind)
        {
            Section = section;
            Key = key;
            Description = description;
            Kind = kind;
        }

        public bool IsBool { get { return Kind == FlagKind.Bool; } }
    }

    // Only Roblox's published local-client FastFlag allowlist. Nothing outside it is ever written.
    internal static class FlagCatalog
    {
        public static readonly FlagDefinition[] All = new FlagDefinition[]
        {
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistance", "Overall geometry detail switching distance.", FlagKind.Int),
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistanceL12", "Geometry detail distance between levels 1 and 2.", FlagKind.Int),
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistanceL23", "Geometry detail distance between levels 2 and 3.", FlagKind.Int),
            new FlagDefinition("Geometry", "DFIntCSGLevelOfDetailSwitchingDistanceL34", "Geometry detail distance between levels 3 and 4.", FlagKind.Int),
            new FlagDefinition("Rendering", "FFlagHandleAltEnterFullscreenManually", "Controls manual Alt+Enter fullscreen handling.", FlagKind.Bool),
            new FlagDefinition("Rendering", "DFFlagTextureQualityOverrideEnabled", "Enables the local texture quality override below.", FlagKind.Bool),
            new FlagDefinition("Rendering", "DFIntTextureQualityOverride", "Texture quality override value.", FlagKind.Int),
            new FlagDefinition("Rendering", "FIntDebugForceMSAASamples", "Rendering antialiasing sample count.", FlagKind.Int),
            new FlagDefinition("Rendering", "DFFlagDisableDPIScale", "Disables Roblox interface DPI scaling.", FlagKind.Bool),
            new FlagDefinition("Rendering", "FFlagDebugGraphicsPreferD3D11", "Prefer the Direct3D 11 graphics backend.", FlagKind.Bool),
            new FlagDefinition("Rendering", "FFlagDebugSkyGray", "Use the gray debug sky. This can change how an experience looks.", FlagKind.Bool),
            new FlagDefinition("Rendering", "DFFlagDebugPauseVoxelizer", "Pause voxelizer updates (debug option; may affect visuals).", FlagKind.Bool),
            new FlagDefinition("Rendering", "DFIntDebugFRMQualityLevelOverride", "Rendering quality level override.", FlagKind.Int),
            new FlagDefinition("Rendering", "FIntFRMMaxGrassDistance", "Maximum grass rendering distance.", FlagKind.Int),
            new FlagDefinition("Rendering", "FIntFRMMinGrassDistance", "Minimum grass rendering distance.", FlagKind.Int),
            new FlagDefinition("Rendering", "FFlagDebugGraphicsPreferVulkan", "Prefer the Vulkan graphics backend.", FlagKind.Bool),
            new FlagDefinition("Rendering", "FFlagDebugGraphicsPreferOpenGL", "Prefer the OpenGL graphics backend.", FlagKind.Bool),
            new FlagDefinition("User interface", "FIntGrassMovementReducedMotionFactor", "Reduced grass movement factor.", FlagKind.Int)
        };

        public static FlagDefinition Find(string key)
        {
            foreach (FlagDefinition definition in All) if (definition.Key == key) return definition;
            return null;
        }

        // Keys the quality presets own. Backend, Alt+Enter and DPI switches are left alone by presets.
        public static readonly string[] PresetKeys = new string[]
        {
            "DFFlagTextureQualityOverrideEnabled", "DFIntTextureQualityOverride", "FIntDebugForceMSAASamples",
            "DFIntDebugFRMQualityLevelOverride", "FIntFRMMaxGrassDistance", "FIntFRMMinGrassDistance",
            "DFIntCSGLevelOfDetailSwitchingDistance", "DFIntCSGLevelOfDetailSwitchingDistanceL12",
            "DFIntCSGLevelOfDetailSwitchingDistanceL23", "DFIntCSGLevelOfDetailSwitchingDistanceL34"
        };
    }

    internal sealed class FlagPreset
    {
        public string Name;
        public string Tagline;
        public string Description;
        public Dictionary<string, string> Values = new Dictionary<string, string>();

        public FlagPreset(string name, string tagline, string description)
        {
            Name = name;
            Tagline = tagline;
            Description = description;
        }

        public static readonly FlagPreset[] All = BuildAll();

        private static FlagPreset[] BuildAll()
        {
            FlagPreset balanced = new FlagPreset("Balanced", "Roblox defaults", "Clears Moonlight's quality overrides and lets Roblox decide. Your other settings are kept.");
            FlagPreset low = new FlagPreset("Low textures", "Lighter on memory", "Sets the allowlisted texture override to level 1. Roblox may ignore it.");
            low.Values["DFFlagTextureQualityOverrideEnabled"] = "True";
            low.Values["DFIntTextureQualityOverride"] = "1";
            FlagPreset performance = new FlagPreset("Performance", "Frames first", "Low textures, no antialiasing and the lowest rendering quality override.");
            performance.Values["DFFlagTextureQualityOverrideEnabled"] = "True";
            performance.Values["DFIntTextureQualityOverride"] = "1";
            performance.Values["FIntDebugForceMSAASamples"] = "1";
            performance.Values["DFIntDebugFRMQualityLevelOverride"] = "1";
            FlagPreset crisp = new FlagPreset("Crisp", "Sharper picture", "4x antialiasing and the highest rendering quality override.");
            crisp.Values["FIntDebugForceMSAASamples"] = "4";
            crisp.Values["DFIntDebugFRMQualityLevelOverride"] = "21";
            return new FlagPreset[] { balanced, low, performance, crisp };
        }
    }

    internal sealed class FlagDiff
    {
        public Dictionary<string, string> Changes = new Dictionary<string, string>();
        public List<string> Removals = new List<string>();
        public bool IsEmpty { get { return Changes.Count == 0 && Removals.Count == 0; } }
    }

    internal sealed class ImportResult
    {
        public int Accepted;
        public List<string> Skipped = new List<string>();
    }

    // The pending (not yet written) FastFlag choices shared by the Graphics and FastFlags pages.
    internal sealed class FlagState
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();
        public event EventHandler Changed;

        public Dictionary<string, string> Snapshot() { return new Dictionary<string, string>(values); }

        public string Get(string key)
        {
            string value;
            return values.TryGetValue(key, out value) ? value : null;
        }

        public int Count { get { return values.Count; } }

        public void Set(string key, string value)
        {
            if (FlagCatalog.Find(key) == null) return;
            if (value == null) values.Remove(key);
            else values[key] = value;
            Raise();
        }

        public void SetMany(Dictionary<string, string> items, IEnumerable<string> clearFirst)
        {
            if (clearFirst != null) foreach (string key in clearFirst) values.Remove(key);
            if (items != null)
                foreach (KeyValuePair<string, string> pair in items)
                    if (FlagCatalog.Find(pair.Key) != null) values[pair.Key] = pair.Value;
            Raise();
        }

        public void Clear()
        {
            values.Clear();
            Raise();
        }

        public void ReplaceAll(Dictionary<string, string> items)
        {
            values.Clear();
            if (items != null)
                foreach (KeyValuePair<string, string> pair in items)
                    if (FlagCatalog.Find(pair.Key) != null) values[pair.Key] = pair.Value;
            Raise();
        }

        private void Raise() { if (Changed != null) Changed(this, EventArgs.Empty); }

        public int MatchingPreset()
        {
            for (int p = 0; p < FlagPreset.All.Length; p++)
            {
                FlagPreset preset = FlagPreset.All[p];
                bool same = true;
                foreach (string key in FlagCatalog.PresetKeys)
                {
                    string want;
                    preset.Values.TryGetValue(key, out want);
                    if (Get(key) != want) { same = false; break; }
                }
                if (same) return p;
            }
            return -1;
        }

        public void ApplyPreset(FlagPreset preset)
        {
            SetMany(preset.Values, FlagCatalog.PresetKeys);
        }
    }

    internal static class FlagJson
    {
        public static string Normalize(FlagDefinition definition, object raw)
        {
            if (raw == null) return null;
            string text = Convert.ToString(raw, CultureInfo.InvariantCulture);
            if (definition.IsBool)
            {
                if (text.Equals("true", StringComparison.OrdinalIgnoreCase)) return "True";
                if (text.Equals("false", StringComparison.OrdinalIgnoreCase)) return "False";
                return null;
            }
            int parsed;
            if (Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) return parsed.ToString(CultureInfo.InvariantCulture);
            return null;
        }

        public static string Serialize(Dictionary<string, string> values)
        {
            List<string> keys = new List<string>(values.Keys);
            keys.Sort(StringComparer.Ordinal);
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("{");
            for (int i = 0; i < keys.Count; i++)
            {
                builder.Append("  \"").Append(keys[i]).Append("\": \"").Append(values[keys[i]]).Append("\"");
                builder.AppendLine(i < keys.Count - 1 ? "," : "");
            }
            builder.Append("}");
            return builder.ToString();
        }

        public static Dictionary<string, object> Parse(string json)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 1024 * 1024;
            Dictionary<string, object> parsed = serializer.Deserialize<Dictionary<string, object>>(json);
            return parsed ?? new Dictionary<string, object>();
        }

        public static ImportResult Import(string json, out Dictionary<string, string> accepted)
        {
            ImportResult result = new ImportResult();
            accepted = new Dictionary<string, string>();
            Dictionary<string, object> parsed = Parse(json);
            foreach (KeyValuePair<string, object> pair in parsed)
            {
                FlagDefinition definition = FlagCatalog.Find(pair.Key);
                string value = definition == null ? null : Normalize(definition, pair.Value);
                if (value == null) { result.Skipped.Add(pair.Key); continue; }
                accepted[pair.Key] = value;
                result.Accepted++;
            }
            return result;
        }
    }

    internal sealed class ProfileStore
    {
        public static string SafeName(string name)
        {
            StringBuilder builder = new StringBuilder();
            foreach (char c in (name ?? "").Trim())
                if (Char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') builder.Append(c);
            string safe = builder.ToString().Trim();
            return safe.Length > 40 ? safe.Substring(0, 40).Trim() : safe;
        }

        private static string PathFor(string name) { return Path.Combine(DataPaths.ProfilesFolder, name + ".json"); }

        public List<string> List()
        {
            List<string> names = new List<string>();
            try
            {
                if (!Directory.Exists(DataPaths.ProfilesFolder)) return names;
                foreach (string file in Directory.GetFiles(DataPaths.ProfilesFolder, "*.json"))
                    names.Add(Path.GetFileNameWithoutExtension(file));
                names.Sort(StringComparer.CurrentCultureIgnoreCase);
            }
            catch (Exception ex) { Diagnostics.Write("Profile list failed: " + ex.Message); }
            return names;
        }

        public bool Save(string name, Dictionary<string, string> values)
        {
            string safe = SafeName(name);
            if (safe.Length == 0) return false;
            try
            {
                Directory.CreateDirectory(DataPaths.ProfilesFolder);
                File.WriteAllText(PathFor(safe), FlagJson.Serialize(values), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { Diagnostics.Write("Profile save failed: " + ex.Message); return false; }
        }

        public Dictionary<string, string> Load(string name, out ImportResult result)
        {
            result = new ImportResult();
            Dictionary<string, string> accepted = new Dictionary<string, string>();
            try
            {
                string path = PathFor(SafeName(name));
                if (File.Exists(path)) result = FlagJson.Import(File.ReadAllText(path, Encoding.UTF8), out accepted);
            }
            catch (Exception ex) { Diagnostics.Write("Profile load failed: " + ex.Message); }
            return accepted;
        }

        public void Delete(string name)
        {
            try { File.Delete(PathFor(SafeName(name))); }
            catch (Exception ex) { Diagnostics.Write("Profile delete failed: " + ex.Message); }
        }
    }

    // Reads and writes the official ClientAppSettings.json for the newest installed Roblox client.
    internal sealed class FlagStore
    {
        public RobloxClientInfo Client { get; private set; }

        public FlagStore() { Refresh(); }

        public void Refresh() { Client = RobloxClientLocator.FindLatest(); }

        public bool HasClient { get { return Client != null; } }

        public static bool RobloxRunning()
        {
            try { return Process.GetProcessesByName("RobloxPlayerBeta").Length > 0; }
            catch { return false; }
        }

        public Dictionary<string, object> ReadDisk()
        {
            if (Client == null || !File.Exists(Client.ConfigFilePath)) return new Dictionary<string, object>();
            return FlagJson.Parse(File.ReadAllText(Client.ConfigFilePath, Encoding.UTF8));
        }

        // Disk values for catalog keys only, normalized to "True"/"False"/integer text.
        public Dictionary<string, string> ReadCatalogValues()
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            Dictionary<string, object> disk = ReadDisk();
            foreach (FlagDefinition definition in FlagCatalog.All)
            {
                object raw;
                if (!disk.TryGetValue(definition.Key, out raw)) continue;
                string value = FlagJson.Normalize(definition, raw);
                if (value != null) result[definition.Key] = value;
            }
            return result;
        }

        public FlagDiff Diff(Dictionary<string, string> pending)
        {
            FlagDiff diff = new FlagDiff();
            Dictionary<string, string> onDisk = ReadCatalogValues();
            foreach (FlagDefinition definition in FlagCatalog.All)
            {
                string want;
                string have;
                bool wanted = pending.TryGetValue(definition.Key, out want);
                bool present = onDisk.TryGetValue(definition.Key, out have);
                if (wanted && (!present || have != want)) diff.Changes[definition.Key] = want;
                else if (!wanted && present) diff.Removals.Add(definition.Key);
            }
            diff.Removals.Sort(StringComparer.Ordinal);
            return diff;
        }

        public void Apply(FlagDiff diff)
        {
            if (Client == null) throw new InvalidOperationException("The Roblox client was not found.");
            Directory.CreateDirectory(Path.GetDirectoryName(Client.ConfigFilePath));
            BackupOriginal();
            Dictionary<string, object> settings = ReadDisk();
            foreach (string key in diff.Removals) settings.Remove(key);
            foreach (KeyValuePair<string, string> change in diff.Changes)
            {
                if (FlagCatalog.Find(change.Key) == null) continue;
                settings[change.Key] = change.Value;
            }
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 1024 * 1024;
            string temporary = Client.ConfigFilePath + ".moonlight.tmp";
            File.WriteAllText(temporary, serializer.Serialize(settings), new UTF8Encoding(false));
            if (File.Exists(Client.ConfigFilePath)) File.Replace(temporary, Client.ConfigFilePath, null);
            else File.Move(temporary, Client.ConfigFilePath);
        }

        private string BackupBase()
        {
            byte[] hash;
            using (SHA256 algorithm = SHA256.Create()) hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(Client == null ? "" : Client.DirectoryPath ?? ""));
            string shortHash = BitConverter.ToString(hash).Replace("-", "").Substring(0, 20);
            return Path.Combine(DataPaths.BackupFolder, "ClientAppSettings-" + shortHash);
        }

        public bool HasBackup
        {
            get
            {
                if (Client == null) return false;
                string baseName = BackupBase();
                return File.Exists(baseName + ".json") || File.Exists(baseName + ".missing");
            }
        }

        private void BackupOriginal()
        {
            string baseName = BackupBase();
            string backupFile = baseName + ".json";
            string absentMarker = baseName + ".missing";
            Directory.CreateDirectory(Path.GetDirectoryName(baseName));
            if (File.Exists(backupFile) || File.Exists(absentMarker)) return;
            if (File.Exists(Client.ConfigFilePath)) File.Copy(Client.ConfigFilePath, backupFile, false);
            else File.WriteAllText(absentMarker, "No ClientAppSettings.json existed before Moonlight applied settings.", Encoding.UTF8);
        }

        public bool Restore()
        {
            if (Client == null) return false;
            string baseName = BackupBase();
            string backupFile = baseName + ".json";
            string absentMarker = baseName + ".missing";
            if (!File.Exists(backupFile) && !File.Exists(absentMarker)) return false;
            if (File.Exists(backupFile))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Client.ConfigFilePath));
                File.Copy(backupFile, Client.ConfigFilePath, true);
                File.Delete(backupFile);
            }
            else if (File.Exists(Client.ConfigFilePath)) File.Delete(Client.ConfigFilePath);
            if (File.Exists(absentMarker)) File.Delete(absentMarker);
            return true;
        }
    }
}
