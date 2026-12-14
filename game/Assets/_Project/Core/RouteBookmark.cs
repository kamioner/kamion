using System;
using System.Collections.Generic;
using System.IO;
using Game.Core.Settings;
using UnityEngine;

namespace Game.Core
{
    /// <summary>VisitIndex is zero-based in the ordered list, including repeated stops.</summary>
    public sealed class RouteBookmark
    {
        public const string FileName = "route-bookmark.json";
        public const int CurrentVersion = 1;
        public IReadOnlyList<string> StopIds { get; }
        public int VisitIndex { get; }

        RouteBookmark(string[] ids, int index)
        {
            StopIds = Array.AsReadOnly(ids);
            VisitIndex = index;
        }

        [Serializable]
        sealed class Document
        {
            public int version = CurrentVersion;
            public string[] stopIds;
            public int visitIndex;
        }

        // The caller supplies an existing profile directory. Never fall back to the active profile.
        public static void Save(string profileDirectory, string[] stopIds, int visitIndex)
        {
            if (string.IsNullOrWhiteSpace(profileDirectory))
                throw new ArgumentException(nameof(profileDirectory));
            if (stopIds == null || Array.Exists(stopIds, string.IsNullOrWhiteSpace))
                throw new ArgumentException(nameof(stopIds));
            if (visitIndex < 0 || visitIndex >= stopIds.Length)
                throw new ArgumentOutOfRangeException(nameof(visitIndex));

            var doc = new Document { stopIds = stopIds, visitIndex = visitIndex };
            File.WriteAllText(Path.Combine(profileDirectory, FileName), JsonUtility.ToJson(doc));
        }

        public static bool TryLoad(string profileDirectory, out RouteBookmark bookmark)
        {
            bookmark = null;
            if (string.IsNullOrWhiteSpace(profileDirectory)) return false;
            string json;
            try { json = File.ReadAllText(Path.Combine(profileDirectory, FileName)); }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }

            // Missing visitIndex must not silently select the first visit.
            var fields = UserJson.ReadObjectOrNull(json);
            if (fields == null || !fields.TryGetValue("version", out var v)
                || !(v is double version) || version != CurrentVersion
                || !fields.TryGetValue("stopIds", out var stops) || !(stops is List<object> list)
                || !fields.TryGetValue("visitIndex", out var i) || !(i is double index)
                || !(index >= 0 && index < list.Count) || index != Math.Truncate(index))
                return false;

            var ids = new string[list.Count];
            for (int j = 0; j < ids.Length; j++)
            {
                if (!(list[j] is string id) || string.IsNullOrWhiteSpace(id)) return false;
                ids[j] = id;
            }
            bookmark = new RouteBookmark(ids, (int)index);
            return true;
        }
    }
}
