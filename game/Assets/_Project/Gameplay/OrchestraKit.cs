using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraKit
    {
        public enum Operation { Insert, Remove }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly Operation Action;

            public Scan(string id, Operation action)
            {
                Id = id;
                Action = action;
            }
        }

        // Initially empty. Index zero denotes the state after the first scan.
        // Repeated reports of the same state are harmless. No scans means no index.
        public static (CargoFit.Verdict Status, int? CloseIndex) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> requiredIds, IReadOnlyList<Scan> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (requiredIds == null) throw new ArgumentNullException(nameof(requiredIds));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            // Symmetric difference starts with all required IDs missing.
            var differences = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in requiredIds)
            {
                if (string.IsNullOrWhiteSpace(id) || !differences.Add(id))
                    throw new ArgumentException("Expected unique nonblank IDs.", nameof(requiredIds));
            }

            var contents = new HashSet<string>(StringComparer.Ordinal);
            int? closeIndex = null;
            for (int i = 0; i < scans.Count; i++)
            {
                Scan scan = scans[i];
                if (string.IsNullOrWhiteSpace(scan.Id))
                    throw new ArgumentException($"Blank ID at scan {i}.", nameof(scans));

                bool changed = scan.Action switch
                {
                    Operation.Insert => contents.Add(scan.Id),
                    Operation.Remove => contents.Remove(scan.Id),
                    _ => throw new ArgumentOutOfRangeException(nameof(scans), scan.Action, $"Invalid scan {i}.")
                };

                // A membership change toggles exactly one difference, including extra IDs.
                if (changed && !differences.Remove(scan.Id)) differences.Add(scan.Id);
                if (differences.Count != 0) closeIndex = null;
                else closeIndex ??= i;
            }

            return (status, closeIndex);
        }
    }
}
