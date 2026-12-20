using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackReceipt
    {
        public enum Status { InvalidInput, NoSolution, Settled }

        public enum Condition { Intact = 1, Damaged = 2 }

        // Scan minute is a simulation instant. Identical PaneId+Condition repeats are skipped.
        public readonly struct Scan
        {
            public readonly string PaneId;
            public readonly Condition Condition;
            public readonly long Minute;

            public Scan(string paneId, Condition condition, long minute)
            {
                PaneId = paneId;
                Condition = condition;
                Minute = minute;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Damaged { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Conflicts { get; }

            internal Result(Status state, List<string> accepted, List<string> damaged,
                List<string> missing, List<string> foreign, List<string> conflicts)
            {
                State = state;
                Accepted = accepted.AsReadOnly();
                Damaged = damaged.AsReadOnly();
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Conflicts = conflicts.AsReadOnly();
            }
        }

        // WORKING_VALUE inputs are fictional. Contradiction of one pane invalidates the receipt.
        // Scanned lists keep first-seen event order. Missing and Conflicts use ordinal ID order.
        public static Result Evaluate(IReadOnlyList<string> manifest, IReadOnlyList<Scan> scans)
        {
            var empty = Empty(Status.InvalidInput);
            if (manifest == null || scans == null)
                return empty;

            var expected = new HashSet<string>(StringComparer.Ordinal);
            var manifestCopy = new string[manifest.Count];
            for (int i = 0; i < manifest.Count; i++)
            {
                string id = manifest[i];
                if (!ValidId(id) || !expected.Add(id))
                    return empty;
                manifestCopy[i] = id;
            }

            var scanCopy = new Scan[scans.Count];
            long previousMinute = 0;
            for (int i = 0; i < scans.Count; i++)
            {
                var scan = scans[i];
                if (!ValidId(scan.PaneId) || !ValidCondition(scan.Condition) || scan.Minute < 0)
                    return empty;
                if (i > 0 && scan.Minute < previousMinute)
                    return empty;
                previousMinute = scan.Minute;
                scanCopy[i] = scan;
            }

            var first = new Dictionary<string, Condition>(StringComparer.Ordinal);
            var order = new List<string>();
            var conflictSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scan in scanCopy)
            {
                if (!first.TryGetValue(scan.PaneId, out var seen))
                {
                    first.Add(scan.PaneId, scan.Condition);
                    order.Add(scan.PaneId);
                    continue;
                }

                if (seen == scan.Condition)
                    continue;

                conflictSet.Add(scan.PaneId);
            }

            if (conflictSet.Count > 0)
            {
                var conflicts = new List<string>(conflictSet);
                conflicts.Sort(StringComparer.Ordinal);
                return new Result(Status.NoSolution, new List<string>(), new List<string>(),
                    new List<string>(), new List<string>(), conflicts);
            }

            var accepted = new List<string>();
            var damaged = new List<string>();
            var foreign = new List<string>();
            var scannedExpected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in order)
            {
                if (!expected.Contains(id))
                {
                    foreign.Add(id);
                    continue;
                }

                scannedExpected.Add(id);
                if (first[id] == Condition.Intact) accepted.Add(id);
                else damaged.Add(id);
            }

            var missing = new List<string>();
            foreach (string id in manifestCopy)
                if (!scannedExpected.Contains(id)) missing.Add(id);
            missing.Sort(StringComparer.Ordinal);

            return new Result(Status.Settled, accepted, damaged, missing, foreign, new List<string>());
        }

        static Result Empty(Status status) =>
            new Result(status, new List<string>(), new List<string>(),
                new List<string>(), new List<string>(), new List<string>());

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool ValidCondition(Condition condition) =>
            condition == Condition.Intact || condition == Condition.Damaged;
    }
}
