using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomPickup
    {
        [Flags]
        public enum Limit { None = 0, Slots = 1, Mass = 2 }
        public enum Phase { Initial, Unload, Pickup }
        public enum Failure { None, Overload, Absent, AlreadyLoaded }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int Kg;
            public Pallet(string id, int kg) { Id = id; Kg = kg; }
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

        public readonly struct Load
        {
            public readonly string StopId, PalletId;
            public readonly Phase Phase;
            public readonly int Slots;
            public readonly long Kg;

            internal Load(string stop, string pallet, Phase phase, int slots, long kg)
            {
                StopId = stop;
                PalletId = pallet;
                Phase = phase;
                Slots = slots;
                Kg = kg;
            }
        }

        public sealed class Report
        {
            private readonly List<Load> history = new List<Load>();
            public IReadOnlyList<Load> History { get; }
            public int PeakSlots { get; private set; }
            public long PeakKg { get; private set; }
            public Limit FirstExcess { get; private set; }
            public Load? FirstOverload { get; private set; }
            public Failure Reason { get; private set; }
            public Load? RejectedMove { get; private set; }

            internal Report() { History = history.AsReadOnly(); }

            internal void Record(Load load, int maxSlots, long maxKg)
            {
                history.Add(load);
                PeakSlots = Math.Max(PeakSlots, load.Slots);
                PeakKg = Math.Max(PeakKg, load.Kg);
                if (FirstOverload.HasValue) return;
                if (load.Slots > maxSlots) FirstExcess |= Limit.Slots;
                if (load.Kg > maxKg) FirstExcess |= Limit.Mass;
                if (FirstExcess == Limit.None) return;
                FirstOverload = load;
                Reason = Failure.Overload;
            }

            internal void Reject(Load attempted)
            {
                RejectedMove = attempted;
                if (Reason == Failure.None)
                    Reason = attempted.Phase == Phase.Unload ? Failure.Absent : Failure.AlreadyLoaded;
            }
        }

        // Invalid definitions/references throw ArgumentException. A valid but infeasible
        // route keeps its first failure. Peaks cover the plan up to an impossible move.
        public static (CargoFit.Verdict Status, Report Result) Simulate(
            CargoFit.Feature? declared, int maxSlots, long maxKg, IReadOnlyList<Pallet> catalog,
            IReadOnlyList<string> initial, IReadOnlyList<Stop> stops)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (maxSlots <= 0) throw new ArgumentOutOfRangeException(nameof(maxSlots));
            if (maxKg <= 0) throw new ArgumentOutOfRangeException(nameof(maxKg));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var weights = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in catalog)
            {
                if (!ValidId(item.Id) || item.Kg <= 0 || weights.ContainsKey(item.Id))
                    throw new ArgumentException("Invalid pallet definition", nameof(catalog));
                weights.Add(item.Id, item.Kg);
            }

            ValidateIds(initial, weights);
            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (!ValidId(stop.Id) || !stopIds.Add(stop.Id))
                    throw new ArgumentException("Invalid stop definition", nameof(stops));
                ValidateIds(stop.Deliveries, weights);
                ValidateIds(stop.Returns, weights);
            }

            var aboard = new HashSet<string>(StringComparer.Ordinal);
            long kg = 0;
            foreach (var id in initial)
            {
                if (!aboard.Add(id)) throw new ArgumentException("Duplicate initial pallet", nameof(initial));
                kg = checked(kg + weights[id]);
            }

            var report = new Report();
            report.Record(new Load(null, null, Phase.Initial, aboard.Count, kg), maxSlots, maxKg);
            foreach (var stop in stops)
            {
                if (!Move(stop.Id, stop.Deliveries, Phase.Unload) ||
                    !Move(stop.Id, stop.Returns, Phase.Pickup)) break;
            }
            return (status, report);

            bool Move(string stopId, IReadOnlyList<string> ids, Phase phase)
            {
                foreach (var id in ids)
                {
                    bool pickup = phase == Phase.Pickup;
                    if (!(pickup ? aboard.Add(id) : aboard.Remove(id)))
                    {
                        report.Reject(new Load(stopId, id, phase, aboard.Count, kg));
                        return false;
                    }
                    kg = checked(kg + (pickup ? weights[id] : -weights[id]));
                    report.Record(new Load(stopId, id, phase, aboard.Count, kg), maxSlots, maxKg);
                }
                return true;
            }
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static void ValidateIds(IReadOnlyList<string> ids, Dictionary<string, int> weights)
        {
            if (ids == null) throw new ArgumentNullException(nameof(ids));
            foreach (var id in ids)
                if (id == null || !weights.ContainsKey(id))
                    throw new ArgumentException("Unknown pallet", nameof(ids));
        }
    }
}
