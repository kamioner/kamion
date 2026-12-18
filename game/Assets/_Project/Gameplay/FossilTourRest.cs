using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourRest
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long UnloadedAt, RequiredMinutes, AttemptAt;
            public readonly IReadOnlyList<long> Moves;

            public Crate(string id, long unloadedAt, long requiredMinutes, long attemptAt,
                IReadOnlyList<long> moves)
            {
                Id = id;
                UnloadedAt = unloadedAt;
                RequiredMinutes = requiredMinutes;
                AttemptAt = attemptAt;
                Moves = moves;
            }
        }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly long EarliestAt, MissingMinutes;
            public bool CanOpen => MissingMinutes == 0;

            internal Opening(Crate crate, long earliestAt)
            {
                Id = crate.Id;
                EarliestAt = earliestAt;
                MissingMinutes = Math.Max(0L, earliestAt - crate.AttemptAt);
            }
        }

        // Invalid declarations stop at CargoFit. Invalid crate data throws before any
        // results are returned. A premature attempt is valid and reports the shortfall.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Opening> Openings) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (crates.Count == 0) throw new ArgumentException("No crates.", nameof(crates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new Opening[crates.Count];
            for (int i = 0; i < crates.Count; i++)
            {
                Crate crate = crates[i];
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id))
                    throw new ArgumentException("Missing or duplicate crate ID.", nameof(crates));
                if (crate.UnloadedAt < 0 || crate.RequiredMinutes < 0 || crate.AttemptAt < crate.UnloadedAt)
                    throw new ArgumentOutOfRangeException(nameof(crates), "Invalid rest or attempt time.");
                if (crate.Moves == null)
                    throw new ArgumentException("Missing movement history.", nameof(crates));

                // Only moves in [unloading, attempt) affect this attempt, in any input order.
                long start = crate.UnloadedAt;
                foreach (long minute in crate.Moves)
                {
                    if (minute < crate.UnloadedAt)
                        throw new ArgumentOutOfRangeException(nameof(crates), "Move before unloading.");
                    if (minute < crate.AttemptAt && minute > start)
                        start = minute;
                }

                results[i] = new Opening(crate, checked(start + crate.RequiredMinutes));
            }
            return (verdict, Array.AsReadOnly(results));
        }
    }
}
