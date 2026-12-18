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

            var ordered = new SortedDictionary<string, (IReadOnlyList<Boat> Boats, int Last)>(StringComparer.Ordinal);
            int peak = 0;
            long count = 0;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || rack.TopFirst == null ||
                    ordered.ContainsKey(rack.Id))
                    return invalid;
                int last = -1;
                int deliveries = 0;
                for (int i = 0; i < rack.TopFirst.Count; i++)
                {
                    var boat = rack.TopFirst[i];
                    if (string.IsNullOrWhiteSpace(boat.Id) || string.IsNullOrWhiteSpace(boat.LandingId)
                        || !ids.Add(boat.Id))
                        return invalid;
                    if (boat.LandingId == landingId)
                    {
                        last = i;
                        deliveries++;
                    }
                }

                int blockers = last + 1 - deliveries;
                peak = Math.Max(peak, blockers);
                count += deliveries + 2L * blockers;
                if (count > int.MaxValue) return invalid;
                ordered.Add(rack.Id, (rack.TopFirst, last));
            }

            if (peak > yardCapacity)
                return new Result(fit, Outcome.InsufficientSpace, peak);

            var operations = new List<(string, Move, string)>((int)count);
            foreach (var rack in ordered)
            {
                var (boats, last) = rack.Value;
                // Leave blockers on the yard until the deepest delivery is clear.
                for (int i = 0; i <= last; i++)
                {
                    var move = boats[i].LandingId == landingId ? Move.Deliver : Move.ToYard;
                    operations.Add((rack.Key, move, boats[i].Id));
                }
                for (int i = last - 1; i >= 0; i--)
                    if (boats[i].LandingId != landingId)
                        operations.Add((rack.Key, Move.Restore, boats[i].Id));
            }
            return new Result(fit, Outcome.Ready, peak, operations);
        }
    }
}
