using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkReceiverSpace
    {
        public enum Status { Unknown, Incompatible, InvalidInput, OutOfBounds, Ready }

        public readonly struct Movement
        {
            public readonly long Seconds;
            public readonly long Operation;
            public readonly long DeltaKg;

            public Movement(long seconds, long operation, long deltaKg)
            {
                Seconds = seconds;
                Operation = operation;
                DeltaKg = deltaKg;
            }
        }

        // Quantities are available only for Ready. Initial stock precedes all movements.
        public static (Status State, long? StockKg, long? UnloadKg, long? RemainingKg) Calculate(
            CargoFit.Feature? declared, long capacityKg, long initialKg, long truckKg,
            long arrivalSeconds, IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    null, null, null);

            if (capacityKg <= 0 || truckKg < 0 || arrivalSeconds < 0 || movements == null)
                return (Status.InvalidInput, null, null, null);
            if (initialKg < 0 || initialKg > capacityKg)
                return (Status.OutOfBounds, null, null, null);

            var ordered = new List<Movement>();
            foreach (var move in movements)
            {
                if (move.Seconds > arrivalSeconds) continue;
                if (move.Seconds < 0 || move.Operation < 0)
                    return (Status.InvalidInput, null, null, null);
                ordered.Add(move);
            }
            ordered.Sort((a, b) => a.Seconds != b.Seconds
                ? a.Seconds.CompareTo(b.Seconds) : a.Operation.CompareTo(b.Operation));

            // Reject ambiguous ordering before applying either tied movement.
            for (int i = 1; i < ordered.Count; i++)
                if (ordered[i].Seconds == ordered[i - 1].Seconds &&
                    ordered[i].Operation == ordered[i - 1].Operation)
                    return (Status.InvalidInput, null, null, null);

            long stock = initialKg;
            foreach (var move in ordered)
            {
                // Check before addition so even extreme deltas cannot wrap.
                if (move.DeltaKg < -stock || move.DeltaKg > capacityKg - stock)
                    return (Status.OutOfBounds, null, null, null);
                stock += move.DeltaKg;
            }

            long unload = Math.Min(truckKg, capacityKg - stock);
            return (Status.Ready, stock, unload, truckKg - unload);
        }
    }
}
