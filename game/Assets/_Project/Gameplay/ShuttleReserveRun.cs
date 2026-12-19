using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleReserveRun
    {
        // One entry of the minute plan: a delivery or a consumption of shuttle tubes.
        public readonly struct Move
        {
            public readonly string Id;
            public readonly long Minute; // continuous simulation minute, >= 0
            public readonly long Tubes;  // tubes moved, > 0

            public Move(string id, long minute, long tubes)
            {
                Id = id;
                Minute = minute;
                Tubes = tubes;
            }
        }

        public readonly struct Result
        {
            public readonly long FirstShortageMinute;       // -1 when the run never runs short
            public readonly long ShortageTubes;            // tubes missing at the first shortage minute, 0 otherwise
            public readonly long MinimalExtraInitialStock; // minimal extra initial stock with no pause in play, >= 0

            public Result(long firstShortageMinute, long shortageTubes, long minimalExtraInitialStock)
            {
                FirstShortageMinute = firstShortageMinute;
                ShortageTubes = shortageTubes;
                MinimalExtraInitialStock = minimalExtraInitialStock;
            }
        }

        // Deliveries are booked before consumption at the same minute; remaining ties by ordinal ID.
        // A later delivery never removes an earlier shortage. Invalid data throws ArgumentException,
        // unrepresentable balances throw OverflowException.
        public static (CargoFit.Verdict Status, Result? Result) Calculate(
            CargoFit.Feature? declared, long initialStock,
            IReadOnlyList<Move> consumption, IReadOnlyList<Move> deliveries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (consumption == null) throw new ArgumentNullException(nameof(consumption));
            if (deliveries == null) throw new ArgumentNullException(nameof(deliveries));
            if (initialStock < 0)
                throw new ArgumentException("Initial stock must be nonnegative.", nameof(initialStock));

            var events = new List<(long Minute, int Phase, long Delta, string Id)>(consumption.Count + deliveries.Count);
            Collect(consumption, 1, -1L, events);
            Collect(deliveries, 0, 1L, events);

            events.Sort((a, b) =>
            {
                int byMinute = a.Minute.CompareTo(b.Minute);
                if (byMinute != 0) return byMinute;
                int byPhase = a.Phase.CompareTo(b.Phase); // deliveries before consumption
                return byPhase != 0 ? byPhase : string.CompareOrdinal(a.Id, b.Id);
            });

            long balance = initialStock, minBalance = initialStock;
            long firstShortageMinute = -1, shortageTubes = 0;
            int i = 0;
            while (i < events.Count)
            {
                long minute = events[i].Minute;
                while (i < events.Count && events[i].Minute == minute)
                {
                    balance = checked(balance + events[i].Delta);
                    i++;
                }
                if (balance < minBalance) minBalance = balance;
                if (balance < 0 && firstShortageMinute < 0)
                {
                    firstShortageMinute = minute;
                    shortageTubes = checked(-balance);
                }
            }

            long extra = minBalance < 0 ? checked(-minBalance) : 0L;
            return (status, new Result(firstShortageMinute, shortageTubes, extra));
        }

        private static void Collect(IReadOnlyList<Move> moves, int phase, long sign,
            List<(long Minute, int Phase, long Delta, string Id)> events)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var m in moves)
            {
                if (string.IsNullOrWhiteSpace(m.Id) || !ids.Add(m.Id) || m.Minute < 0 || m.Tubes <= 0)
                    throw new ArgumentException("Expected unique IDs, nonnegative minutes and positive tube counts: " + m.Id,
                        nameof(moves));
                events.Add((m.Minute, phase, checked(sign * m.Tubes), m.Id));
            }
        }
    }
}
