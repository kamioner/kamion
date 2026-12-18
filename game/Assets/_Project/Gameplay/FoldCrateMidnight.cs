using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class FoldCrateMidnight
    {
        public enum Outcome { CargoRejected, InvalidData, InsufficientStock, Closed }

        public readonly struct Stock
        {
            public readonly string Location, Type;
            public readonly long Count;

            public Stock(string location, string type, long count)
            {
                Location = location;
                Type = type;
                Count = count;
            }
        }

        public readonly struct Transfer
        {
            public readonly string Id, From, To, Type;
            public readonly long Minute, Count;

            public Transfer(string id, long minute, string from, string to, string type, long count)
            {
                Id = id;
                Minute = minute;
                From = from;
                To = to;
                Type = type;
                Count = count;
            }
        }

        private const int Day = 24 * 60;

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && !id.Any(char.IsControl);

        // Opening rows define known locations and types. Missing combinations start at zero.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Stock> Closing) Close(
            CargoFit.Feature? declared, long midnightMinute,
            IReadOnlyList<Stock> opening, IReadOnlyList<Transfer> journal)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoRejected, null);

            if (opening == null || opening.Count == 0 || journal == null ||
                midnightMinute < 0 || midnightMinute % Day != 0 || midnightMinute > long.MaxValue - Day)
                return (fit, Outcome.InvalidData, null);

            var balances = new Dictionary<(string Location, string Type), long>();
            var locations = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var row in opening)
            {
                totals.TryGetValue(row.Type ?? string.Empty, out long total);
                if (!ValidId(row.Location) || !ValidId(row.Type) || row.Count < 0 ||
                    row.Count > long.MaxValue - total ||
                    !balances.TryAdd((row.Location, row.Type), row.Count))
                    return (fit, Outcome.InvalidData, null);

                locations.Add(row.Location);
                totals[row.Type] = total + row.Count;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var today = new List<Transfer>();
            foreach (var move in journal)
            {
                if (!ValidId(move.Id) || !ids.Add(move.Id) || move.Minute < 0 || move.Count <= 0 ||
                    move.From == move.To || !locations.Contains(move.From) || !locations.Contains(move.To) ||
                    move.Type == null || !totals.ContainsKey(move.Type))
                    return (fit, Outcome.InvalidData, null);

                if (move.Minute >= midnightMinute && move.Minute < midnightMinute + Day)
                    today.Add(move);
            }

            // Stable ordering retains the journal sequence within each minute.
            foreach (var move in today.OrderBy(m => m.Minute))
            {
                var source = (move.From, move.Type);
                var target = (move.To, move.Type);
                balances.TryGetValue(source, out long available);
                if (available < move.Count)
                    return (fit, Outcome.InsufficientStock, null);

                balances.TryGetValue(target, out long received);
                // Only these two balances change. Their sum fits in the validated type total.
                long pairTotal = checked(available + received);
                balances[source] = available - move.Count;
                balances[target] = pairTotal - balances[source];
            }

            var closing = balances.OrderBy(b => b.Key.Location, StringComparer.Ordinal)
                .ThenBy(b => b.Key.Type, StringComparer.Ordinal)
                .Select(b => new Stock(b.Key.Location, b.Key.Type, b.Value)).ToArray();
            return (fit, Outcome.Closed, Array.AsReadOnly(closing));
        }
    }
}
