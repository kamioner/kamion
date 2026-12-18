using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitWall
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoFit, Assigned }

        // The caller supplies only free segments. No margins at either end.
        public static (Status Outcome, string SegmentId, long? SpareMm) Assign(
            CargoFit.Feature? declared, IReadOnlyList<long> frameWidthsMm, long gapMm,
            IReadOnlyList<(string Id, long LengthMm)> freeSegments)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (verdict == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);

            if (frameWidthsMm == null || frameWidthsMm.Count == 0 || gapMm < 0 || freeSegments == null)
                return (Status.InvalidInput, null, null);

            long needed = 0;
            for (int i = 0; i < frameWidthsMm.Count; i++)
            {
                long width = frameWidthsMm[i];
                long gap = i == 0 ? 0 : gapMm;
                if (width < 0 || gap > long.MaxValue - needed || width > long.MaxValue - needed - gap)
                    return (Status.InvalidInput, null, null);
                needed += gap + width;
            }

            string bestId = null;
            long bestLength = 0;
            foreach (var segment in freeSegments)
            {
                if (string.IsNullOrWhiteSpace(segment.Id) || segment.LengthMm < 0)
                    return (Status.InvalidInput, null, null);
                if (segment.LengthMm < needed)
                    continue;
                if (bestId == null || segment.LengthMm < bestLength ||
                    (segment.LengthMm == bestLength && string.CompareOrdinal(segment.Id, bestId) < 0))
                {
                    bestId = segment.Id;
                    bestLength = segment.LengthMm;
                }
            }

            if (bestId == null)
                return (Status.NoFit, null, null);
            return (Status.Assigned, bestId, bestLength - needed);
        }
    }
}
