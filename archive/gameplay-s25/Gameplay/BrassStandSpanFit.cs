using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BrassStandSpanFit
    {
        public sealed class Result
        {
            public IReadOnlyList<(string StationId, string StandId)> Pairs { get; }
            public IReadOnlyList<string> MissingStationIds { get; }
            public bool Complete => MissingStationIds.Count == 0;

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                MissingStationIds = missing.AsReadOnly();
            }
        }

        // A blocked cargo declaration returns no plan. Invalid input throws only after this check.
        public static (CargoFit.Verdict Verdict, Result Plan) Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int MinMm, int MaxMm)> stands,
            IReadOnlyList<(string Id, int HeightMm)> stations)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (stands == null) throw new ArgumentNullException(nameof(stands));
            if (stations == null) throw new ArgumentNullException(nameof(stations));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stand in stands)
            {
                if (string.IsNullOrWhiteSpace(stand.Id) || !ids.Add(stand.Id))
                    throw new ArgumentException("Expected unique nonblank stand IDs.", nameof(stands));
                if (stand.MinMm <= 0 || stand.MaxMm < stand.MinMm)
                    throw new ArgumentOutOfRangeException(nameof(stands), stand.Id, "Expected 0 < min <= max.");
            }
            ids.Clear();
            foreach (var station in stations)
            {
                if (string.IsNullOrWhiteSpace(station.Id) || !ids.Add(station.Id))
                    throw new ArgumentException("Expected unique nonblank station IDs.", nameof(stations));
                if (station.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(stations), station.Id, "Expected positive height.");
            }

            var pending = stands.OrderBy(s => s.MinMm).ToArray();
            var available = new SortedSet<(int MaxMm, string Id)>(
                Comparer<(int MaxMm, string Id)>.Create((a, b) =>
                {
                    int order = a.MaxMm.CompareTo(b.MaxMm);
                    return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
                }));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var station in stations.OrderBy(s => s.HeightMm).ThenBy(s => s.Id, StringComparer.Ordinal))
            {
                while (next < pending.Length && pending[next].MinMm <= station.HeightMm)
                {
                    var stand = pending[next++];
                    available.Add((stand.MaxMm, stand.Id));
                }
                // A stand below this height cannot serve any later station.
                while (available.Count > 0 && available.Min.MaxMm < station.HeightMm)
                    available.Remove(available.Min);

                if (available.Count == 0)
                {
                    missing.Add(station.Id);
                    continue;
                }
                var chosen = available.Min;
                available.Remove(chosen);
                pairs.Add((station.Id, chosen.Id));
            }
            return (verdict, new Result(pairs, missing));
        }
    }
}
