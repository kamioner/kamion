using UnityEngine;

namespace Game.UI.Skins
{
    /// <summary>The authored place and client names, loaded once.</summary>
    public static class PlaceCatalog
    {
        const string ResourcePath = "Nav/place_names.authored";
        static PlaceNames current;

        public static PlaceNames Current => current ??= Load();

        static PlaceNames Load()
        {
            var file = Resources.Load<TextAsset>(ResourcePath);
            if (!file) Debug.LogWarning("[UI] Resources/" + ResourcePath + " missing, places show as " + PlaceNames.Unknown);
            return new PlaceNames(file ? JsonUtility.FromJson<PlaceNamesData>(file.text) : null);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => current = null;
    }
}
