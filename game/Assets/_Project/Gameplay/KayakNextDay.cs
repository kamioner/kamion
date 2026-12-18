using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class KayakNextDay
    {
        public enum Kind { ReadyReturn, Issue }

        public readonly struct Stock
        {
            public readonly string LandingId, BoatTypeId;
            public readonly int Initial;

            public Stock(string landingId, string boatTypeId, int initial)
            {
                LandingId = landingId;
                BoatTypeId = boatTypeId;
                Initial = initial;
            }
        }

        public readonly struct Movement
        {
            public readonly string Id, LandingId, BoatTypeId;
            public readonly long Minute;
            public readonly Kind Action;
            public readonly int Count;

            public Movement(string id, string landingId, string boatTypeId, long minute, Kind action, int count)
            {
                Id = id;
                LandingId = landingId;
                BoatTypeId = boatTypeId;
                Minute = minute;
                Action = action;
                Count = count;
            }
        }

        public readonly struct Need
        {
            public readonly Stock Opening;
            public readonly int Additional;
            public readonly long? FirstShortageMinute;

            internal Need(Stock opening, int additional, long? first)
            {
                Opening = opening;
                Additional = additional;
                FirstShortageMinute = first;
            }
        }

        // One opening per pair, including zero stock. All movements must belong to [start, end).
        // A missing plan denotes a cargo gate failure. Invalid scenarios throw before returning any rows.
        public static (CargoFit.Verdict Status, IReadOnlyList<Need> Plan) Calculate(
            CargoFit.Feature? declared, long start, long end,
            IReadOnlyList<Stock> openings, IReadOnlyList<Movement> movements)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (start < 0 || end <= start) throw new ArgumentException("Invalid day window.");
            if (openings == null) throw new ArgumentNullException(nameof(openings));
            if (movements == null) throw new ArgumentNullException(nameof(movements));

            var groups = new Dictionary<(string, string), List<Movement>>();
            foreach (var stock in openings)
            {
                if (string.IsNullOrWhiteSpace(stock.LandingId) || string.IsNullOrWhiteSpace(stock.BoatTypeId)
                    || stock.Initial < 0)
                    throw new ArgumentException("Invalid opening stock.", nameof(openings));
                groups.Add((stock.LandingId, stock.BoatTypeId), new List<Movement>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var move in movements)
            {
                if (string.IsNullOrWhiteSpace(move.Id) || !ids.Add(move.Id)
                    || move.Minute < start || move.Minute >= end || move.Count <= 0
                    || (move.Action != Kind.ReadyReturn && move.Action != Kind.Issue)
                    || !groups.TryGetValue((move.LandingId, move.BoatTypeId), out var group))
                    throw new ArgumentException("Invalid, duplicate or unassigned movement.", nameof(movements));
                group.Add(move);
            }

            var plan = new List<Need>(openings.Count);
            foreach (var stock in openings.OrderBy(s => s.LandingId, StringComparer.Ordinal)
                                          .ThenBy(s => s.BoatTypeId, StringComparer.Ordinal))
            {
                var group = groups[(stock.LandingId, stock.BoatTypeId)];
                long balance = stock.Initial, peak = balance, minimum = balance;
                long? first = null;
                foreach (var move in group.OrderBy(m => m.Minute)
                                          .ThenBy(m => m.Action == Kind.ReadyReturn ? 0 : 1)
                                          .ThenBy(m => m.Id, StringComparer.Ordinal))
                {
                    balance = checked(balance + (move.Action == Kind.Issue ? -move.Count : move.Count));
                    if (balance < 0 && !first.HasValue) first = move.Minute;
                    minimum = Math.Min(minimum, balance);
                    peak = Math.Max(peak, balance);
                }

                // Delivering before opening shifts every prefix, including the peak, by the same amount.
                int additional = checked((int)Math.Max(0L, -minimum));
                if (peak + additional > int.MaxValue)
                    throw new OverflowException("Replenished stock exceeds Int32.");
                plan.Add(new Need(stock, additional, first));
            }
            return (status, plan.AsReadOnly());
        }
    }
}
