using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragVanStops
    {
        public enum Outcome { NoPlan, InvalidData, Feasible, OverCapacity }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long Grams;
            public readonly int Slots;

            public Pallet(string id, long grams, int slots = 1)
            {
                Id = id;
                Grams = grams;
                Slots = slots;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> DeliveryIds;
            public readonly IReadOnlyList<Pallet> Returns;

            public Stop(string id, IReadOnlyList<string> deliveryIds, IReadOnlyList<Pallet> returns)
            {
                Id = id;
                DeliveryIds = deliveryIds;
                Returns = returns;
            }
        }

        public readonly struct Stage
        {
            // Zero denotes departure. Subsequent stages follow the supplied stop order.
            public readonly int Number;
            public readonly string StopId;
            public readonly long Grams, Slots, ExcessGrams, ExcessSlots;

            internal Stage(int number, string stopId, long grams, long slots, long maxGrams, long maxSlots)
            {
                Number = number;
                StopId = stopId;
                Grams = grams;
                Slots = slots;
                ExcessGrams = Math.Max(0, grams - maxGrams);
                ExcessSlots = Math.Max(0, slots - maxSlots);
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Stage? FirstExcess) Evaluate(
            CargoFit.Feature? declared, long maxGrams, long maxSlots,
            IReadOnlyList<Pallet> manifest, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NoPlan, null);

            var invalid = (fit, Outcome.InvalidData, (Stage?)null);
            if (maxGrams <= 0 || maxSlots <= 0 || manifest == null || stops == null)
                return invalid;

            var defined = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Dictionary<string, Pallet>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            long grams = 0, slots = 0;
            Stage? first = null;

            bool Load(Pallet pallet)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !defined.Add(pallet.Id) ||
                    pallet.Grams <= 0 || pallet.Slots <= 0 ||
                    grams > long.MaxValue - pallet.Grams || slots > long.MaxValue - pallet.Slots)
                    return false;

                grams += pallet.Grams;
                slots += pallet.Slots;
                return true;
            }

            void CheckStage(int number, string id)
            {
                if (!first.HasValue && (grams > maxGrams || slots > maxSlots))
                    first = new Stage(number, id, grams, slots, maxGrams, maxSlots);
            }

            foreach (var pallet in manifest)
            {
                if (!Load(pallet)) return invalid;
                pending.Add(pallet.Id, pallet);
            }
            CheckStage(0, null);

            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || !visited.Add(stop.Id) ||
                    stop.DeliveryIds == null || stop.Returns == null)
                    return invalid;

                foreach (var id in stop.DeliveryIds)
                {
                    if (id == null || !pending.TryGetValue(id, out var pallet)) return invalid;
                    pending.Remove(id);
                    grams -= pallet.Grams;
                    slots -= pallet.Slots;
                }

                // Unloading can only reduce the load. Check the entire pickup together.
                foreach (var item in stop.Returns)
                    if (!Load(item)) return invalid;
                CheckStage(i + 1, stop.Id);
            }

            return (fit, first.HasValue ? Outcome.OverCapacity : Outcome.Feasible, first);
        }
    }
}
