using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class PotatoSupplierShare
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoBasis, Allocated }

        // One total per supplier for the course.
        public readonly struct Supplier
        {
            public readonly string Id;
            public readonly long AcceptedKg;

            public Supplier(string id, long acceptedKg)
            {
                Id = id;
                AcceptedKg = acceptedKg;
            }
        }

        public readonly struct Payment
        {
            public readonly string Id;
            public readonly long Grosze;

            internal Payment(string id, long grosze)
            {
                Id = id;
                Grosze = grosze;
            }
        }

        public static (Status Status, IReadOnlyList<Payment> Payments) Allocate(
            CargoFit.Feature? declared, long grosze, IReadOnlyList<Supplier> suppliers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, Array.Empty<Payment>());
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Incompatible, Array.Empty<Payment>());
            if (grosze < 0 || suppliers == null)
                return (Status.InvalidData, Array.Empty<Payment>());

            var ids = new HashSet<string>(StringComparer.Ordinal);
            BigInteger totalKg = 0;
            foreach (var supplier in suppliers)
            {
                if (string.IsNullOrWhiteSpace(supplier.Id) || !ids.Add(supplier.Id) ||
                    supplier.AcceptedKg < 0)
                    return (Status.InvalidData, Array.Empty<Payment>());
                totalKg += supplier.AcceptedKg;
            }
            if (totalKg.IsZero)
                return (Status.NoBasis, Array.Empty<Payment>());

            // Both the total mass and the numerator can exceed Int64.
            var payments = new Payment[suppliers.Count];
            var ranking = new (BigInteger Remainder, int Index)[suppliers.Count];
            long remaining = grosze;
            for (int i = 0; i < suppliers.Count; i++)
            {
                var supplier = suppliers[i];
                long whole = (long)BigInteger.DivRem((BigInteger)grosze * supplier.AcceptedKg,
                    totalKg, out var remainder);
                payments[i] = new Payment(supplier.Id, whole);
                remaining -= whole;
                ranking[i] = (remainder, i);
            }

            Array.Sort(ranking, (a, b) =>
            {
                int order = b.Remainder.CompareTo(a.Remainder);
                return order != 0 ? order : string.CompareOrdinal(payments[a.Index].Id, payments[b.Index].Id);
            });
            // Sum of fractional parts is integral and strictly below the supplier count.
            for (int i = 0; i < remaining; i++)
            {
                int index = ranking[i].Index;
                var payment = payments[index];
                payments[index] = new Payment(payment.Id, checked(payment.Grosze + 1));
            }
            Array.Sort(payments, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (Status.Allocated, payments);
        }
    }
}
