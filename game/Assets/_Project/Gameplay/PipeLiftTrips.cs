using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeLiftTrips
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long MassG;

            public Crate(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public sealed class Trip
        {
            public IReadOnlyList<Crate> Crates { get; }
            public long GrossMassG { get; }

            internal Trip(List<Crate> crates, long grossMassG)
            {
                Crates = crates.AsReadOnly();
                GrossMassG = grossMassG;
            }
        }

        public enum Outcome { Planned, InvalidData, Infeasible }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<Trip> Trips { get; }

            internal Result(Outcome status, List<Trip> trips = null)
            {
                Status = status;
                Trips = trips == null ? (IReadOnlyList<Trip>)Array.Empty<Trip>() : trips.AsReadOnly();
            }
        }

        // Slots count crates only. Crew mass is included in every gross load.
        public static (CargoFit.Verdict Verdict, Result Operation) Plan(
            CargoFit.Feature? declared, long limitG, long crewG, int slots, IReadOnlyList<Crate> queue)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (queue == null || limitG <= 0 || crewG < 0 || slots <= 0)
                return (verdict, new Result(Outcome.InvalidData));

            // Validate the entire queue before reporting a capacity failure.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long capacityG = limitG - crewG;
            bool blocked = false;
            foreach (var crate in queue)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) || crate.MassG <= 0)
                    return (verdict, new Result(Outcome.InvalidData));
                if (crate.MassG > capacityG)
                    blocked = true;
            }
            if (blocked)
                return (verdict, new Result(Outcome.Infeasible));

            var trips = new List<Trip>();
            var load = new List<Crate>();
            long grossG = crewG;
            foreach (var crate in queue)
            {
                // Compare with remaining capacity before adding, even at long.MaxValue.
                if (load.Count == slots || crate.MassG > limitG - grossG)
                {
                    trips.Add(new Trip(load, grossG));
                    load = new List<Crate>();
                    grossG = crewG;
                }
                load.Add(crate);
                grossG = checked(grossG + crate.MassG);
            }
            if (load.Count != 0)
                trips.Add(new Trip(load, grossG));
            return (verdict, new Result(Outcome.Planned, trips));
        }
    }
}
