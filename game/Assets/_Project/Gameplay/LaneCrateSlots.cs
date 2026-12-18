using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneCrateSlots
    {
        public enum Refusal { NoSuitableSlot, GrossLimit }

        public sealed class Result
        {
            public long GrossG { get; }
            public IReadOnlyList<(string BallId, string SlotId)> Assignments { get; }
            public IReadOnlyList<(string BallId, Refusal Reason)> Refusals { get; }

            internal Result(long grossG, List<(string, string)> assignments,
                List<(string, Refusal)> refusals)
            {
                GrossG = grossG;
                Assignments = assignments.AsReadOnly();
                Refusals = refusals.AsReadOnly();
            }
        }

        // Both lists are ordered: scan sequence and physical slot order.
        public static (CargoFit.Verdict Status, Result Packing) Pack(
            CargoFit.Feature? declared, long tareG, long maxGrossG,
            IReadOnlyList<(string Id, int DiameterMm, long CapacityG)> slots,
            IReadOnlyList<(string Id, int DiameterMm, long MassG)> balls)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (maxGrossG <= 0 || maxGrossG < tareG)
                throw new ArgumentOutOfRangeException(nameof(maxGrossG));
            Validate(slots, nameof(slots));
            Validate(balls, nameof(balls));

            var used = new bool[slots.Count];
            var assignments = new List<(string, string)>();
            var refusals = new List<(string, Refusal)>();
            long grossG = tareG;
            foreach (var ball in balls)
            {
                // Check remaining capacity before adding, even at long.MaxValue.
                if (ball.MassG > maxGrossG - grossG)
                {
                    refusals.Add((ball.Id, Refusal.GrossLimit));
                    continue;
                }

                int i = 0;
                while (i < slots.Count && (used[i] || slots[i].DiameterMm < ball.DiameterMm ||
                    slots[i].CapacityG < ball.MassG))
                    i++;

                if (i == slots.Count)
                {
                    refusals.Add((ball.Id, Refusal.NoSuitableSlot));
                    continue;
                }

                used[i] = true;
                assignments.Add((ball.Id, slots[i].Id));
                grossG += ball.MassG;
            }
            return (status, new Result(grossG, assignments, refusals));
        }

        private static void Validate(IReadOnlyList<(string Id, int DiameterMm, long Grams)> items,
            string parameter)
        {
            if (items == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Expected a nonblank, unique ID.", parameter);
                if (item.DiameterMm <= 0 || item.Grams <= 0)
                    throw new ArgumentOutOfRangeException(parameter);
            }
        }
    }
}
