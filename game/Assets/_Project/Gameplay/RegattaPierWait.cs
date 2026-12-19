using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaPierWait
    {
        public readonly struct Block
        {
            public readonly string Id;
            public readonly long From, To;
            public readonly bool Confirmed;

            public Block(string id, long from, long to, bool confirmed)
            {
                Id = id;
                From = from;
                To = to;
                Confirmed = confirmed;
            }
        }

        // Invalid data throws ArgumentException. Only a compatible truck gets a bill.
        public static (CargoFit.Verdict Status,
            (long BlockedMinutes, long BillableMinutes, long Units, long AmountGrosze)? Bill)
            Calculate(CargoFit.Feature? declared, long arrival, long departure,
                IReadOnlyList<Block> blocks, long freeMinutes, long unitMinutes,
                long rateGrosze, long capGrosze)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (arrival < 0 || departure <= arrival)
                throw new ArgumentException("Expected a non-empty stay in simulation minutes.");
            if (blocks == null) throw new ArgumentNullException(nameof(blocks));
            if (freeMinutes < 0 || unitMinutes <= 0 || rateGrosze < 0 || capGrosze < 0)
                throw new ArgumentException("Invalid waiting tariff.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var active = new List<Block>();
            foreach (var block in blocks)
            {
                if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id) ||
                    block.From < 0 || block.To <= block.From)
                    throw new ArgumentException("Invalid block or duplicate ID.", nameof(blocks));
                if (block.Confirmed && block.From < departure && block.To > arrival)
                    active.Add(block);
            }

            active.Sort((a, b) =>
            {
                int order = a.From.CompareTo(b.From);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Only the uncovered suffix counts. Its total cannot exceed the stay.
            long blocked = 0, cursor = arrival;
            foreach (var block in active)
            {
                long end = Math.Min(block.To, departure);
                if (end <= cursor) continue;
                blocked += end - Math.Max(cursor, block.From);
                cursor = end;
            }

            long billable = Math.Max(0, blocked - freeMinutes);
            long units = billable == 0 ? 0 : 1 + (billable - 1) / unitMinutes;
            // Apply the cap before a potentially overflowing multiplication.
            long amount = units > 0 && rateGrosze > capGrosze / units
                ? capGrosze : units * rateGrosze;
            return (status, (blocked, billable, units, amount));
        }
    }
}
