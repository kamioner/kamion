using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleTubeSeal
    {
        public readonly struct Carton
        {
            public readonly string CartonId;
            public readonly string SealId;

            public Carton(string cartonId, string sealId)
            {
                CartonId = cartonId;
                SealId = sealId;
            }

            internal void Validate(string parameter)
            {
                if (string.IsNullOrWhiteSpace(CartonId) || string.IsNullOrWhiteSpace(SealId))
                    throw new ArgumentException("Carton and seal IDs are required.", parameter);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Mismatched { get; }
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Review { get; }
            public bool CanAccept => Missing.Count == 0 && Foreign.Count == 0 &&
                Mismatched.Count == 0 && Review.Count == 0;

            internal Report(List<string> missing, List<string> foreign,
                List<string> mismatched, List<string> accepted, List<string> review)
            {
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Mismatched = mismatched.AsReadOnly();
                Accepted = accepted.AsReadOnly();
                Review = review.AsReadOnly();
            }
        }

        // Scan order is the event order. Identical repeats are ignored.
        // A later different seal on the same carton moves it to review.
        public static (CargoFit.Verdict Status, Report Result) Check(CargoFit.Feature? declared,
            IReadOnlyList<Carton> manifest, IReadOnlyList<Carton> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            var plannedSeals = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                item.Validate(nameof(manifest));
                if (!expected.TryAdd(item.CartonId, item.SealId) || !plannedSeals.Add(item.SealId))
                    throw new ArgumentException("Duplicate carton or seal ID.", nameof(manifest));
            }

            var firstSeal = new Dictionary<string, string>(StringComparer.Ordinal);
            var conflicts = new HashSet<string>(StringComparer.Ordinal);
            var order = new List<string>();
            var review = new List<string>();
            foreach (var scan in scans)
            {
                scan.Validate(nameof(scans));
                if (firstSeal.TryAdd(scan.CartonId, scan.SealId))
                    order.Add(scan.CartonId);
                else if (firstSeal[scan.CartonId] != scan.SealId && conflicts.Add(scan.CartonId))
                    review.Add(scan.CartonId);
            }

            var foreign = new List<string>();
            var mismatched = new List<string>();
            var accepted = new List<string>();
            foreach (string id in order)
            {
                // A foreign carton stays foreign even when its scans conflict.
                if (!expected.TryGetValue(id, out string seal)) foreign.Add(id);
                else if (!conflicts.Contains(id))
                {
                    if (firstSeal[id] == seal) accepted.Add(id);
                    else mismatched.Add(id);
                }
                expected.Remove(id);
            }

            var missing = new List<string>(expected.Keys);
            missing.Sort(StringComparer.Ordinal);
            return (status, new Report(missing, foreign, mismatched, accepted, review));
        }
    }
}
