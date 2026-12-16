using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GateVisitOrder
    {
        /// <summary>Zero-based stop index, one-based visit number. Missing context makes the count unknown.</summary>
        public static (int Number, int Total)? At(
            IReadOnlyList<(string RegionId, string CompanyId, GateWaypoint Point)> stops, int index)
        {
            if (stops == null || index < 0 || index >= stops.Count) return null;

            var selected = stops[index];
            int number = 0;
            int total = 0;
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                if (stop.Point == null || string.IsNullOrWhiteSpace(stop.RegionId) ||
                    string.IsNullOrWhiteSpace(stop.CompanyId)) return null;

                if (stop.RegionId != selected.RegionId || stop.CompanyId != selected.CompanyId ||
                    stop.Point.GateId != selected.Point?.GateId) continue;

                total++;
                if (i <= index) number++;
            }
            return (number, total);
        }
    }
}
