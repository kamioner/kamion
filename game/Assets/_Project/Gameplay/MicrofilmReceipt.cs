using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmReceipt
    {
        public sealed class Receipt
        {
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<int> RepeatIndices { get; }

            internal Receipt(List<string> missing, List<string> foreign, List<int> repeats)
            {
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                RepeatIndices = repeats.AsReadOnly();
            }
        }

        // One branch per call. Missing IDs sort ordinally, foreign IDs follow first
        // occurrence and repeat indices refer to the original zero-based scan stream.
        public static (CargoFit.Verdict Status, Receipt Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> expected, IReadOnlyList<string> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var remaining = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in expected)
            {
                if (string.IsNullOrWhiteSpace(id) || !remaining.Add(id))
                    throw new ArgumentException("Expected IDs must be nonblank and unique.", nameof(expected));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<string>();
            var repeats = new List<int>();
            for (int i = 0; i < scans.Count; i++)
            {
                string id = scans[i];
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Scan ID must be nonblank.", nameof(scans));

                if (!seen.Add(id)) repeats.Add(i);
                else if (!remaining.Remove(id)) foreign.Add(id);
            }

            var missing = new List<string>(remaining);
            missing.Sort(StringComparer.Ordinal);
            return (status, new Receipt(missing, foreign, repeats));
        }
    }
}
