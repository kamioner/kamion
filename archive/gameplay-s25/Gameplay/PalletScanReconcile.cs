using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PalletScanReconcile
    {
        // Missing follows plan order, foreign IDs follow first sighting.
        // Repeats counts only reads after the first, including foreign IDs.
        public static (CargoFit.Verdict Status, IReadOnlyList<string> Missing,
            IReadOnlyList<string> Foreign, IReadOnlyDictionary<string, int> Repeats)
            Check(CargoFit.Feature? declared, IReadOnlyList<string> plan, IReadOnlyList<string> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var repeats = new Dictionary<string, int>(StringComparer.Ordinal);
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<string>(), Array.Empty<string>(),
                    new ReadOnlyDictionary<string, int>(repeats));

            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in plan)
            {
                if (string.IsNullOrWhiteSpace(id) || !expected.Add(id))
                    throw new ArgumentException("Plan requires unique, nonblank IDs.", nameof(plan));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<string>();
            foreach (string id in scans)
            {
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Scan ID cannot be blank.", nameof(scans));
                if (!seen.Add(id))
                {
                    repeats.TryGetValue(id, out int count);
                    repeats[id] = checked(count + 1);
                }
                else if (!expected.Contains(id))
                    foreign.Add(id);
            }

            var missing = new List<string>();
            foreach (string id in plan)
                if (!seen.Contains(id)) missing.Add(id);

            return (status, missing.AsReadOnly(), foreign.AsReadOnly(),
                new ReadOnlyDictionary<string, int>(repeats));
        }
    }
}
