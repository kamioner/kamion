using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunBackhaul
    {
        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Completed }

        public readonly struct Rack
        {
            public readonly string Id;
            public readonly long Grams;
            public readonly int Slots;

            public Rack(string id, long grams, int slots)
            {
                Id = id;
                Grams = grams;
                Slots = slots;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long UnloadGrams;
            public readonly int UnloadSlots;
            public readonly IReadOnlyList<Rack> Requests;

            public Stop(string id, long unloadGrams, int unloadSlots, params Rack[] requests)
            {
                Id = id;
                UnloadGrams = unloadGrams;
                UnloadSlots = unloadSlots;
                Requests = requests;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<string> Accepted;
            public readonly IReadOnlyList<string> Left;
            public readonly IReadOnlyList<(string StopId, long Grams, int Slots)> States;

            internal Result(List<string> accepted, List<string> left,
                List<(string, long, int)> states)
            {
                Accepted = accepted.AsReadOnly();
                Left = left.AsReadOnly();
                States = states.AsReadOnly();
            }
        }

        // Initial load consists only of deliveries. Requests belong to their stop.
        public static (CargoFit.Verdict Verdict, Outcome Status, Result Plan) Calculate(
            CargoFit.Feature? declared, long maxGrams, int maxSlots,
            long initialGrams, int initialSlots, IReadOnlyList<Stop> route)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.NotEvaluated, null);

            if (maxGrams <= 0 || maxSlots <= 0 || initialGrams < 0 || initialSlots < 0 ||
                route == null || route.Count == 0)
                return (verdict, Outcome.InvalidData, null);

            var stops = new HashSet<string>(StringComparer.Ordinal);
            var racks = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in route)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !stops.Add(stop.Id) ||
                    stop.UnloadGrams < 0 || stop.UnloadSlots < 0 || stop.Requests == null)
                    return (verdict, Outcome.InvalidData, null);

                foreach (var rack in stop.Requests)
                    if (string.IsNullOrWhiteSpace(rack.Id) || !racks.Add(rack.Id) ||
                        rack.Grams <= 0 || rack.Slots <= 0)
                        return (verdict, Outcome.InvalidData, null);
            }

            if (initialGrams > maxGrams || initialSlots > maxSlots)
                return (verdict, Outcome.Infeasible, null);

            var accepted = new List<string>();
            var left = new List<string>();
            var states = new List<(string, long, int)>();
            long grams = initialGrams;
            int slots = initialSlots;
            long deliveryGrams = initialGrams;
            int deliverySlots = initialSlots;
            foreach (var stop in route)
            {
                if (stop.UnloadGrams > deliveryGrams || stop.UnloadSlots > deliverySlots)
                    return (verdict, Outcome.Infeasible, null);

                deliveryGrams -= stop.UnloadGrams;
                deliverySlots -= stop.UnloadSlots;
                grams -= stop.UnloadGrams;
                slots -= stop.UnloadSlots;
                foreach (var rack in stop.Requests)
                {
                    // Compare against free capacity before adding, even at MaxValue.
                    if (rack.Grams > maxGrams - grams || rack.Slots > maxSlots - slots)
                    {
                        left.Add(rack.Id);
                        continue;
                    }
                    grams += rack.Grams;
                    slots += rack.Slots;
                    accepted.Add(rack.Id);
                }
                states.Add((stop.Id, grams, slots));
            }
            return (verdict, Outcome.Completed, new Result(accepted, left, states));
        }
    }
}
