using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaClubBackhaul
    {
        public enum Outcome { BlockedByFit, InvalidData, Infeasible, Success }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string ClubId;

            public Pallet(string id, string clubId)
            {
                Id = id;
                ClubId = clubId;
            }
        }

        // Each club collects all its pallets at one stop. A route must cover the entire load.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<int> TemporaryCounts) Plan(
            IReadOnlyList<Pallet> fromDoors, IReadOnlyList<string> clubs, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.BlockedByFit, null);
            if (fromDoors == null || clubs == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var pending = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new List<string>();
            foreach (var pallet in fromDoors)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.ClubId))
                    return (fit, Outcome.InvalidData, null);
                pending.Add(pallet.ClubId);
                remaining.Add(pallet.ClubId);
            }

            foreach (string club in clubs)
                if (!pending.Remove(club))
                    return (fit, Outcome.InvalidData, null);
            if (pending.Count != 0)
                return (fit, Outcome.Infeasible, null);

            var counts = new List<int>();
            foreach (string club in clubs)
            {
                // The prefix through the last own pallet contains every pallet for this club.
                // RemoveAll preserves the order of the foreign pallets for the next stop.
                int prefixLength = checked(remaining.LastIndexOf(club) + 1);
                int collected = remaining.RemoveAll(owner => owner == club);
                counts.Add(checked(prefixLength - collected));
            }
            return (fit, Outcome.Success, counts.AsReadOnly());
        }
    }
}
