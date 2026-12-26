using Game.UI.Navigation;

// Offline scene boundaries only. The menu, its model and all file access use the game sources.
namespace UnityEngine
{
    public static class Debug
    {
        public static void Log(string message) { }
        public static void LogWarning(string message) { }
    }
}

namespace Game.UI
{
    public class BootMenu { public const string PrefRegion = "region"; }
    public class BootRegionChoice { public string Id; public bool Available, NoStart; }
    public class StartMenuOptions
    {
        public string LightingId => "";
        public string StartLine(string text) => text;
    }
}

namespace Game.UI.Navigation
{
    public class NavTripData { public string label; public string[] tiles; }
    public class CareerCatalog
    {
        public static CareerCatalog LoadTrips() => new CareerCatalog();
        public NavTripData Find(string id) => new NavTripData
            { label = "Opakowania · Zakład → Magazyn", tiles = new[] { "dw678-06", "dw669-wiadukt" } };
    }
}

namespace Game.UI.Skins
{
    public static class PlaceCatalog { public static PlaceNames Current = new PlaceNames(null); }
}

namespace Game.Gameplay
{
    public static class FirstCourseCoach
    {
        public static NavTripData StartCourse => CareerCatalog.LoadTrips().Find("przejmij-zestaw");
        public static void Restart() { }
    }

    public static class StartRequest
    {
        public static void SetFirstCourse(string region, string lighting) { }
        public static void SetRegion(string label, string region, float distance, string lighting) { }
    }
}
