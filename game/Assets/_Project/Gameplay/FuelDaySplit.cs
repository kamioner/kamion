using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Fuel purchases for one company, indexed from simulation day zero.</summary>
    public static class FuelDaySplit
    {
        const long SecondsPerDay = 24 * 60 * 60;

        public readonly struct DayTotal
        {
            public long Day { get; }
            public decimal Litres { get; }
            public decimal Cost { get; }

            internal DayTotal(long day, decimal litres, decimal cost)
            {
                Day = day;
                Litres = litres;
                Cost = cost;
            }
        }

        /// <summary>Returns occupied days in chronological order. First receipt per ID wins.</summary>
        public static IReadOnlyList<DayTotal> Calculate(IEnumerable<FuelLedger.Receipt> receipts)
        {
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var seen = new HashSet<Guid>();
            var totals = new SortedDictionary<long, DayTotal>();
            foreach (var receipt in receipts)
            {
                if (!seen.Add(receipt.ReceiptId)) continue;

                long day = receipt.SimulationSeconds / SecondsPerDay;
                totals.TryGetValue(day, out var previous);
                totals[day] = new DayTotal(day, previous.Litres + receipt.Litres,
                    previous.Cost + receipt.Cost);
            }
            return new List<DayTotal>(totals.Values).AsReadOnly();
        }
    }
}
