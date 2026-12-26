using System.Globalization;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// "The loading screen covers the game": the world scene may spread its start over frames, the menu key does nothing and
    /// PC measurements wait. Off = a scene starts in one go, as tests and direct scene loads expect.
    /// </summary>
    public static class StartupGate
    {
        static double s_Last;

        public static bool Active { get; private set; }

        public static void Open() { Active = true; s_Last = Time.realtimeSinceStartupAsDouble; }

        public static void Close() => Active = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Active = false; StartupPrepared.Clear(); }

        /// <summary>Starts a chain of <see cref="Mark"/> times (nothing is logged).</summary>
        public static void MarkStart() => s_Last = Time.realtimeSinceStartupAsDouble;

        /// <summary>Logs the time since the previous mark: what a long frame of the start is made of. Only behind the loading screen.</summary>
        public static void Mark(string name)
        {
            if (!Active) return;
            double now = Time.realtimeSinceStartupAsDouble;
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[STARTUP] mark={0} ms={1:F0} t={2:F2}s", name, (now - s_Last) * 1000, now));
            s_Last = now;
        }
    }
}
