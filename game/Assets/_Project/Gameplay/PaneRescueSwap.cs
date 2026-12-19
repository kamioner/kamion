using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueSwap
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly int Removed;
            public readonly int Delivered;

            public Stop(string id, int removed, int delivered)
            {
                Id = id;
                Removed = removed;
                Delivered = delivered;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, InsufficientSpace, Feasible }

        // Available slots exclude the new panes already loaded at departure.
        // A zero reserve has no limiting stop. A shortfall still reports the required reserve.
        public static (CargoFit.Verdict Fit, Outcome Status, int? MinimumFree, string FirstPeakId)
            Evaluate(CargoFit.Feature? declared, IReadOnlyList<Stop> queue, int? availableFree = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null, null);
            if (queue == null || availableFree < 0)
                return (fit, Outcome.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            // At most Int32.MaxValue stops with Int32 counts fit safely in Int64.
            long occupiedDelta = 0;
            int minimum = 0;
            string peak = null;
            foreach (var stop in queue)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) ||
                    stop.Removed < 0 || stop.Delivered < 0)
                    return (fit, Outcome.InvalidData, null, null);

                // Returns must be secured before unloading can release any slots here.
                occupiedDelta += stop.Removed;
                if (occupiedDelta > int.MaxValue)
                    return (fit, Outcome.InvalidData, null, null);
                if (occupiedDelta > minimum)
                {
                    minimum = (int)occupiedDelta;
                    peak = stop.Id;
                }
                occupiedDelta -= stop.Delivered;
            }

            var status = availableFree < minimum ? Outcome.InsufficientSpace : Outcome.Feasible;
            return (fit, status, minimum, peak);
        }
    }
}
