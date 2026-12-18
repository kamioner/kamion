using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardLoadAccess
    {
        public enum Outcome { Complete, InvalidData, Infeasible }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string ClubId;

            public Crate(string id, string clubId)
            {
                Id = id;
                ClubId = clubId;
            }
        }

        public sealed class Visit
        {
            public string ClubId { get; }
            public IReadOnlyList<string> Blockers { get; }

            internal Visit(string clubId, List<string> blockers)
            {
                ClubId = clubId;
                Blockers = blockers.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<Visit> Visits { get; }
            public IReadOnlyList<Crate> Remaining { get; }

            internal Result(Outcome status, List<Visit> visits, List<Crate> remaining)
            {
                Status = status;
                Visits = visits.AsReadOnly();
                Remaining = remaining.AsReadOnly();
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Door first. A stop with no consignment leaves the completed prefix intact.
        public static (CargoFit.Verdict Fit, Result Plan) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Crate> row, IReadOnlyList<string> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            var visits = new List<Visit>();
            var remaining = new List<Crate>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (row == null || route == null)
                return (fit, new Result(Outcome.InvalidData, visits, remaining));

            foreach (var crate in row)
                if (!ValidId(crate.Id) || !ValidId(crate.ClubId) || !ids.Add(crate.Id))
                    return (fit, new Result(Outcome.InvalidData, visits, remaining));
            foreach (var club in route)
                if (!ValidId(club))
                    return (fit, new Result(Outcome.InvalidData, visits, remaining));

            remaining.AddRange(row);
            foreach (var club in route)
            {
                int last = remaining.FindLastIndex(c => c.ClubId == club);
                if (last < 0)
                    return (fit, new Result(Outcome.Infeasible, visits, remaining));

                var blockers = new List<string>();
                for (int i = 0; i < last; i++)
                    if (remaining[i].ClubId != club)
                        blockers.Add(remaining[i].Id);

                // Stable removal models putting all foreign crates back in door order.
                remaining.RemoveAll(c => c.ClubId == club);
                visits.Add(new Visit(club, blockers));
            }
            return (fit, new Result(Outcome.Complete, visits, remaining));
        }
    }
}
