using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailDrop
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoSolution, Released }

        public readonly struct Confirmation
        {
            public readonly string TrailerId;
            public readonly string StandId;
            public readonly long Minute;

            public Confirmation(string trailerId, string standId, long minute)
            {
                TrailerId = trailerId;
                StandId = standId;
                Minute = minute;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(TrailerId)
                && !string.IsNullOrWhiteSpace(StandId) && Minute >= 0;
        }

        // Both lists concern one operation. Only confirmations in [from, until) count.
        // Compare absolute simulation minutes directly, including near long.MaxValue.
        public static (Outcome Status, Confirmation? Release) Evaluate(
            string trailerId, CargoFit.Feature? declared, long from, long until,
            IReadOnlyList<Confirmation> accepted, IReadOnlyList<Confirmation> detached)
        {
            if (string.IsNullOrWhiteSpace(trailerId) || from < 0 || until <= from ||
                accepted == null || detached == null)
                return (Outcome.InvalidInput, null);

            foreach (var item in accepted)
                if (!item.Valid) return (Outcome.InvalidInput, null);
            foreach (var item in detached)
                if (!item.Valid) return (Outcome.InvalidInput, null);

            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Unknown, null);

            bool Matches(Confirmation item) => item.TrailerId == trailerId
                && item.Minute >= from && item.Minute < until;

            var first = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in accepted)
            {
                if (!Matches(item)) continue;
                if (!first.TryGetValue(item.StandId, out long minute) || item.Minute < minute)
                    first[item.StandId] = item.Minute;
            }

            Confirmation? best = null;
            foreach (var item in detached)
            {
                if (!Matches(item) || !first.TryGetValue(item.StandId, out long minute)
                    || item.Minute <= minute) continue;

                if (!best.HasValue || item.Minute < best.Value.Minute ||
                    (item.Minute == best.Value.Minute &&
                     string.CompareOrdinal(item.StandId, best.Value.StandId) < 0))
                    best = item;
            }

            return (best.HasValue ? Outcome.Released : Outcome.NoSolution, best);
        }
    }
}
