using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Read-only data parsed on worker threads while the loading screen is up (route graph, navigation map, tile graph, route
    /// links), keyed by resource path. The ordinary loaders ask here first, so the frame that builds the drive does not parse
    /// the same files again. Filled and cleared by Game.Gameplay.GameLoader; empty = every loader works as before.
    /// Main thread only.
    /// </summary>
    public static class StartupPrepared
    {
        static readonly Dictionary<string, object> s_Items = new Dictionary<string, object>(StringComparer.Ordinal);

        public static int Count => s_Items.Count;

        public static void Put(string path, object value)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("path", nameof(path));
            if (value != null) s_Items[path] = value;
        }

        public static bool TryGet<T>(string path, out T value) where T : class
        {
            value = path != null && s_Items.TryGetValue(path, out object o) ? o as T : null;
            return value != null;
        }

        public static void Clear() => s_Items.Clear();
    }
}
