using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>One rental per rack. Minute zero is simulation midnight.</summary>
    public static class GlazingRackRent
    {
        private const int Day = 24 * 60;

        public enum Status { InvalidInput, NoRentals, Success, Overflow }

        public readonly struct Rental
        {
            public readonly string RackId;
            public readonly long StartMinute, ReturnMinute, FreeMinutes;
            public readonly long GroszePerMinute, DailyCapGrosze;

            public Rental(string rackId, long startMinute, long returnMinute, long freeMinutes,
                long groszePerMinute, long dailyCapGrosze)
            {
                RackId = rackId;
                StartMinute = startMinute;
                ReturnMinute = returnMinute;
                FreeMinutes = freeMinutes;
                GroszePerMinute = groszePerMinute;
                DailyCapGrosze = dailyCapGrosze;
            }

            internal long Charge(long minutes)
            {
                // Apply the cap before a potentially overflowing multiplication.
                return minutes == 0 || GroszePerMinute <= DailyCapGrosze / minutes
                    ? minutes * GroszePerMinute : DailyCapGrosze;
            }
        }

        public readonly struct Bill
        {
            public readonly string RackId;
            public readonly long PaidMinutes, PaidDays, TotalGrosze;

            internal Bill(Rental rental)
            {
                RackId = rental.RackId;
                PaidMinutes = Math.Max(0, rental.ReturnMinute - rental.StartMinute - rental.FreeMinutes);
                long start = rental.ReturnMinute - PaidMinutes;
                long first = Math.Min(PaidMinutes, Day - start % Day);
                long remaining = PaidMinutes - first;
                long fullDays = remaining / Day;
                long tail = remaining % Day;
                PaidDays = (first > 0 ? 1 : 0) + fullDays + (tail > 0 ? 1 : 0);
                TotalGrosze = checked(rental.Charge(first) + fullDays * rental.Charge(Day)
                    + rental.Charge(tail));
            }
        }

        /// <summary>Bills follow input order. A fully free rental succeeds with zero cost.</summary>
        public static Status Calculate(IReadOnlyList<Rental> rentals, out Bill[] bills, out long totalGrosze)
        {
            bills = Array.Empty<Bill>();
            totalGrosze = 0;
            if (rentals == null) return Status.InvalidInput;
            if (rentals.Count == 0) return Status.NoRentals;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in rentals)
            {
                if (string.IsNullOrWhiteSpace(r.RackId) || !ids.Add(r.RackId)
                    || r.StartMinute < 0 || r.ReturnMinute < r.StartMinute || r.FreeMinutes < 0
                    || r.GroszePerMinute < 0 || r.DailyCapGrosze < 0)
                    return Status.InvalidInput;
            }

            var result = new Bill[rentals.Count];
            long sum = 0;
            try
            {
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = new Bill(rentals[i]);
                    sum = checked(sum + result[i].TotalGrosze);
                }
            }
            catch (OverflowException)
            {
                return Status.Overflow;
            }

            bills = result;
            totalGrosze = sum;
            return Status.Success;
        }
    }
}
