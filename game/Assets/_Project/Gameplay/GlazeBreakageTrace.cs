using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeBreakageTrace
    {
        public enum Stage { Dispatch, AfterTransport, AfterCarryIn }

        public readonly struct Entry
        {
            public readonly string CartonId;
            public readonly Stage Stage;

            internal Entry(string cartonId, Stage stage)
            {
                CartonId = cartonId;
                Stage = stage;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Entry> FirstDetections { get; }
            public IReadOnlyList<Entry> Disappearances { get; }

            internal Report(List<Entry> first, List<Entry> missing)
            {
                FirstDetections = first.AsReadOnly();
                Disappearances = missing.AsReadOnly();
            }
        }

        // Each protocol is a snapshot. Missing paperwork differs from an empty snapshot.
        // Invalid sets throw ArgumentException. A blocked trip has no report.
        public static (CargoFit.Verdict Status, Report Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> manifest,
            IReadOnlyList<string> dispatch, IReadOnlyList<string> afterTransport,
            IReadOnlyList<string> afterCarryIn)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var cartons = ReadSet(manifest, nameof(manifest));
            if (cartons.Count == 0)
                throw new ArgumentException("Empty manifest.", nameof(manifest));

            var first = new List<Entry>();
            var missing = new List<Entry>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var previous = new SortedSet<string>(StringComparer.Ordinal);

            void Compare(Stage stage, IReadOnlyList<string> ids, string parameter)
            {
                var current = ReadSet(ids, parameter);
                foreach (string id in current)
                {
                    if (!cartons.Contains(id))
                        throw new ArgumentException($"Carton outside manifest: {id}", parameter);
                    if (seen.Add(id))
                        first.Add(new Entry(id, stage));
                }

                // Only a present-to-absent transition is a new discrepancy.
                foreach (string id in previous)
                    if (!current.Contains(id))
                        missing.Add(new Entry(id, stage));
                previous = current;
            }

            Compare(Stage.Dispatch, dispatch, nameof(dispatch));
            Compare(Stage.AfterTransport, afterTransport, nameof(afterTransport));
            Compare(Stage.AfterCarryIn, afterCarryIn, nameof(afterCarryIn));
            return (fit.Status, new Report(first, missing));
        }

        private static SortedSet<string> ReadSet(IReadOnlyList<string> ids, string parameter)
        {
            if (ids == null) throw new ArgumentNullException(parameter);
            var set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Missing carton ID.", parameter);
                if (!set.Add(id))
                    throw new ArgumentException($"Duplicate carton: {id}", parameter);
            }
            return set;
        }
    }
}
