using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressChaseFit
    {
        public readonly struct Chase
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int HeightMm;

            public Chase(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, NoFit, Fit }

        public readonly struct Plan
        {
            public readonly string ChaseId;
            public readonly bool Rotated;
            public readonly long FreeAreaMm2;

            internal Plan(string chaseId, bool rotated, long freeAreaMm2)
            {
                ChaseId = chaseId;
                Rotated = rotated;
                FreeAreaMm2 = freeAreaMm2;
            }
        }

        public static (CargoFit.Verdict Cargo, Outcome Status, Plan? Selection) Select(
            CargoFit.Feature? declared, int widthMm, int heightMm, int clearanceMm,
            bool allowRotation, IReadOnlyList<Chase> chases)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Outcome.CargoBlocked, null);
            if (widthMm <= 0 || heightMm <= 0 || clearanceMm < 0 || chases == null)
                return (cargo, Outcome.InvalidData, null);

            long width = widthMm + 2L * clearanceMm;
            long height = heightMm + 2L * clearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var chase in chases)
            {
                if (string.IsNullOrWhiteSpace(chase.Id) || !ids.Add(chase.Id) ||
                    chase.WidthMm <= 0 || chase.HeightMm <= 0)
                    return (cargo, Outcome.InvalidData, null);

                bool rotated = width > chase.WidthMm || height > chase.HeightMm;
                if (rotated && (!allowRotation || height > chase.WidthMm || width > chase.HeightMm))
                    continue;

                // Both padded sides now fit in positive Int32 dimensions, so both products fit in Int64.
                long free = (long)chase.WidthMm * chase.HeightMm - width * height;
                if (best.HasValue)
                {
                    var current = best.Value;
                    int order = free.CompareTo(current.FreeAreaMm2);
                    if (order == 0) order = rotated.CompareTo(current.Rotated);
                    if (order == 0) order = string.CompareOrdinal(chase.Id, current.ChaseId);
                    if (order >= 0) continue;
                }
                best = new Plan(chase.Id, rotated, free);
            }

            return (cargo, best.HasValue ? Outcome.Fit : Outcome.NoFit, best);
        }
    }
}
