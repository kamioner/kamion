using UnityEngine;

namespace Game.UI.Skins
{
    /// <summary>The authored place and client names, loaded once.</summary>
    public static class PlaceCatalog
    {
        const string ResourcePath = "Nav/place_names.authored";
        static PlaceNames current;

        public static PlaceNames Current => current ??= Load();

        static CoursePreviewData previews;
        /// <summary>Length, time and map line of the jobs.</summary>
        public static CoursePreviewData Previews => previews ??= Read<CoursePreviewData>("Nav/course_previews") ?? new CoursePreviewData();

        public static CoursePreview Preview(string id) =>
            Previews.Find(id) ?? Previews.Find(Navigation.CareerCatalog.LoadDefault().PreviewId(id));

        static T Read<T>(string path) where T : class
        {
            var file = Resources.Load<TextAsset>(path);
            if (!file) Debug.LogWarning("[UI] Resources/" + path + " missing");
            return file ? JsonUtility.FromJson<T>(file.text) : null;
        }

        static PlaceNames Load()
        {
            return new PlaceNames(Read<PlaceNamesData>(ResourcePath));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { current = null; previews = null; }
    }
}
