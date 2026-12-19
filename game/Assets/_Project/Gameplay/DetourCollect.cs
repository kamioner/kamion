using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourCollect
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        [Flags]
        public enum Shortage { None = 0, Mass = 1, Slots = 2 }

        public sealed class Plan
        {
            public IReadOnlyList<(Pallet Pallet, Shortage Reason)> Decisions { get; }
            public long RemainingMassG { get; }
            public int RemainingSlots { get; }

            internal Plan(List<(Pallet, Shortage)> decisions, long massG, int slots)
            {
                Decisions = decisions.AsReadOnly();
                RemainingMassG = massG;
                RemainingSlots = slots;
            }
        }

        // One slot per pallet. None means collected. Validate even after capacity runs out.
        public static (CargoFit.Verdict Status, Plan Result) Select(
            CargoFit.Feature? declared, long freeMassG, int freeSlots, IEnumerable<Pallet> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (freeMassG < 0) throw new ArgumentOutOfRangeException(nameof(freeMassG));
            if (freeSlots < 0) throw new ArgumentOutOfRangeException(nameof(freeSlots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new List<(Pallet, Shortage)>();
            foreach (var pallet in requests)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.Id.Trim() != pallet.Id ||
                    !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected a unique, nonempty, trimmed pallet ID.", nameof(requests));
                if (pallet.MassG <= 0)
                    throw new ArgumentOutOfRangeException(nameof(requests), "Pallet mass must be positive.");

                var reason = Shortage.None;
                if (pallet.MassG > freeMassG) reason |= Shortage.Mass;
                if (freeSlots == 0) reason |= Shortage.Slots;
                if (reason == Shortage.None)
                {
                    freeMassG -= pallet.MassG;
                    freeSlots--;
                }
                decisions.Add((pallet, reason));
            }
            return (status, new Plan(decisions, freeMassG, freeSlots));
        }
    }
}
