using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateCleanBay
    {
        public enum Outcome { InvalidData, Clear, Conflict }

        // One stay per batch. Simulation minutes use [FromMinute, UntilMinute).
        public readonly struct Stay
        {
            public readonly string BatchId, BayId;
            public readonly bool IsDirty;
            public readonly long FromMinute, UntilMinute;

            public Stay(string batchId, string bayId, bool isDirty, long fromMinute, long untilMinute)
            {
                BatchId = batchId;
                BayId = bayId;
                IsDirty = isDirty;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
            }
        }

        public readonly struct Conflict
        {
            public readonly string CleanId, DirtyId, BayId;
            public readonly long FromMinute, UntilMinute;

            internal Conflict(Stay clean, Stay dirty)
            {
                CleanId = clean.BatchId;
                DirtyId = dirty.BatchId;
                BayId = clean.BayId;
                FromMinute = Math.Max(clean.FromMinute, dirty.FromMinute);
                UntilMinute = Math.Min(clean.UntilMinute, dirty.UntilMinute);
            }

            internal bool Precedes(Conflict other)
            {
                if (FromMinute != other.FromMinute) return FromMinute < other.FromMinute;
                int cleanOrder = string.CompareOrdinal(CleanId, other.CleanId);
                return cleanOrder != 0 ? cleanOrder < 0 : string.CompareOrdinal(DirtyId, other.DirtyId) < 0;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Conflict? First) Check(
            CargoFit.Feature? declared, IReadOnlyList<Stay> stays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (stays == null) return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var bays = new Dictionary<string, List<Stay>>(StringComparer.Ordinal);
            Conflict? first = null;
            foreach (var stay in stays)
            {
                if (string.IsNullOrWhiteSpace(stay.BatchId) || string.IsNullOrWhiteSpace(stay.BayId) ||
                    !ids.Add(stay.BatchId) || stay.FromMinute < 0 || stay.UntilMinute <= stay.FromMinute)
                    return (fit, Outcome.InvalidData, null);

                if (!bays.TryGetValue(stay.BayId, out var previous))
                    bays.Add(stay.BayId, previous = new List<Stay>());

                foreach (var other in previous)
                {
                    if (stay.IsDirty == other.IsDirty) continue;
                    var pair = stay.IsDirty ? new Conflict(other, stay) : new Conflict(stay, other);
                    if (pair.FromMinute >= pair.UntilMinute) continue;
                    if (!first.HasValue || pair.Precedes(first.Value)) first = pair;
                }
                previous.Add(stay);
            }
            return (fit, first.HasValue ? Outcome.Conflict : Outcome.Clear, first);
        }
    }
}
