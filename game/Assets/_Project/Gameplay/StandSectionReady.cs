using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandSectionReady
    {
        public readonly struct Section
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> PalletIds;

            public Section(string id, IReadOnlyList<string> palletIds)
            {
                Id = id;
                PalletIds = palletIds;
            }
        }

        public readonly struct Scan
        {
            public readonly string PalletId;
            public readonly long Minute;

            public Scan(string palletId, long minute)
            {
                PalletId = palletId;
                Minute = minute;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string Id, long Minute)> Ready { get; }
            public IReadOnlyList<(string Id, IReadOnlyList<string> Missing)> Pending { get; }

            internal Result(List<(string, long)> ready, List<(string, IReadOnlyList<string>)> pending)
            {
                Ready = ready.AsReadOnly();
                Pending = pending.AsReadOnly();
            }
        }

        // Scans are chronological. Equal minutes are valid, even across multiple pallets.
        // Invalid input throws ArgumentException. Unscanned requirements remain pending.
        public static (CargoFit.Verdict Status, Result Output) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Section> sections, IReadOnlyList<Scan> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (sections == null) throw new ArgumentNullException(nameof(sections));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var first = new Dictionary<string, long>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.PalletId) || scan.Minute < previous)
                    throw new ArgumentException("Expected pallet ID and nondecreasing nonnegative minutes.", nameof(scans));
                previous = scan.Minute;
                first.TryAdd(scan.PalletId, scan.Minute);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ready = new List<(string Id, long Minute)>();
            var pending = new List<(string Id, IReadOnlyList<string> Missing)>();
            foreach (var section in sections)
            {
                if (string.IsNullOrWhiteSpace(section.Id) || !ids.Add(section.Id) ||
                    section.PalletIds == null || section.PalletIds.Count == 0)
                    throw new ArgumentException("Expected unique section ID and nonempty requirements.", nameof(sections));

                var required = new HashSet<string>(StringComparer.Ordinal);
                var missing = new List<string>();
                long latest = 0;
                foreach (string id in section.PalletIds)
                {
                    if (string.IsNullOrWhiteSpace(id) || !required.Add(id))
                        throw new ArgumentException("Expected unique pallet IDs within a section.", nameof(sections));
                    if (first.TryGetValue(id, out long minute)) latest = Math.Max(latest, minute);
                    else missing.Add(id);
                }

                if (missing.Count == 0) ready.Add((section.Id, latest));
                else pending.Add((section.Id, missing.AsReadOnly()));
            }

            ready.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.Id, b.Id));
            pending.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (status, new Result(ready, pending));
        }
    }
}
