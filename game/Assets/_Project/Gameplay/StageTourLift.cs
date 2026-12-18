using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourLift
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Success }

        public static (Status Outcome, IReadOnlyList<IReadOnlyList<string>> Groups, int TotalMinutes) Plan(
            CargoFit.Feature? declared, IReadOnlyList<(string Id, int Kg)> queue,
            int capacityKg, int places, int cycleMinutes)
        {
            var empty = Array.Empty<IReadOnlyList<string>>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty, 0);

            if (queue == null || capacityKg <= 0 || places <= 0 || cycleMinutes <= 0)
                return (Status.InvalidData, empty, 0);

            bool overweight = false;
            foreach (var pallet in queue)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.Kg < 0)
                    return (Status.InvalidData, empty, 0);
                if (pallet.Kg > capacityKg) overweight = true;
            }
            if (overweight) return (Status.Infeasible, empty, 0);

            // Taking the longest feasible prefix can only shorten the remaining
            // suffix. Removing its leading pallets never requires an extra cycle.
            var groups = new List<IReadOnlyList<string>>();
            int next = 0;
            while (next < queue.Count)
            {
                var ids = new List<string>();
                int remainingKg = capacityKg;
                while (next < queue.Count && ids.Count < places && queue[next].Kg <= remainingKg)
                {
                    var pallet = queue[next++];
                    ids.Add(pallet.Id);
                    remainingKg -= pallet.Kg;
                }
                groups.Add(ids.AsReadOnly());
            }

            if (groups.Count > int.MaxValue / cycleMinutes)
                return (Status.InvalidData, empty, 0);
            return (Status.Success, groups.AsReadOnly(), groups.Count * cycleMinutes);
        }
    }
}
