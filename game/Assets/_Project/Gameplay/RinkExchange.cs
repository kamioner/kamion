using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkExchange
    {
        public readonly struct Request
        {
            public readonly string Serial;
            public readonly string Variant;

            public Request(string serial, string variant)
            {
                Serial = serial;
                Variant = variant;
            }
        }

        public readonly struct Spare
        {
            public readonly string Id;
            public readonly string Variant;
            public readonly bool Serviceable;

            public Spare(string id, string variant, bool serviceable)
            {
                Id = id;
                Variant = variant;
                Serviceable = serviceable;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Complete, Shortage }

        public sealed class Plan
        {
            // Each pickup is paired with the spare delivered in the same exchange.
            public IReadOnlyList<(Request Pickup, string SpareId)> Pickups { get; }
            public IReadOnlyList<Request> Unfulfilled { get; }

            internal Plan(List<(Request, string)> pickups, List<Request> unfulfilled)
            {
                Pickups = pickups.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        public static (Status Status, Plan Plan) Evaluate(CargoFit.Feature? declared,
            IReadOnlyList<Request> requests, IReadOnlyList<Spare> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (requests == null || stock == null) return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var available = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var spare in stock)
            {
                if (string.IsNullOrWhiteSpace(spare.Id) || string.IsNullOrWhiteSpace(spare.Variant)
                    || !ids.Add(spare.Id))
                    return (Status.InvalidData, null);

                if (!spare.Serviceable) continue;
                if (!available.TryGetValue(spare.Variant, out var pool))
                {
                    pool = new SortedSet<string>(StringComparer.Ordinal);
                    available.Add(spare.Variant, pool);
                }
                pool.Add(spare.Id);
            }

            var reported = new Dictionary<string, string>(StringComparer.Ordinal);
            var pickups = new List<(Request, string)>();
            var unfulfilled = new List<Request>();
            foreach (var request in requests)
            {
                if (string.IsNullOrWhiteSpace(request.Serial) || string.IsNullOrWhiteSpace(request.Variant))
                    return (Status.InvalidData, null);

                if (reported.TryGetValue(request.Serial, out var variant))
                {
                    if (variant != request.Variant) return (Status.InvalidData, null);
                    continue;
                }
                reported.Add(request.Serial, request.Variant);

                if (!available.TryGetValue(request.Variant, out var pool) || pool.Count == 0)
                {
                    unfulfilled.Add(request);
                    continue;
                }
                var id = pool.Min;
                pool.Remove(id);
                pickups.Add((request, id));
            }

            return (unfulfilled.Count == 0 ? Status.Complete : Status.Shortage,
                new Plan(pickups, unfulfilled));
        }
    }
}
