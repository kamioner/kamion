using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeCustody
    {
        public readonly struct Location
        {
            public readonly string CaseId;
            public readonly string Holder;

            public Location(string caseId, string holder)
            {
                CaseId = caseId;
                Holder = holder;
            }
        }

        public readonly struct Transfer
        {
            public readonly string CaseId;
            public readonly string From;
            public readonly string To;

            public Transfer(string caseId, string from, string to)
            {
                CaseId = caseId;
                From = from;
                To = to;
            }
        }

        public sealed class Result
        {
            // Zero-based. Outside is available only after a complete replay.
            public int? ErrorIndex { get; }
            public string ExpectedHolder { get; }
            public IReadOnlyList<Location> Outside { get; }

            internal Result(int index, string holder)
            {
                ErrorIndex = index;
                ExpectedHolder = holder;
            }

            internal Result(List<Location> outside) => Outside = outside.AsReadOnly();
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty ID without surrounding whitespace.");
        }

        // Invalid definitions or routes throw. A valid route with the wrong sender
        // stops replay immediately, leaving subsequent events unexamined.
        public static (CargoFit.Verdict Status, Result Operation) Replay(
            CargoFit.Feature? declared, string vehicle, IReadOnlyList<string> schools,
            IReadOnlyList<Location> initial, IReadOnlyList<Transfer> events)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            ValidateId(vehicle);
            if (schools == null) throw new ArgumentNullException(nameof(schools));
            if (initial == null) throw new ArgumentNullException(nameof(initial));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var holders = new HashSet<string>(StringComparer.Ordinal) { vehicle };
            foreach (string school in schools)
            {
                ValidateId(school);
                if (!holders.Add(school))
                    throw new ArgumentException("Duplicate holder ID.", nameof(schools));
            }

            var current = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in initial)
            {
                ValidateId(item.CaseId);
                if (!holders.Contains(item.Holder))
                    throw new ArgumentException("Unknown initial holder.", nameof(initial));
                current.Add(item.CaseId, item.Holder);
            }

            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                ValidateId(e.CaseId);
                if (!current.TryGetValue(e.CaseId, out string expected) ||
                    !holders.Contains(e.From) || !holders.Contains(e.To) ||
                    (e.From == vehicle) == (e.To == vehicle))
                    throw new ArgumentException($"Invalid case or route at index {i}.", nameof(events));

                if (e.From != expected) return (status, new Result(i, expected));
                current[e.CaseId] = e.To;
            }

            var outside = new List<Location>();
            foreach (var pair in current)
                if (pair.Value != vehicle) outside.Add(new Location(pair.Key, pair.Value));
            return (status, new Result(outside));
        }
    }
}
