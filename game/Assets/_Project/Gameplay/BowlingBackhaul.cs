using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingBackhaul
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly int Slots;

            public Pallet(string id, long massG, int slots)
            {
                Id = id;
                MassG = massG;
                Slots = slots;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Deliveries, Returns;

            public Stop(string id, IReadOnlyList<string> deliveries, IReadOnlyList<string> returns)
            {
                Id = id;
                Deliveries = deliveries;
                Returns = returns;
            }
        }

        public enum Phase { Initial, Delivery, Return }
        public enum Reason { Absent, AlreadyLoaded, MassLimit, SlotLimit }

        public readonly struct Failure
        {
            public readonly string StopId, PalletId;
            public readonly Phase Phase;
            public readonly int Index;
            public readonly Reason Reason;

            internal Failure(string stopId, string palletId, Phase phase, int index, Reason reason)
            {
                StopId = stopId;
                PalletId = palletId;
                Phase = phase;
                Index = index;
                Reason = reason;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string StopId, long MassG, int Slots)> Completed { get; }
            public Failure? FirstFailure { get; }

            internal Result(List<(string, long, int)> completed, Failure? failure)
            {
                Completed = completed.AsReadOnly();
                FirstFailure = failure;
            }
        }

        // Invalid manifests throw ArgumentException. A legal manifest may still fail
        // at a zero-based move within a phase. Initial loading has no stop ID.
        public static (CargoFit.Verdict Status, Result Operation) Check(
            CargoFit.Feature? declared, long maxMassG, int maxSlots,
            IReadOnlyList<Pallet> pallets, IReadOnlyList<string> initial, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (maxMassG <= 0) throw new ArgumentOutOfRangeException(nameof(maxMassG));
            if (maxSlots <= 0) throw new ArgumentOutOfRangeException(nameof(maxSlots));
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var catalog = new Dictionary<string, Pallet>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.MassG <= 0 || pallet.Slots <= 0)
                    throw new ArgumentException("Invalid pallet definition.", nameof(pallets));
                catalog.Add(pallet.Id, pallet);
            }

            void Validate(IReadOnlyList<string> ids)
            {
                if (ids == null) throw new ArgumentNullException(nameof(ids));
                foreach (string id in ids)
                    if (id == null || !catalog.ContainsKey(id))
                        throw new ArgumentException($"Undefined pallet '{id}'.", nameof(ids));
            }

            Validate(initial);
            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !stopIds.Add(stop.Id))
                    throw new ArgumentException("Missing or duplicate stop ID.", nameof(stops));
                Validate(stop.Deliveries);
                Validate(stop.Returns);
            }

            var completed = new List<(string, long, int)>();
            var loaded = new HashSet<string>(StringComparer.Ordinal);
            long mass = 0;
            int slots = 0;

            Failure? Apply(string stopId, Phase phase, IReadOnlyList<string> ids)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    string id = ids[i];
                    var pallet = catalog[id];
                    if (phase == Phase.Delivery)
                    {
                        if (!loaded.Remove(id))
                            return new Failure(stopId, id, phase, i, Reason.Absent);
                        mass -= pallet.MassG;
                        slots -= pallet.Slots;
                        continue;
                    }

                    if (loaded.Contains(id))
                        return new Failure(stopId, id, phase, i, Reason.AlreadyLoaded);
                    // Compare remaining capacity before adding, even at numeric maxima.
                    if (pallet.MassG > maxMassG - mass)
                        return new Failure(stopId, id, phase, i, Reason.MassLimit);
                    if (pallet.Slots > maxSlots - slots)
                        return new Failure(stopId, id, phase, i, Reason.SlotLimit);
                    loaded.Add(id);
                    mass += pallet.MassG;
                    slots += pallet.Slots;
                }
                return null;
            }

            var failure = Apply(null, Phase.Initial, initial);
            foreach (var stop in stops)
            {
                if (failure.HasValue) break;
                failure = Apply(stop.Id, Phase.Delivery, stop.Deliveries)
                    ?? Apply(stop.Id, Phase.Return, stop.Returns);
                if (!failure.HasValue)
                    completed.Add((stop.Id, mass, slots));
            }
            return (fit.Status, new Result(completed, failure));
        }
    }
}
