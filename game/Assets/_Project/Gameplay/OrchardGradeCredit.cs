using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardGradeCredit
    {
        public enum Issue { None, InvalidData, MissingPrice, CountMismatch, Overflow }

        public sealed class Settlement
        {
            public int Accepted { get; }
            public int Rejected { get; }
            public long AcceptedContractGr { get; }
            public long GradeCreditGr { get; }
            public long PayableGr => AcceptedContractGr - GradeCreditGr;
            public long RejectedContractGr { get; }

            internal Settlement(int accepted, int rejected, long acceptedGr, long creditGr, long rejectedGr)
            {
                Accepted = accepted;
                Rejected = rejected;
                AcceptedContractGr = acceptedGr;
                GradeCreditGr = creditGr;
                RejectedContractGr = rejectedGr;
            }
        }

        // A null rate denotes a known grade awaiting a price. Repeated receipts are additive.
        public static (CargoFit.Verdict Fit, Issue Error, Settlement Result) Calculate(
            CargoFit.Feature? declared, int shipped, long contractUnitGr,
            IReadOnlyList<(string GradeId, long? UnitGr)> prices,
            IReadOnlyList<(string GradeId, int Units)> receipts, int rejected)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Issue.None, null);

            if (shipped <= 0 || contractUnitGr < 0 || rejected < 0 || prices == null || receipts == null)
                return (fit, Issue.InvalidData, null);

            var rates = new Dictionary<string, long?>(StringComparer.Ordinal);
            foreach (var price in prices)
            {
                if (string.IsNullOrWhiteSpace(price.GradeId) || price.UnitGr < 0 ||
                    !rates.TryAdd(price.GradeId, price.UnitGr))
                    return (fit, Issue.InvalidData, null);
            }

            long accounted = rejected;
            bool missingPrice = false;
            foreach (var receipt in receipts)
            {
                if (receipt.Units <= 0 || receipt.GradeId == null ||
                    !rates.TryGetValue(receipt.GradeId, out var rate))
                    return (fit, Issue.InvalidData, null);
                accounted += receipt.Units;
                missingPrice |= !rate.HasValue;
            }

            if (accounted != shipped) return (fit, Issue.CountMismatch, null);
            if (missingPrice) return (fit, Issue.MissingPrice, null);
            if (contractUnitGr > long.MaxValue / shipped) return (fit, Issue.Overflow, null);

            // Each reduction is bounded by the contract price, so the shipment bounds the sum.
            int accepted = shipped - rejected;
            long creditGr = 0;
            foreach (var receipt in receipts)
            {
                long rate = rates[receipt.GradeId].Value;
                if (rate < contractUnitGr)
                    creditGr += (contractUnitGr - rate) * receipt.Units;
            }

            return (fit, Issue.None, new Settlement(accepted, rejected,
                accepted * contractUnitGr, creditGr, rejected * contractUnitGr));
        }
    }
}
