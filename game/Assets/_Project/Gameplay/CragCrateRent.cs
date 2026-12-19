using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragCrateRent
    {
        public readonly struct Rental
        {
            public readonly string Id;
            public readonly long IssuedMinute;
            public readonly long? ReturnedMinute;

            public Rental(string id, long issuedMinute, long? returnedMinute = null)
            {
                Id = id;
                IssuedMinute = issuedMinute;
                ReturnedMinute = returnedMinute;
            }
        }

        public readonly struct Charge
        {
            public readonly string Id;
            public readonly long BillableMinutes;
            public readonly long Periods;
            public readonly long Grosze;

            internal Charge(string id, long minutes, long periods, long grosze)
            {
                Id = id;
                BillableMinutes = minutes;
                Periods = periods;
                Grosze = grosze;
            }
        }

        public sealed class Invoice
        {
            public IReadOnlyList<Charge> Charges { get; }
            public long TotalGrosze { get; }

            internal Invoice(List<Charge> charges, long total)
            {
                Charges = charges.AsReadOnly();
                TotalGrosze = total;
            }
        }

        // Each entry describes one issued crate. A later return cannot increase a past quote.
        // Invalid data throws ArgumentException, an unrepresentable total throws OverflowException.
        public static (CargoFit.Verdict Status, Invoice Plan) Quote(
            CargoFit.Feature? declared, IReadOnlyList<Rental> rentals, long atMinute,
            long freeMinutes, long periodMinutes, long rateGrosze, long capGrosze)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (rentals == null) throw new ArgumentNullException(nameof(rentals));
            if (atMinute < 0) throw new ArgumentOutOfRangeException(nameof(atMinute));
            if (freeMinutes < 0) throw new ArgumentOutOfRangeException(nameof(freeMinutes));
            if (periodMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(periodMinutes));
            if (rateGrosze < 0) throw new ArgumentOutOfRangeException(nameof(rateGrosze));
            if (capGrosze < 0) throw new ArgumentOutOfRangeException(nameof(capGrosze));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var charges = new List<Charge>(rentals.Count);
            long total = 0;
            foreach (var rental in rentals)
            {
                if (string.IsNullOrWhiteSpace(rental.Id) || !ids.Add(rental.Id))
                    throw new ArgumentException("Expected a unique crate ID.", nameof(rentals));
                if (rental.IssuedMinute < 0 || rental.IssuedMinute > atMinute ||
                    rental.ReturnedMinute < rental.IssuedMinute)
                    throw new ArgumentException("Invalid rental timeline.", nameof(rentals));

                long end = Math.Min(atMinute, rental.ReturnedMinute ?? atMinute);
                long minutes = Math.Max(0, end - rental.IssuedMinute - freeMinutes);
                long periods = minutes == 0 ? 0 : 1 + (minutes - 1) / periodMinutes;
                // Compare before multiplication so even extreme rates can be capped safely.
                long amount = periods > 0 && rateGrosze > capGrosze / periods
                    ? capGrosze : periods * rateGrosze;
                total = checked(total + amount);
                charges.Add(new Charge(rental.Id, minutes, periods, amount));
            }
            return (fit.Status, new Invoice(charges, total));
        }
    }
}
