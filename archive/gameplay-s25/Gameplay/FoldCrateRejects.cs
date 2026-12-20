using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateRejects
    {
        [Flags]
        public enum Reason { None = 0, Bottom = 1, Walls = 2, Locks = 4 }

        public sealed class Report
        {
            public IReadOnlyDictionary<string, Reason> Rejected { get; }
            public int RejectedCount => Rejected.Count;
            public IReadOnlyList<string> Accepted { get; }

            internal Report(SortedDictionary<string, Reason> crates)
            {
                var accepted = new List<string>();
                var rejected = new SortedDictionary<string, Reason>(StringComparer.Ordinal);
                foreach (var crate in crates)
                {
                    if (crate.Value == Reason.None)
                        accepted.Add(crate.Key);
                    else
                        rejected.Add(crate.Key, crate.Value);
                }
                Accepted = accepted.AsReadOnly();
                Rejected = new System.Collections.ObjectModel.ReadOnlyDictionary<string, Reason>(rejected);
            }
        }

        // Validate the manifest only after the pallet requirement is met.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> delivery,
            IReadOnlyList<string> bottom, IReadOnlyList<string> walls, IReadOnlyList<string> locks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (delivery == null) throw new ArgumentNullException(nameof(delivery));
            var crates = new SortedDictionary<string, Reason>(StringComparer.Ordinal);
            foreach (var id in delivery)
            {
                if (string.IsNullOrWhiteSpace(id) || id.Trim() != id || crates.ContainsKey(id))
                    throw new ArgumentException("Invalid or duplicate crate ID.", nameof(delivery));
                crates.Add(id, Reason.None);
            }

            Record(bottom, Reason.Bottom, nameof(bottom));
            Record(walls, Reason.Walls, nameof(walls));
            Record(locks, Reason.Locks, nameof(locks));
            return (fit.Status, new Report(crates));

            void Record(IReadOnlyList<string> readings, Reason reason, string parameter)
            {
                if (readings == null) throw new ArgumentNullException(parameter);
                foreach (var id in readings)
                {
                    if (id == null || !crates.TryGetValue(id, out var previous))
                        throw new ArgumentException("Crate ID missing from delivery.", parameter);
                    crates[id] = previous | reason;
                }
            }
        }
    }
}
