using UnityEngine;

namespace Game.Controls
{
    /// <summary>How much help the player wants while backing up to a dock. Stored as int; do not renumber.</summary>
    public enum DockAssistLevel { Off = 0, Outline = 1, Full = 2 }

    /// <summary>
    /// Player setting of the docking help. Off = nothing drawn. Outline = the place painted on the ground and the result.
    /// Full = also the predicted trailer path and the readings at the reversing camera (default, for a new player).
    /// </summary>
    public static class DockAssist
    {
        public const string PrefLevel = "ui.dockAssist";
        public const DockAssistLevel Default = DockAssistLevel.Full;

        static bool s_Loaded;
        static DockAssistLevel s_Level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Loaded = false;

        public static DockAssistLevel Level
        {
            get
            {
                if (!s_Loaded)
                {
                    s_Level = Parse(PlayerPrefs.GetInt(PrefLevel, (int)Default));
                    s_Loaded = true;
                }
                return s_Level;
            }
            set
            {
                s_Level = Parse((int)value);
                s_Loaded = true;
                PlayerPrefs.SetInt(PrefLevel, (int)s_Level);
            }
        }

        public static DockAssistLevel Parse(int stored) =>
            stored >= (int)DockAssistLevel.Off && stored <= (int)DockAssistLevel.Full ? (DockAssistLevel)stored : Default;
    }
}
