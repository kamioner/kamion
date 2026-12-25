using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Start choice made in the Boot menu, consumed once by <see cref="DrivingLabBootstrap"/> in the next scene.
    /// Carries the same values as the launch arguments route_s / route_end (route distance in metres), so a menu start
    /// and an adb start behave identically; an explicit launch argument still wins.
    /// </summary>
    public static class StartRequest
    {
        /// <summary>Gate 3 samples (docs/plan/STAGE-3.md section 2): G3-A s 12-450 m, G3-B s 1232-1718 m.</summary>
        public const float G3AStartS = 12f, G3AEndS = 450f, G3BStartS = 1232f, G3BEndS = 1718f;

        public static bool Pending { get; private set; }
        public static float RouteS { get; private set; } = -1f;
        public static float RouteEndS { get; private set; } = -1f;
        public static string Label { get; private set; } = "";

        /// <summary>Lighting preset id from the start menu (overcast | lowsun | dusk); "" = scene default. Read once by
        /// <see cref="ConsumeLighting"/>; an explicit launch argument lighting=... still wins.</summary>
        public static string Lighting { get; private set; } = "";

        /// <summary>Region id of a region start from the menu (ADR 0229); "" = the scene's own start. Read once by
        /// <see cref="ConsumeRegion"/> in the region scene (start log: road of the start point).</summary>
        public static string Region { get; private set; } = "";

        /// <summary>Region start (ADR 0229): spawn at <paramref name="routeS"/> on the region's start route, free driving (no end).</summary>
        public static void SetRegion(string label, string region, float routeS, string lighting = "")
        {
            Set(label, routeS, -1f, lighting);
            Region = region ?? "";
        }

        /// <summary>The menu entry "Pierwszy kurs" was chosen: propose the course after the start. Read once.</summary>
        public static bool FirstCourse { get; private set; }

        /// <summary>No route distance: a start with one would skip the pickup yard, where the offer is.</summary>
        public static void SetFirstCourse(string region, string lighting = "")
        {
            SetRegion("first course", region, -1f, lighting);
            FirstCourse = true;
        }

        public static bool ConsumeFirstCourse()
        {
            bool f = FirstCourse; FirstCourse = false;
            return f;
        }

        /// <summary>Returns the menu's region choice once and clears it.</summary>
        public static string ConsumeRegion()
        {
            string r = Region; Region = "";
            return r;
        }

        public static void Set(string label, float routeS, float routeEndS, string lighting = "")
        {
            Pending = true; Label = label; RouteS = routeS; RouteEndS = routeEndS; Lighting = lighting ?? ""; Region = ""; FirstCourse = false;
            Debug.Log($"[START] menu choice '{label}' route_s={routeS} route_end={routeEndS} lighting={Lighting}");
        }

        /// <summary>Returns the menu's lighting choice once and clears it.</summary>
        public static string ConsumeLighting()
        {
            string l = Lighting; Lighting = "";
            return l;
        }

        /// <summary>Message for the start menu after a start that found no free place for the combination (ADR 0277);
        /// "" = none. Set by the region scene, shown once by the Boot menu.</summary>
        public static string StartFailure { get; private set; } = "";

        /// <summary>ADR 0277: the region scene could not place the combination; the Boot menu shows <paramref name="message"/> once.</summary>
        public static void SetStartFailure(string message)
        {
            StartFailure = message ?? "";
            Pending = false; RouteS = -1f; RouteEndS = -1f;
        }

        /// <summary>Returns the start-failure message once and clears it ("" = none).</summary>
        public static string ConsumeStartFailure()
        {
            string m = StartFailure; StartFailure = "";
            return m;
        }

        /// <summary>Returns the pending request once and clears it.</summary>
        public static bool Consume(out float routeS, out float routeEndS)
        {
            routeS = RouteS; routeEndS = RouteEndS;
            bool had = Pending;
            Pending = false; RouteS = -1f; RouteEndS = -1f;
            return had;
        }
    }
}
