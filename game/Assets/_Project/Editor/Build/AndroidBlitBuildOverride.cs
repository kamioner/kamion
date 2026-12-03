using System;
using UnityEditor;

namespace Game.Editor.Build
{
    /// <summary>ADR 0241 / B-113: APK-only override for the Android presentation path.</summary>
    public static class AndroidBlitBuildOverride
    {
        public const AndroidBlitType Baseline = AndroidBlitType.Always;

        public static AndroidBlitType Parse(string value) => value switch
        {
            "0" => Baseline,
            "2" => AndroidBlitType.Auto,
            _ => throw new ArgumentException("-androidBlit expects 0 (Always) or 2 (Auto)."),
        };

        public static T DuringBuild<T>(AndroidBlitType? mode, Func<T> build)
        {
            if (!mode.HasValue) return build();

            var previous = PlayerSettings.Android.blitType;
            try
            {
                PlayerSettings.Android.blitType = mode.Value;
                return build();
            }
            finally
            {
                PlayerSettings.Android.blitType = previous;
            }
        }
    }
}
