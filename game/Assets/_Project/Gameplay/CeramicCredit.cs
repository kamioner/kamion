using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Quote only. All amounts are integer grosze (PLN).
    public static class CeramicCredit
    {
        public readonly struct Line
        {
            public readonly string Id;
            public readonly long UnitGrosze;
            public readonly long DiscountGrosze;
            public readonly IReadOnlyList<string> CartonIds;

            public Line(string id, long unitGrosze, long discountGrosze, IReadOnlyList<string> cartonIds)
            {
                Id = id;
                UnitGrosze = unitGrosze;
                DiscountGrosze = discountGrosze;
                CartonIds = cartonIds;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoMatch, Quoted }

        // Repeated approvals identify the same carton. Never quote a partial match.
        public static (Status State, long? CreditGrosze) Quote(
            CargoFit.Feature? declared, IReadOnlyList<Line> invoice, IReadOnlyList<string> approvedIds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (invoice == null || invoice.Count == 0 || approvedIds == null)
                return (Status.InvalidData, null);

            var pending = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in approvedIds)
            {
                if (string.IsNullOrWhiteSpace(id)) return (Status.InvalidData, null);
                pending.Add(id);
            }

            var lines = new HashSet<string>(StringComparer.Ordinal);
            var cartons = new HashSet<string>(StringComparer.Ordinal);
            long credit = 0;
            long invoiceTotal = 0;
            try
            {
                foreach (var line in invoice)
                {
                    if (string.IsNullOrWhiteSpace(line.Id) || !lines.Add(line.Id) ||
                        line.UnitGrosze < 0 || line.DiscountGrosze < 0 ||
                        line.CartonIds == null || line.CartonIds.Count == 0)
                        return (Status.InvalidData, null);

                    var ids = new string[line.CartonIds.Count];
                    for (int i = 0; i < ids.Length; i++)
                    {
                        string id = line.CartonIds[i];
                        if (string.IsNullOrWhiteSpace(id) || !cartons.Add(id))
                            return (Status.InvalidData, null);
                        ids[i] = id;
                    }

                    // Split before multiplying so a representable net total always fits.
                    long unit = line.UnitGrosze - line.DiscountGrosze / ids.Length;
                    long extra = line.DiscountGrosze % ids.Length;
                    if (unit < 0 || (unit == 0 && extra != 0)) return (Status.InvalidData, null);

                    Array.Sort(ids, StringComparer.Ordinal);
                    for (int i = 0; i < ids.Length; i++)
                    {
                        long price = unit - (i < extra ? 1 : 0);
                        invoiceTotal = checked(invoiceTotal + price);
                        if (pending.Remove(ids[i])) credit = checked(credit + price);
                    }
                }
            }
            catch (OverflowException)
            {
                return (Status.InvalidData, null);
            }

            if (pending.Count != 0) return (Status.NoMatch, null);
            return (Status.Quoted, credit);
        }
    }
}
