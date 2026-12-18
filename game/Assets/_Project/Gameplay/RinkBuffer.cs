using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class RinkBuffer
    {
        public enum Kind { Withdrawal, Delivery }
        public enum Status { Unknown, Incompatible, InvalidData, Feasible, OverCapacity, Shortage }

        public readonly struct Movement
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly Kind Kind;
            public readonly long Pallets;

            public Movement(string id, long minute, Kind kind, long pallets)
            {
                Id = id;
                Minute = minute;
                Kind = kind;
                Pallets = pallets;
            }
        }

        // Peak includes the opening stock and the entire scheduled balance.
        // OverCapacity without a movement means the yard was already overfull.
        public static (Status Status, long? Peak, Movement? FirstViolation) Evaluate(
            CargoFit.Feature? declared, long capacity, long initial, IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);

            if (capacity < 0 || initial < 0 || movements == null)
                return (Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var move in movements)
            {
                if (string.IsNullOrWhiteSpace(move.Id) || !ids.Add(move.Id) ||
                    move.Minute < 0 || move.Pallets <= 0 ||
                    (move.Kind != Kind.Withdrawal && move.Kind != Kind.Delivery))
                    return (Status.InvalidData, null, null);
            }

            long stock = initial;
            long peak = initial;
            var status = initial > capacity ? Status.OverCapacity : Status.Feasible;
            Movement? first = null;
            // Stable ordering retains input order within each phase of a minute.
            foreach (var move in movements.OrderBy(m => m.Minute).ThenBy(m => m.Kind == Kind.Delivery))
            {
                try
                {
                    stock = checked(stock + (move.Kind == Kind.Delivery ? move.Pallets : -move.Pallets));
                }
                catch (OverflowException)
                {
                    return (Status.InvalidData, null, null);
                }

                peak = Math.Max(peak, stock);
                if (status == Status.Feasible && (stock < 0 || stock > capacity))
                {
                    status = stock < 0 ? Status.Shortage : Status.OverCapacity;
                    first = move;
                }
            }
            return (status, peak, first);
        }
    }
}
