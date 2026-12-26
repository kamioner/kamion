using System;
using Game.Core.Navigation;

namespace Game.Gameplay
{
    /// <summary>DW678 towards Białystok. Survey in docs/studio/swiat.md. Distances use the combined GPS path,
    /// not the traffic simulation's longer line. Absolute positions reject a detour with the same remaining distance.</summary>
    internal struct ReturnLandmarks
    {
        public const string Trip = "etap2-powrot";
        // All three end at the same dock. The position and remaining distance gates below
        // still exclude detours, including a return to the same tile from the opposite side.
        public static bool Supports(string id) =>
            id == Trip || id == "etap2-powrot-staly" || id == "przejmij-zestaw";

        const float Duration = 4f, TurnClearanceM = 310f; // WORKING_VALUE
        int current;
        float seconds;

        public string Tick(in NavGuidance gps, double x, double y, float speedMs, bool blocked, float dt, ref int seen)
        {
            if (blocked || !gps.HasRoute || !gps.OnRoute || gps.Arrived || gps.OffRouteM > 5f ||
                gps.Stage != TurnStage.Preview || gps.Next < 0 || !(gps.NextM > TurnClearanceM) || !(speedMs > 1f) || dt <= 0f)
                return Clear();

            int bit;
            string line;
            float ahead;
            // OSM w220392586 crosses w626904183, then noise barriers w778008190/191 on the left,
            // then platform n5948178808 on the right, past the roundabout.
            if (Approach(gps.RemainingM, x, y, 3187f, 775240, 587645, 155f, out ahead))
            {
                bit = 1;
                line = "Zwolnij przed łukiem pod wiaduktem.";
            }
            // Leave room for the GPS preparation stage even at 25 m/s (420 m before the roundabout).
            else if (Approach(gps.RemainingM, x, y, 3003f, 775308, 587816, 165f, out ahead))
            {
                // The surveyed entry is 324 m past the start of the barriers. A reroute can change the exit.
                if (gps.NextExit != 2 || Math.Abs(gps.NextM - ahead - 324f) > 15f) return Clear();
                bit = 2;
                line = "Za ekranami wybierz 2. zjazd z ronda.";
            }
            else if (Approach(gps.RemainingM, x, y, 2020f, 775608, 588713, 135f, out ahead))
            {
                // The slight right is 1065 m beyond Kleosin/Pętla. Never promise a clear kilometre on a detour.
                if (gps.NextM - ahead < 1000f) return Clear();
                bit = 4;
                line = "Za przystankiem jedź 1 km prosto.";
            }
            else return Clear();

            if (current != bit)
            {
                // Yield first. A blocked hint can still start while the landmark is far enough ahead.
                if ((seen & bit) != 0 || ahead < Math.Max(35f, speedMs * 2f) ||
                    gps.NextM < TurnClearanceM + speedMs * 2f) return Clear();
                current = bit;
                seen |= bit;
                seconds = Duration;
            }
            else if ((seconds -= dt) <= 0f) return Clear();
            return line;
        }

        static bool Approach(float remaining, double x, double y, float at, double east, double north, float lead, out float ahead)
        {
            ahead = remaining - at;
            if (ahead < 8f || ahead > lead) return false;
            double dx = east - x, dy = north - y;
            return dx * dx + dy * dy <= (ahead + 12) * (ahead + 12) && dx + dy > 0;
        }

        public string Clear()
        {
            current = 0;
            return null;
        }
    }
}
