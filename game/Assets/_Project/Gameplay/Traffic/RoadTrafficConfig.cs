using System;

namespace Game.Gameplay.Traffic
{
    /// <summary>
    /// Street traffic on the delivery corridors (D103, docs/studio/swiat.md). Resources/Nav/road_traffic.authored.json.
    /// Every number is a WORKING_VALUE to be tuned in the game; SI units unless the name says otherwise.
    /// </summary>
    [Serializable]
    public sealed class RoadTrafficConfig
    {
        public const string ResourcePath = "Nav/road_traffic.authored";
        public const string Schema = "truck-sim-pl/road-traffic/1";

        [Serializable]
        public sealed class Route
        {
            /// <summary>Delivery whose planned path gives the carriageway.</summary>
            public string trip = "";
            /// <summary>Use only the last / first metres of that path (0 = no limit from this end).</summary>
            public float lastM, firstM;
        }

        public string schema = Schema;
        public Route[] routes = Array.Empty<Route>();
        /// <summary>Cars alive at once (pool size). 0 = no traffic.</summary>
        public int maxCars = 8;
        /// <summary>Straights: distance kept from every junction and the shortest usable section.</summary>
        public float junctionMarginM = 40f, minSectionM = 350f;
        public float laneWidthM = 3.5f, defaultLimitKmh = 50f;
        /// <summary>A car appears / disappears only this far away, or this far behind the camera and the truck.</summary>
        public float hideM = 350f, hideBehindM = 150f;
        /// <summary>Seconds between two cars met / two cars pulling away in front / two overtaking cars.</summary>
        public float oncomingMinS = 8f, oncomingMaxS = 18f;
        public float aheadMinS = 20f, aheadMaxS = 45f;
        public float overtakeMinS = 15f, overtakeMaxS = 35f;

        public bool Valid =>
            schema == Schema && routes != null && maxCars >= 0 && maxCars <= 32 && junctionMarginM >= 0f && minSectionM > 0f &&
            laneWidthM > 2.5f && laneWidthM < 5f && defaultLimitKmh > 0f && hideBehindM >= 50f && hideM >= hideBehindM &&
            oncomingMinS > 0f && oncomingMaxS >= oncomingMinS && aheadMinS > 0f && aheadMaxS >= aheadMinS &&
            overtakeMinS > 0f && overtakeMaxS >= overtakeMinS;
    }
}
