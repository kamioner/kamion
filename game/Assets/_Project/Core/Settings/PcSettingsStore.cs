using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Core.Settings
{
    /// <summary>Read-only view of the PlayerPrefs keys written before ADR 0270 (migration source; tests use a dictionary).</summary>
    public interface ILegacySettingsSource
    {
        bool HasKey(string key);
        string GetString(string key);
        int GetInt(string key);
        float GetFloat(string key);
    }

    /// <summary>PlayerPrefs as the legacy source.</summary>
    public sealed class PlayerPrefsLegacySource : ILegacySettingsSource
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public string GetString(string key) => PlayerPrefs.GetString(key, "");
        public int GetInt(string key) => PlayerPrefs.GetInt(key, 0);
        public float GetFloat(string key) => PlayerPrefs.GetFloat(key, 0f);
    }

    /// <summary>Where the loaded settings came from and what had to be repaired (logged once at startup).</summary>
    public sealed class PcSettingsLoadReport
    {
        public enum Origin { File, Backup, Legacy, Defaults }
        public Origin Source;
        public int FileSchemaVersion;
        public bool Migrated;
        /// <summary>The file was written by a newer game version: known fields were read, and future values are kept on save.</summary>
        public bool FromNewerVersion;
        /// <summary>The main file could not be parsed (kept next to it as <c>.bad</c>).</summary>
        public bool Corrupt;
        public readonly List<string> FixedFields = new List<string>();

        public override string ToString() =>
            "source=" + Source + " fileSchema=" + FileSchemaVersion + " migrated=" + Migrated + " newer=" + FromNewerVersion +
            " corrupt=" + Corrupt + " fixed=[" + string.Join(",", FixedFields) + "]";
    }

    /// <summary>
    /// JSON codec and schema migration of <see cref="PcSettingsData"/> (ADR 0270). Pure: no file system, no Unity objects
    /// besides JsonUtility.
    ///
    /// Migrations:
    /// - legacy (no file): PlayerPrefs keys written before ADR 0270 - <c>diag.qualityTier</c> (start menu / -tier),
    ///   <c>diag.targetFps</c> (start menu fps buttons), <c>ui.hudScale</c> (ADR 0265, #131) - become schema 1 fields;
    /// - schema 0 / missing <c>schemaVersion</c>: same layout as 1 (fields missing in the file keep their defaults);
    /// - schema newer than <see cref="PcSettingsData.CurrentSchemaVersion"/>: known fields are read, the report says so.
    /// Every path ends in <see cref="PcSettingsData.Sanitize"/>.
    /// </summary>
    public static class PcSettingsJson
    {
        public const string LegacyTierKey = "diag.qualityTier";
        public const string LegacyFpsKey = "diag.targetFps";
        /// <summary>Same key as <c>UiPreferences.PrefHudScale</c> of ADR 0265 (#131).</summary>
        public const string HudScaleKey = "ui.hudScale";

        public static string ToJson(PcSettingsData d) => JsonUtility.ToJson(d, true);

        /// <summary>Parses a settings file. Null when the text is not usable JSON of an object (caller falls back).</summary>
        public static PcSettingsData TryParse(string json, PcSettingsLoadReport report)
        {
            if (UserJson.ReadObjectOrNull(json) == null) return null;
            var d = PcSettingsData.Defaults();
            d.schemaVersion = 0;
            try { JsonUtility.FromJsonOverwrite(json, d); }
            catch (Exception) { return null; }
            return Migrate(d, d.schemaVersion, report);
        }

        /// <summary>Upgrades a parsed object from <paramref name="fileVersion"/> to the current schema, then sanitizes.</summary>
        public static PcSettingsData Migrate(PcSettingsData d, int fileVersion, PcSettingsLoadReport report)
        {
            if (report != null)
            {
                report.FileSchemaVersion = fileVersion;
                report.Migrated = fileVersion < PcSettingsData.CurrentSchemaVersion;
                report.FromNewerVersion = fileVersion > PcSettingsData.CurrentSchemaVersion;
            }
            // 0 -> 1: no field renames (the pre-release file had the same layout); missing fields already hold defaults.
            // Future: "if (fileVersion < 2) { ... }" blocks go here, oldest first.
            return d.Sanitize(report?.FixedFields);
        }

        /// <summary>Schema 1 from the PlayerPrefs keys of the start menu / ADR 0265; null when none of them exists.</summary>
        public static PcSettingsData FromLegacy(ILegacySettingsSource src, PcSettingsLoadReport report)
        {
            if (src == null) return null;
            bool any = false;
            var d = PcSettingsData.Defaults();
            if (src.HasKey(LegacyTierKey))
            {
                string id = TierChoices.FromQualityLevel(src.GetString(LegacyTierKey));
                if (id != null) { d.graphicsTier = id; any = true; }
            }
            if (src.HasKey(LegacyFpsKey))
            {
                int fps = src.GetInt(LegacyFpsKey);
                if (fps > 0) { d.fpsCap = PcSettingsData.IsAllowedFpsCap(fps) ? fps : d.fpsCap; any = true; }
            }
            if (src.HasKey(HudScaleKey)) { d.hudScale = src.GetFloat(HudScaleKey); any = true; }
            if (!any) return null;
            if (report != null) { report.Migrated = true; report.FileSchemaVersion = 0; }
            return d.Sanitize(report?.FixedFields);
        }
    }

    /// <summary>
    /// The settings file <c>&lt;persistentDataPath&gt;/settings_pc.json</c> (ADR 0270). Atomic save: write <c>.tmp</c>, flush to
    /// disk, then replace the file (valid previous version kept as <c>.bak</c>). Load order: file ->
    /// <c>.bak</c> -> legacy PlayerPrefs -> defaults. An unreadable file is
    /// renamed to <c>.bad</c> (kept for diagnosis) instead of being silently overwritten.
    /// </summary>
    public sealed class PcSettingsStore
    {
        public const string FileName = "settings_pc.json";

        readonly ILegacySettingsSource m_Legacy;

        public string Directory { get; }
        public string FilePath { get; }
        public string BackupPath => FilePath + ".bak";
        public string TempPath => FilePath + ".tmp";
        public string CorruptPath => FilePath + ".bad";

        public PcSettingsStore(string directory, ILegacySettingsSource legacy = null)
        {
            Directory = directory;
            FilePath = Path.Combine(directory, FileName);
            m_Legacy = legacy;
        }

        public bool Exists => File.Exists(FilePath);

        public PcSettingsData Load(out PcSettingsLoadReport report)
        {
            report = new PcSettingsLoadReport();
            if (File.Exists(FilePath))
            {
                var d = PcSettingsJson.TryParse(ReadOrNull(FilePath), report);
                if (d != null) { report.Source = PcSettingsLoadReport.Origin.File; return d; }
                report.Corrupt = true;
                report.FixedFields.Clear();
                TryMove(FilePath, CorruptPath);
            }
            if (File.Exists(BackupPath))
            {
                var d = PcSettingsJson.TryParse(ReadOrNull(BackupPath), report);
                if (d != null) { report.Source = PcSettingsLoadReport.Origin.Backup; return d; }
                report.FixedFields.Clear();
            }
            var legacy = PcSettingsJson.FromLegacy(m_Legacy, report);
            if (legacy != null) { report.Source = PcSettingsLoadReport.Origin.Legacy; return legacy; }
            report.Source = PcSettingsLoadReport.Origin.Defaults;
            return PcSettingsData.Defaults();
        }

        /// <summary>Sanitizes and writes a copy. A valid previous version stays readable after a failed promotion.</summary>
        public void Save(PcSettingsData data) => Save(data, File.Replace, File.Move);

        internal void Save(PcSettingsData data, Action<string, string, string, bool> replace, Action<string, string> move)
        {
            var copy = data.Clone().Sanitize();
            string json = PcSettingsJson.ToJson(copy);
            string prior = File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;
            var report = new PcSettingsLoadReport();
            var baseline = PcSettingsJson.TryParse(prior, report);
            bool primaryIsValid = baseline != null;
            if (!primaryIsValid && File.Exists(BackupPath))
            {
                prior = File.ReadAllText(BackupPath);
                baseline = PcSettingsJson.TryParse(prior, report);
            }
            if (baseline != null)
            {
                var document = UserJson.ReadRawObjectOrNull(prior);
                var changes = UserJson.ReadRawObjectOrNull(json);
                if (report.FromNewerVersion)
                    KeepChangedFields(changes, UserJson.ReadRawObjectOrNull(PcSettingsJson.ToJson(baseline)));
                ApplyFields(document, changes);
                json = UserJson.WriteRawObject(document);
            }
            System.IO.Directory.CreateDirectory(Directory);
            using (var fs = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var w = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
            {
                w.Write(json);
                w.Flush();
                fs.Flush(true);
            }
            if (File.Exists(FilePath))
            {
                try { replace(TempPath, FilePath, primaryIsValid ? BackupPath : CorruptPath, true); return; }
                catch (PlatformNotSupportedException) { }
                catch (IOException) { }
                // Replace may have already moved the previous file. Keep any backup it left in place.
                if (File.Exists(FilePath))
                {
                    if (primaryIsValid)
                    {
                        if (File.Exists(BackupPath)) File.Delete(BackupPath);
                        move(FilePath, BackupPath);
                    }
                    else
                        TryMove(FilePath, CorruptPath);
                }
            }
            move(TempPath, FilePath);
        }

        // Compare the older game's sanitized views, leaving unchanged fields in their original, possibly newer format.
        static void KeepChangedFields(Dictionary<string, object> changes, Dictionary<string, object> baseline)
        {
            foreach (var field in baseline)
            {
                if (!changes.TryGetValue(field.Key, out var value)) continue;
                if (value is Dictionary<string, object> child && field.Value is Dictionary<string, object> previous)
                {
                    KeepChangedFields(child, previous);
                    if (child.Count == 0) changes.Remove(field.Key);
                }
                else if (Equals(value, field.Value)) changes.Remove(field.Key);
            }
        }

        static void ApplyFields(Dictionary<string, object> document, Dictionary<string, object> changes)
        {
            foreach (var field in changes)
            {
                if (field.Value is Dictionary<string, object> child &&
                    document.TryGetValue(field.Key, out var original) && original is Dictionary<string, object> existing)
                    ApplyFields(existing, child);
                else document[field.Key] = field.Value;
            }
        }

        static string ReadOrNull(string path)
        {
            try { return File.ReadAllText(path); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        static void TryMove(string from, string to)
        {
            try
            {
                if (File.Exists(to)) File.Delete(to);
                File.Move(from, to);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
