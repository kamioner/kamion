using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialSwap
    {
        public readonly struct Result
        {
            public readonly long StartG, PeakG, FinalG;
            // null = within limit, 0 = departure, 1..N = stops in route order.
            public readonly int? FirstOverLimitStop;

            internal Result(long start, long peak, long final, int? first)
            {
                StartG = start;
                PeakG = peak;
                FinalG = final;
                FirstOverLimitStop = first;
            }
        }

        // All new drives travel from departure. Unissued drives stay on board.
        public static (CargoFit.Verdict Fit, Result? Swap) Evaluate(
            CargoFit.Feature? declared, long limitG,
            IReadOnlyList<(string TowerId, string DriveId, long NewG)> manifest,
            IReadOnlyList<(string TowerId, long OldG)> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (limitG < 0) throw new ArgumentOutOfRangeException(nameof(limitG));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
            var drives = new HashSet<string>(StringComparer.Ordinal);
            long start = 0;
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.TowerId) || string.IsNullOrWhiteSpace(item.DriveId)
                    || !drives.Add(item.DriveId) || remaining.ContainsKey(item.TowerId))
                    throw new ArgumentException("Expected unique tower and drive IDs.", nameof(manifest));
                if (item.NewG <= 0) throw new ArgumentOutOfRangeException(nameof(manifest));
                remaining.Add(item.TowerId, item.NewG);
                start = checked(start + item.NewG);
            }

            long mass = start, peak = start;
            int? first = start > limitG ? 0 : (int?)null;
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.TowerId)
                    || !remaining.TryGetValue(stop.TowerId, out long issued))
                    throw new ArgumentException("Missing or already issued drive.", nameof(stops));
                if (stop.OldG <= 0) throw new ArgumentOutOfRangeException(nameof(stops));
                remaining.Remove(stop.TowerId);
                mass -= issued;
                mass = checked(mass + stop.OldG);
                peak = Math.Max(peak, mass);
                if (!first.HasValue && mass > limitG) first = i + 1;
            }
            return (fit.Status, new Result(start, peak, mass, first));
        }
    }
}
