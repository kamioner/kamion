using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapProof
    {
        public enum Outcome { Skipped, InvalidData, NeverComplete, CompleteIntervals }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly string ItemId;
            public readonly long Minute;
            public readonly bool Accepted;

            public Scan(string id, string itemId, long minute, bool accepted)
            {
                Id = id;
                ItemId = itemId;
                Minute = minute;
                Accepted = accepted;
            }
        }

        // Przedziały [From, To). Null oznacza kompletność po ostatnim skanie.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<(long From, long? To)> Intervals)
            Replay(CargoFit.Feature? declared, IReadOnlyList<string> manifest, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<(long, long?)>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, empty);
            if (manifest == null || manifest.Count == 0 || scans == null)
                return (fit, Outcome.InvalidData, empty);

            var required = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in manifest)
                if (string.IsNullOrWhiteSpace(id) || !required.Add(id))
                    return (fit, Outcome.InvalidData, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<Scan>();
            foreach (var scan in scans)
            {
                if (scan.Minute < 0 || string.IsNullOrWhiteSpace(scan.Id) ||
                    !ids.Add(scan.Id) || !required.Contains(scan.ItemId))
                    return (fit, Outcome.InvalidData, empty);
                events.Add(scan);
            }
            events.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute)
                : string.CompareOrdinal(a.Id, b.Id));

            var received = new HashSet<string>(StringComparer.Ordinal);
            var intervals = new List<(long, long?)>();
            long? start = null;
            int index = 0;
            while (index < events.Count)
            {
                // Stan po całej minucie eliminuje zerowe odcinki i zerowe przerwy.
                long minute = events[index].Minute;
                do
                {
                    var scan = events[index++];
                    if (scan.Accepted) received.Add(scan.ItemId);
                    else received.Remove(scan.ItemId);
                } while (index < events.Count && events[index].Minute == minute);

                if (received.Count == required.Count)
                    start ??= minute;
                else if (start.HasValue)
                {
                    intervals.Add((start.Value, minute));
                    start = null;
                }
            }
            if (start.HasValue) intervals.Add((start.Value, null));
            return (fit, intervals.Count == 0 ? Outcome.NeverComplete : Outcome.CompleteIntervals,
                intervals.AsReadOnly());
        }
    }
}
