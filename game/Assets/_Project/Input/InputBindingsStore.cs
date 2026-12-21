using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Game.Core.Settings;

namespace Game.Controls
{
    /// <summary>Player adjustments of the pad / keyboard feel (settings screen), stored with the binding overrides.</summary>
    public struct PadUserTuning
    {
        public const float DeadZoneMin = 0f, DeadZoneMax = 0.4f;
        public const float ExponentMin = 1f, ExponentMax = 3f;
        public const float SpeedLimitMin = 0.5f, SpeedLimitMax = 2f;
        public const float KeySpeedMin = 0.5f, KeySpeedMax = 2f;

        /// <summary>Steering-stick inner dead zone (fraction of travel).</summary>
        public float StickDeadZone;
        /// <summary>Steering-stick curve exponent (1 linear .. 3).</summary>
        public float StickExponent;
        /// <summary>Scale of the lateral-acceleration limit of the speed-dependent steering amplitude (1 = shipped; 2 = twice the lock at speed).</summary>
        public float SpeedLimitScale;
        /// <summary>Scale of the keyboard steering rate (1 = shipped).</summary>
        public float KeySteerScale;

        public static PadUserTuning From(PadKeyboardFeel feel)
        {
            feel = feel ?? PadKeyboardFeel.Defaults();
            return new PadUserTuning { StickDeadZone = feel.stickDeadZone, StickExponent = feel.stickExponent, SpeedLimitScale = 1f, KeySteerScale = 1f };
        }

        public void Clamp(PadUserTuning fallback)
        {
            StickDeadZone = Safe(StickDeadZone, DeadZoneMin, DeadZoneMax, fallback.StickDeadZone);
            StickExponent = Safe(StickExponent, ExponentMin, ExponentMax, fallback.StickExponent);
            SpeedLimitScale = Safe(SpeedLimitScale, SpeedLimitMin, SpeedLimitMax, fallback.SpeedLimitScale);
            KeySteerScale = Safe(KeySteerScale, KeySpeedMin, KeySpeedMax, fallback.KeySteerScale);
        }

        static float Safe(float v, float lo, float hi, float fb) => float.IsNaN(v) || float.IsInfinity(v) ? fb : (v < lo ? lo : v > hi ? hi : v);
    }

    /// <summary>
    /// Persistence of the input binding overrides (Input System <c>SaveBindingOverridesAsJson</c> text, kept opaque) and
    /// of <see cref="PadUserTuning"/> in one versioned JSON file (ADR 0264):
    /// <code>{"schema":1,"stickDeadZone":0.12,"stickExponent":1.8,"speedLimitScale":1,"keySteerScale":1,"overrides":"{\"bindings\":[...]}"}</code>
    /// Schema 0 = a bare overrides document (what <c>SaveBindingOverridesAsJson</c> writes) - migrated with default tuning.
    /// The file is written atomically (temp + replace): the process may be killed at any moment. Pure .NET (no Unity
    /// API) so the round trip is tested without the player; not used in the driving loop (allocates).
    /// </summary>
    public sealed class InputBindingsStore
    {
        public const int CurrentSchema = 1;
        public const string FileName = "input_bindings.json";

        /// <summary>
        /// Action-path renames applied when a save is loaded (old "Map/Action" → new). Empty in v1; the place where a
        /// merge with another naming (e.g. ADR 0261) keeps players' saved bindings (ADR 0264 section "Scalenie").
        /// </summary>
        public static readonly string[,] ActionRenames = new string[0, 2];

        public int Schema = CurrentSchema;
        string futureFields;
        public PadUserTuning Tuning;
        /// <summary>Opaque Input System overrides JSON; empty = defaults.</summary>
        public string OverridesJson = "";

        public static InputBindingsStore Defaults(PadKeyboardFeel feel) => new InputBindingsStore { Tuning = PadUserTuning.From(feel) };

        // ------------------------------------------------------------------ serialise

        public string ToJson()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(256 + (OverridesJson?.Length ?? 0));
            sb.Append("{\"schema\":").Append(Math.Max(CurrentSchema, Schema).ToString(ci));
            sb.Append(",\"stickDeadZone\":").Append(Tuning.StickDeadZone.ToString("R", ci));
            sb.Append(",\"stickExponent\":").Append(Tuning.StickExponent.ToString("R", ci));
            sb.Append(",\"speedLimitScale\":").Append(Tuning.SpeedLimitScale.ToString("R", ci));
            sb.Append(",\"keySteerScale\":").Append(Tuning.KeySteerScale.ToString("R", ci));
            sb.Append(",\"overrides\":");
            AppendString(sb, OverridesJson ?? "");
            sb.Append(futureFields);
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>Decodes an outer document and leaves embedded overrides opaque. Older schemas are migrated.</summary>
        public static InputBindingsStore FromJson(string text, PadKeyboardFeel feel)
        {
            var fields = UserJson.ReadObjectOrNull(text);
            return fields == null ? Defaults(feel) : Decode(text, fields, feel);
        }

        static InputBindingsStore Decode(string text, Dictionary<string, object> fields, PadKeyboardFeel feel)
        {
            var s = Defaults(feel);
            if (!fields.ContainsKey("schema") && fields.ContainsKey("bindings"))
            {
                // Schema 0: the bare Input System document. Keep the original JSON for Input System.
                s.OverridesJson = text.Trim();
            }
            else
            {
                if (fields.TryGetValue("schema", out var value) && value is double version &&
                    version > CurrentSchema && version <= int.MaxValue && version == Math.Truncate(version))
                {
                    s.Schema = (int)version;
                    s.futureFields = FutureFields(text);
                }
                var fallback = s.Tuning;
                s.Tuning.StickDeadZone = ReadFloat(fields, "stickDeadZone", fallback.StickDeadZone);
                s.Tuning.StickExponent = ReadFloat(fields, "stickExponent", fallback.StickExponent);
                s.Tuning.SpeedLimitScale = ReadFloat(fields, "speedLimitScale", fallback.SpeedLimitScale);
                s.Tuning.KeySteerScale = ReadFloat(fields, "keySteerScale", fallback.KeySteerScale);
                s.Tuning.Clamp(fallback);
                if (fields.TryGetValue("overrides", out var overrides) && overrides is string json)
                    s.OverridesJson = json;
            }
            s.OverridesJson = RenameActions(s.OverridesJson, ActionRenames);
            return s;
        }

        // UserJson already validated the document. Split only at root boundaries so future
        // values retain their original literals (including integers beyond double precision).
        static string FutureFields(string text)
        {
            var members = new Dictionary<string, string>(StringComparer.Ordinal);
            int start = text.IndexOf('{') + 1, depth = 0;
            bool quoted = false;
            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted)
                {
                    if (c == '\\') i++;
                    else if (c == '"') quoted = false;
                    continue;
                }
                if (c == '"') quoted = true;
                else if (c == '{' || c == '[') depth++;
                else if (depth == 0 && (c == ',' || c == '}'))
                {
                    string member = text.Substring(start, i - start).Trim();
                    // Decode escaped keys too. Match UserJson's last-value-wins behaviour.
                    foreach (string key in UserJson.ReadObjectOrNull("{" + member + "}").Keys)
                    {
                        if (key != "schema" && key != "stickDeadZone" && key != "stickExponent" &&
                            key != "speedLimitScale" && key != "keySteerScale" && key != "overrides")
                            members[key] = member;
                    }
                    start = i + 1;
                }
                else if (c == '}' || c == ']') depth--;
            }
            return members.Count == 0 ? "" : "," + string.Join(",", members.Values);
        }

        static float ReadFloat(Dictionary<string, object> fields, string key, float fallback) =>
            fields.TryGetValue(key, out var value) && value is double number ? (float)number : fallback;

        // After UserJson validates the document, locate string tokens and container boundaries without
        // reserializing unknown fields or converting their numeric literals.
        static readonly Regex BindingJsonToken = new Regex(
            @"(?<text>""(?:[^""\\]|\\.)*"")(?<colon>[ \t\r\n]*:)?|[{}\[\]]|[^ \t\r\n,:{}\[\]""]+",
            RegexOptions.CultureInvariant);

        /// <summary>Renames the action path in each top-level binding, preserving the rest of the document.</summary>
        public static string RenameActions(string overridesJson, string[,] renames)
        {
            if (string.IsNullOrEmpty(overridesJson) || renames == null || renames.GetLength(0) == 0)
                return overridesJson ?? "";
            if (!HasBindingList(overridesJson)) return overridesJson;

            StringBuilder output = null;
            int depth = 0, copied = 0;
            bool inBindings = false, inBindingObject = false;
            for (var token = BindingJsonToken.Match(overridesJson); token.Success; token = token.NextMatch())
            {
                string text = token.Value;
                if (text == "{" || text == "[")
                {
                    if (depth == 2 && inBindings) inBindingObject = text == "{";
                    depth++;
                }
                else if (text == "}" || text == "]")
                {
                    depth--;
                    if (depth == 1) inBindings = false;
                    if (depth == 2) inBindingObject = false;
                }
                else if (token.Groups["colon"].Success)
                {
                    if (depth == 1 && DecodeStringToken(token.Groups["text"].Value) == "bindings")
                        inBindings = token.NextMatch().Value == "[";
                    else if (depth == 3 && inBindingObject && DecodeStringToken(token.Groups["text"].Value) == "action")
                    {
                        var value = token.NextMatch();
                        if (!value.Groups["text"].Success) continue;

                        string original = DecodeStringToken(value.Value);
                        string renamed = original;
                        for (int i = 0; i < renames.GetLength(0); i++)
                        {
                            if (renamed.Length > 0 && renamed == renames[i, 0] && renames[i, 1] != null)
                                renamed = renames[i, 1];
                        }
                        if (original == renamed) continue;

                        output = output ?? new StringBuilder(overridesJson.Length);
                        output.Append(overridesJson, copied, value.Index - copied);
                        AppendString(output, renamed);
                        copied = value.Index + value.Length;
                    }
                }
            }

            return output == null ? overridesJson
                : output.Append(overridesJson, copied, overridesJson.Length - copied).ToString();
        }

        static string DecodeStringToken(string quoted) => quoted.IndexOf('\\') < 0
            ? quoted.Substring(1, quoted.Length - 2)
            : (string)UserJson.ReadObjectOrNull("{\"value\":" + quoted + "}")["value"];

        // ------------------------------------------------------------------ files

        /// <summary>Atomic write: temp file in the same folder, then replace (or move when no file yet).</summary>
        public void SaveToFile(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, ToJson(), new UTF8Encoding(false));
            if (!File.Exists(path)) { File.Move(tmp, path); return; }
            try { File.Replace(tmp, path, null); }
            catch (PlatformNotSupportedException) { File.Delete(path); File.Move(tmp, path); }   // UNVERIFIED on every IL2CPP target
        }

        /// <summary>Reads a saved file and keeps a .bad copy when either JSON document is damaged.</summary>
        public static InputBindingsStore LoadFromFile(string path, PadKeyboardFeel feel)
        {
            string text;
            try { text = File.ReadAllText(path, Encoding.UTF8); }
            catch (IOException) { return Defaults(feel); }
            catch (UnauthorizedAccessException) { return Defaults(feel); }

            var fields = UserJson.ReadObjectOrNull(text);
            if (fields == null)
            {
                KeepCorruptCopy(path);
                return Defaults(feel);
            }

            var store = Decode(text, fields, feel);
            bool invalidField = fields.TryGetValue("overrides", out var overrides) && overrides != null && !(overrides is string);
            if (invalidField || (!string.IsNullOrWhiteSpace(store.OverridesJson) && !HasBindingList(store.OverridesJson)))
            {
                KeepCorruptCopy(path);
                store.OverridesJson = "";
            }
            return store;
        }

        static bool HasBindingList(string json)
        {
            var fields = UserJson.ReadObjectOrNull(json);
            return fields != null && fields.TryGetValue("bindings", out var bindings) && bindings is List<object> list
                && list.TrueForAll(entry => entry is Dictionary<string, object>);
        }

        static void KeepCorruptCopy(string path)
        {
            // Keep the original as well: valid tuning in a damaged wrapper is still useful on the next startup.
            try { File.Copy(path, path + ".bad", overwrite: true); }
            catch (IOException ex)
            {
#if UNITY_5_3_OR_NEWER
                UnityEngine.Debug.LogWarning($"[INPUT] Cannot keep corrupt bindings copy '{path}.bad': {ex.Message}");
#else
                _ = ex;
#endif
            }
            catch (UnauthorizedAccessException ex)
            {
#if UNITY_5_3_OR_NEWER
                UnityEngine.Debug.LogWarning($"[INPUT] Cannot keep corrupt bindings copy '{path}.bad': {ex.Message}");
#else
                _ = ex;
#endif
            }
        }

#if UNITY_5_3_OR_NEWER
        /// <summary>Default location: <c>Application.persistentDataPath/input_bindings.json</c>.</summary>
        public static string DefaultPath => Path.Combine(UnityEngine.Application.persistentDataPath, FileName);
#endif

        // ------------------------------------------------------------------ JSON string encoding

        static void AppendString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
