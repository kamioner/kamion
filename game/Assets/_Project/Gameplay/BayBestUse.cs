using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BayBestUse
    {
        public enum Status { InvalidInput, NoFree, NoFit, Selected }

        // All lengths in metres. Margin is the total extra space on each axis.
        // Any malformed row invalidates the whole request, including occupied rows.
        public static (Status status, string id, double areaM2) Select(
            IReadOnlyList<(string id, double length, double width, bool free)> bays,
            double truckLength, double truckWidth, double margin)
        {
            if (bays == null || !Positive(truckLength) || !Positive(truckWidth)
                || !(margin >= 0 && margin <= double.MaxValue))
                return (Status.InvalidInput, null, 0);

            var status = Status.NoFree;
            string bestId = null;
            double bestArea = 0;
            for (int i = 0; i < bays.Count; i++)
            {
                var bay = bays[i];
                double area = bay.length * bay.width;
                if (string.IsNullOrWhiteSpace(bay.id) || !Positive(bay.length)
                    || !Positive(bay.width) || !Positive(area))
                    return (Status.InvalidInput, null, 0);

                if (!bay.free) continue;
                if (status == Status.NoFree) status = Status.NoFit;
                if (!TruckBayFit.Fits(bay.length, bay.width, truckLength, truckWidth, margin))
                    continue;

                if (status == Status.Selected && area >= bestArea) continue;
                status = Status.Selected;
                bestId = bay.id;
                bestArea = area;
            }
            return (status, bestId, bestArea);
        }

        static bool Positive(double value) => value > 0 && value <= double.MaxValue;
    }
}
