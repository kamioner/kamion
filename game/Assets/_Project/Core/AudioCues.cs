using UnityEngine;

namespace Game.Core
{
    /// <summary>Vehicle sound cues requested by UI / gameplay that have no physics source yet (ADR 0142).</summary>
    public enum AudioCue { None = 0, HornTap = 1, DoorOpen = 2, DoorClose = 3, DockBump = 4 }

    /// <summary>
    /// One-slot mailbox from the UI (Game.UI, e.g. the settings preview row) to the vehicle audio (Game.Gameplay), which
    /// does not reference each other. The audio controller polls <see cref="TryTake"/> every frame (no allocation); the
    /// horn hold state is a plain flag set by an input source (keyboard H in the lab).
    /// </summary>
    public static class AudioCues
    {
        static AudioCue s_Pending;

        /// <summary>Horn button held (keyboard / pad / tests). Read by the vehicle audio every frame.</summary>
        public static bool HornHeld;

        /// <summary>Horn button held on the PC HUD. Kept separate so input polling does not overwrite pointer holds.</summary>
        public static bool HornHudHeld;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Pending = AudioCue.None;
            HornHeld = false;
            HornHudHeld = false;
        }

        /// <summary>True when either a driving binding or the HUD horn button is held.</summary>
        public static bool AnyHornHeld => HornHeld || HornHudHeld;

        public static void Request(AudioCue cue) => s_Pending = cue;

        public static bool TryTake(out AudioCue cue)
        {
            cue = s_Pending;
            s_Pending = AudioCue.None;
            return cue != AudioCue.None;
        }
    }
}
