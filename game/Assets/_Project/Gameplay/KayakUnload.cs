using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakUnload
    {
        public readonly struct Boat
        {
            public readonly string Id;
            public readonly string LandingId;

            public Boat(string id, string landingId)
            {
                Id = id;
                LandingId = landingId;
            }
        }

        public readonly struct Rack
        {
            public readonly string Id;
            public readonly IReadOnlyList<Boat> TopFirst;

            public Rack(string id, IReadOnlyList<Boat> topFirst)
            {
                Id = id;
                TopFirst = topFirst;
            }
        }

        public enum Move { ToYard, Deliver, Restore }
        public enum Outcome { NotChecked, InvalidData, InsufficientSpace, Ready }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int? Peak { get; }
            public IReadOnlyList<(string RackId, Move Kind, string BoatId)> Operations { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? peak = null,
                List<(string, Move, string)> operations = null)
            {
                Fit = fit;
                Status = status;
                Peak = peak;
                Operations = operations?.AsReadOnly();
            }
        }

        // Independent racks share the yard. A failed capacity check still reports the required peak.
        public static Result Plan(CargoFit.Feature? declared, string landingId,
            IReadOnlyList<Rack> racks, int yardCapacity = int.MaxValue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotChecked);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (string.IsNullOrWhiteSpace(landingId) || racks == null || yardCapacity < 0)
                return invalid;

            var ordered = new SortedDictionary<string, Rack>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || rack.TopFirst == null ||
                    ordered.ContainsKey(rack.Id))
                    return invalid;
                ordered.Add(rack.Id, rack);
                foreach (var boat in rack.TopFirst)
                    if (string.IsNullOrWhiteSpace(boat.Id) || string.IsNullOrWhiteSpace(boat.LandingId)
                        || !ids.Add(boat.Id))
                        return invalid;
            }

            var operations = new List<(string, Move, string)>();
            int peak = 0;
            foreach (var rack in ordered.Values)
            {
                var boats = rack.TopFirst;
                int last = boats.Count - 1;
                while (last >= 0 && boats[last].LandingId != landingId)
                    last--;

                // Leave blockers on the yard until the deepest delivery is clear.
                int blockers = 0;
                for (int i = 0; i <= last; i++)
                {
                    bool deliver = boats[i].LandingId == landingId;
                    if (!deliver) blockers++;
                    if (blockers <= yardCapacity)
                    {
                        if (operations.Count == int.MaxValue) return invalid;
                        operations.Add((rack.Id, deliver ? Move.Deliver : Move.ToYard, boats[i].Id));
                    }
                }
                peak = Math.Max(peak, blockers);
                if (peak > yardCapacity) continue;
                if (blockers > int.MaxValue - operations.Count) return invalid;

                for (int i = last - 1; i >= 0; i--)
                    if (boats[i].LandingId != landingId)
                        operations.Add((rack.Id, Move.Restore, boats[i].Id));
            }

            return peak > yardCapacity
                ? new Result(fit, Outcome.InsufficientSpace, peak)
                : new Result(fit, Outcome.Ready, peak, operations);
        }
    }
}
