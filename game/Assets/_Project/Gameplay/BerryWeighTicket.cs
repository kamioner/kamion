using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryWeighTicket
    {
        public enum Status { InvalidData, Infeasible, WithinTolerance, OutsideTolerance }

        public readonly struct Ticket
        {
            public readonly long TareGrams;
            public readonly long NetGrams;
            public readonly long DeclaredGrams;
            public long DifferenceGrams => NetGrams - DeclaredGrams;

            internal Ticket(long tare, long net, long declared)
            {
                TareGrams = tare;
                NetGrams = net;
                DeclaredGrams = declared;
            }
        }

        // Repeated returns of the same type are separate events. Only definitions must be unique.
        public static (CargoFit.Verdict Fit, Status? Assessment, Ticket? Value) Check(
            CargoFit.Feature? declared, long beforeGrams, long afterGrams,
            IReadOnlyList<(string TypeId, long UnitGrams)> tares,
            IReadOnlyList<(string TypeId, long Count)> returns,
            IReadOnlyList<(string Id, long Grams)> declarations, long toleranceGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (beforeGrams <= 0 || afterGrams <= 0 || toleranceGrams < 0 ||
                tares == null || returns == null || declarations == null || declarations.Count == 0)
                return (fit.Status, Status.InvalidData, null);

            var units = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var type in tares)
            {
                if (string.IsNullOrWhiteSpace(type.TypeId) || type.UnitGrams <= 0 ||
                    units.ContainsKey(type.TypeId))
                    return (fit.Status, Status.InvalidData, null);
                units.Add(type.TypeId, type.UnitGrams);
            }

            long tare = 0;
            long total = 0;
            try
            {
                foreach (var item in returns)
                {
                    if (string.IsNullOrWhiteSpace(item.TypeId) || item.Count <= 0 ||
                        !units.TryGetValue(item.TypeId, out long unit))
                        return (fit.Status, Status.InvalidData, null);
                    tare = checked(tare + unit * item.Count);
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var lot in declarations)
                {
                    if (string.IsNullOrWhiteSpace(lot.Id) || lot.Grams <= 0 || !ids.Add(lot.Id))
                        return (fit.Status, Status.InvalidData, null);
                    total = checked(total + lot.Grams);
                }
            }
            catch (OverflowException)
            {
                return (fit.Status, Status.InvalidData, null);
            }

            long unloaded = beforeGrams - afterGrams;
            if (unloaded < tare)
                return (fit.Status, Status.Infeasible, null);

            // Both operands of the signed difference are nonnegative, so Abs cannot hit MinValue.
            var ticket = new Ticket(tare, unloaded - tare, total);
            var assessment = Math.Abs(ticket.DifferenceGrams) <= toleranceGrams
                ? Status.WithinTolerance : Status.OutsideTolerance;
            return (fit.Status, assessment, ticket);
        }
    }
}
