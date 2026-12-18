using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeRankManifest
    {
        public readonly struct Pipe : IEquatable<Pipe>
        {
            public readonly string InstrumentId;
            public readonly string RankId;
            public readonly int Number;

            public Pipe(string instrumentId, string rankId, int number)
            {
                InstrumentId = instrumentId;
                RankId = rankId;
                Number = number;
            }

            public bool Equals(Pipe other) => InstrumentId == other.InstrumentId &&
                RankId == other.RankId && Number == other.Number;
            public override bool Equals(object obj) => obj is Pipe other && Equals(other);
            public override int GetHashCode() => (InstrumentId, RankId, Number).GetHashCode();
        }

        public sealed class Report
        {
            public IReadOnlyList<Pipe> Missing { get; }
            public IReadOnlyList<Pipe> Foreign { get; }
            public IReadOnlyList<Pipe> Repeated { get; }

            internal Report(List<Pipe> missing, List<Pipe> foreign, List<Pipe> repeated)
            {
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Repeated = repeated.AsReadOnly();
            }
        }

        // Missing follows manifest order. Each scan after the first goes only
        // to Repeated, including subsequent scans of a foreign pipe.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Pipe> expected, IReadOnlyList<Pipe> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var remaining = new HashSet<Pipe>();
            foreach (var pipe in expected)
            {
                Validate(pipe, nameof(expected));
                if (!remaining.Add(pipe))
                    throw new ArgumentException("Duplicate pipe definition.", nameof(expected));
            }

            var seen = new HashSet<Pipe>();
            var foreign = new List<Pipe>();
            var repeated = new List<Pipe>();
            foreach (var pipe in scans)
            {
                Validate(pipe, nameof(scans));
                if (!seen.Add(pipe)) repeated.Add(pipe);
                else if (!remaining.Remove(pipe)) foreign.Add(pipe);
            }

            var missing = new List<Pipe>();
            foreach (var pipe in expected)
                if (remaining.Contains(pipe)) missing.Add(pipe);

            return (fit.Status, new Report(missing, foreign, repeated));
        }

        private static void Validate(Pipe pipe, string parameter)
        {
            if (string.IsNullOrWhiteSpace(pipe.InstrumentId) || string.IsNullOrWhiteSpace(pipe.RankId))
                throw new ArgumentException("Instrument and rank IDs are required.", parameter);
            if (pipe.Number <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Pipe numbers must be positive.");
        }
    }
}
