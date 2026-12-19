using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerDeposit
    {
        public enum Condition { Returned, Damaged, Missing }
        public enum Status { CargoRejected, InvalidData, MissingTariff, Settled }

        public readonly struct Settlement
        {
            public readonly long LossGr, DeductedGr, RefundGr, UncoveredGr;

            internal Settlement(long depositGr, long lossGr)
            {
                LossGr = lossGr;
                DeductedGr = Math.Min(depositGr, lossGr);
                RefundGr = depositGr - DeductedGr;
                UncoveredGr = lossGr - DeductedGr;
            }
        }

        // One row per physical item. Null means no rate, zero is an explicit waiver.
        public static (CargoFit.Verdict Fit, Status State, Settlement? Result) Settle(
            CargoFit.Feature? declared, string teamId, long depositGr,
            IReadOnlyList<(string Id, string TypeId, Condition State)> items,
            IReadOnlyList<(string TypeId, long? DamageGr, long? MissingGr)> tariffs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoRejected, null);

            if (!ValidId(teamId) || depositGr < 0 || items == null || tariffs == null)
                return (fit, Status.InvalidData, null);

            var rates = new Dictionary<string, (long? Damage, long? Missing)>(StringComparer.Ordinal);
            foreach (var tariff in tariffs)
            {
                if (!ValidId(tariff.TypeId) || tariff.DamageGr < 0 || tariff.MissingGr < 0 ||
                    rates.ContainsKey(tariff.TypeId))
                    return (fit, Status.InvalidData, null);
                rates.Add(tariff.TypeId, (tariff.DamageGr, tariff.MissingGr));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long loss = 0;
            bool missingRate = false;
            foreach (var item in items)
            {
                if (!ValidId(item.Id) || !ValidId(item.TypeId) || !seen.Add(item.Id))
                    return (fit, Status.InvalidData, null);
                if (item.State == Condition.Returned) continue;
                if (item.State != Condition.Damaged && item.State != Condition.Missing)
                    return (fit, Status.InvalidData, null);

                rates.TryGetValue(item.TypeId, out var rate);
                long? charge = item.State == Condition.Damaged ? rate.Damage : rate.Missing;
                if (!charge.HasValue)
                {
                    missingRate = true;
                    continue; // Still validate later items before reporting infeasibility.
                }
                if (charge.Value > long.MaxValue - loss)
                    return (fit, Status.InvalidData, null);
                loss += charge.Value;
            }

            if (missingRate) return (fit, Status.MissingTariff, null);
            return (fit, Status.Settled, new Settlement(depositGr, loss));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
