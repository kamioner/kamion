using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class ShuttleNetSpan
    {
        public readonly struct Court
        {
            public readonly string Id;
            public readonly int WidthMm;

            public Court(string id, int widthMm)
            {
                Id = id;
                WidthMm = widthMm;
            }
        }

        public readonly struct Net
        {
            public readonly string Id;
            public readonly int MinMm;
            public readonly int EndExclusiveMm;

            public Net(string id, int minMm, int endExclusiveMm)
            {
                Id = id;
                MinMm = minMm;
                EndExclusiveMm = endExclusiveMm;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string CourtId, string NetId)> Pairs { get; }
            public IReadOnlyList<string> MissingCourtIds { get; }

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                MissingCourtIds = missing.AsReadOnly();
            }
        }

        // Invalid data throws after the cargo gate. Shortages retain the partial assignment.
        public static (CargoFit.Verdict Status, Result Assignment) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Court> courts, IReadOnlyList<Net> nets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (courts == null) throw new ArgumentNullException(nameof(courts));
            if (nets == null) throw new ArgumentNullException(nameof(nets));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var court in courts)
                if (string.IsNullOrWhiteSpace(court.Id) || !ids.Add(court.Id) || court.WidthMm <= 0)
                    throw new ArgumentException("Expected unique IDs and positive widths.", nameof(courts));

            ids.Clear();
            foreach (var net in nets)
                if (string.IsNullOrWhiteSpace(net.Id) || !ids.Add(net.Id) ||
                    net.MinMm <= 0 || net.MinMm >= net.EndExclusiveMm)
                    throw new ArgumentException("Expected unique IDs and valid positive spans.", nameof(nets));

            var ordered = nets.OrderBy(n => n.MinMm).ThenBy(n => n.Id, StringComparer.Ordinal).ToArray();
            var free = new SortedSet<Net>(Comparer<Net>.Create((a, b) =>
            {
                int limit = a.EndExclusiveMm.CompareTo(b.EndExclusiveMm);
                return limit != 0 ? limit : string.CompareOrdinal(a.Id, b.Id);
            }));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var court in courts.OrderBy(c => c.WidthMm).ThenBy(c => c.Id, StringComparer.Ordinal))
            {
                while (next < ordered.Length && ordered[next].MinMm <= court.WidthMm)
                    free.Add(ordered[next++]);

                // Expired nets cannot fit any later court.
                while (free.Count > 0 && free.Min.EndExclusiveMm <= court.WidthMm)
                    free.Remove(free.Min);

                if (free.Count == 0)
                {
                    missing.Add(court.Id);
                    continue;
                }

                var chosen = free.Min;
                free.Remove(chosen);
                pairs.Add((court.Id, chosen.Id));
            }
            return (status, new Result(pairs, missing));
        }
    }
}
