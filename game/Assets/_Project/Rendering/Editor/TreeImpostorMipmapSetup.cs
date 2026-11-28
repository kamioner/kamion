using UnityEditor;
using UnityEngine;

namespace Game.Rendering.Editor
{
    /// <summary>Writes the platform-neutral defaults for the tree impostor albedo mipmap group.</summary>
    public static class TreeImpostorMipmapSetup
    {
        public static void EnsureBatch()
        {
            const string group = PcGraphicsTiers.TreeImpostorAlbedoGroup;
            if (!TextureMipmapLimitGroups.HasGroup(group))
                TextureMipmapLimitGroups.CreateGroup(group);

            int previousLevel = QualitySettings.GetQualityLevel();
            try
            {
                for (int level = 0; level < QualitySettings.names.Length; level++)
                {
                    QualitySettings.SetQualityLevel(level, false);
                    QualitySettings.SetTextureMipmapLimitSettings(group, new TextureMipmapLimitSettings
                    {
                        limitBiasMode = TextureMipmapLimitBiasMode.OffsetGlobalLimit,
                        limitBias = 0,
                    });
                }
            }
            finally { QualitySettings.SetQualityLevel(previousLevel, false); }

            AssetDatabase.SaveAssets();
            Debug.Log($"[TREE_IMPOSTOR_MIPMAP_SETUP] {group}: use global limit on all quality levels");
        }
    }
}
