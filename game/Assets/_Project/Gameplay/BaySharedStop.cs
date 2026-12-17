using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BaySharedStop
    {
        public enum Status { InvalidInput, NoFit, Conflict, Assigned }

        public readonly struct Bay
        {
            public readonly string Id;
            public readonly double Length, Width;
            public readonly bool IsFree;

            public Bay(string id, double length, double width, bool isFree)
            {
                Id = id;
                Length = length;
                Width = width;
                IsFree = isFree;
            }
        }

        // Metres. Return original indices in rig order, or (-1, -1) on failure.
        public static (Status Outcome, int First, int Second) Find(IReadOnlyList<Bay> bays,
            double firstLength, double firstWidth, double secondLength, double secondWidth,
            double margin)
        {
            if (bays == null || !ValidSize(firstLength, firstWidth)
                || !ValidSize(secondLength, secondWidth) || !(margin >= 0 && margin <= double.MaxValue))
                return (Status.InvalidInput, -1, -1);

            // Even an occupied duplicate makes the availability of that ID ambiguous.
            var unique = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var bay in bays)
            {
                if (string.IsNullOrWhiteSpace(bay.Id) || !ValidSize(bay.Length, bay.Width))
                    return (Status.InvalidInput, -1, -1);
                unique[bay.Id] = !unique.ContainsKey(bay.Id);
            }

            // Only one index can be blocked by the other rig.
            int first = -1, alternative = -1, second = -1, nextSecond = -1;
            for (int i = 0; i < bays.Count; i++)
            {
                var bay = bays[i];
                if (!bay.IsFree || !unique[bay.Id]) continue;
                if (TruckBayFit.Fits(bay.Length, bay.Width, firstLength, firstWidth, margin))
                {
                    if (first < 0) first = i;
                    else if (alternative < 0) alternative = i;
                }
                if (!TruckBayFit.Fits(bay.Length, bay.Width, secondLength, secondWidth, margin))
                    continue;
                if (second < 0) second = i;
                else if (nextSecond < 0) nextSecond = i;
            }

            if (first < 0 || second < 0) return (Status.NoFit, -1, -1);
            if (first != second) return (Status.Assigned, first, second);
            if (nextSecond >= 0) return (Status.Assigned, first, nextSecond);
            if (alternative >= 0) return (Status.Assigned, alternative, second);
            return (Status.Conflict, -1, -1);
        }

        static bool ValidSize(double length, double width) =>
            length > 0 && length <= double.MaxValue && width > 0 && width <= double.MaxValue;
    }
}
