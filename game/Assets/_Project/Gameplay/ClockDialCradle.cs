using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialCradle
    {
        public enum Outcome { InvalidData, NoFit, Selected }

        // Usable internal dimensions before allowing clearance.
        public readonly struct Stand
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm, DepthMm;
            public readonly long MassG;

            public Stand(string id, int widthMm, int heightMm, int depthMm, long massG)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                DepthMm = depthMm;
                MassG = massG;
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome? Result, Stand? Selected) Select(
            CargoFit.Feature? declared, int diameterMm, int thicknessMm, int clearanceMm,
            IReadOnlyList<Stand> stands)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (diameterMm <= 0 || thicknessMm <= 0 || clearanceMm < 0 || stands == null)
                return (verdict, Outcome.InvalidData, null);

            // Widen before doubling so even int.MaxValue clearance cannot wrap.
            long span = diameterMm + 2L * clearanceMm;
            long depth = thicknessMm + 2L * clearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Stand? best = null;
            foreach (var stand in stands)
            {
                if (string.IsNullOrWhiteSpace(stand.Id) || stand.Id.Trim() != stand.Id ||
                    !ids.Add(stand.Id) || stand.WidthMm <= 0 || stand.HeightMm <= 0 ||
                    stand.DepthMm <= 0 || stand.MassG <= 0)
                    return (verdict, Outcome.InvalidData, null);

                if (stand.WidthMm < span || stand.HeightMm < span || stand.DepthMm < depth)
                    continue;

                if (!best.HasValue || stand.MassG < best.Value.MassG ||
                    (stand.MassG == best.Value.MassG && string.CompareOrdinal(stand.Id, best.Value.Id) < 0))
                    best = stand;
            }

            return (verdict, best.HasValue ? Outcome.Selected : Outcome.NoFit, best);
        }
    }
}
