using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardBudAudit
    {
        public enum Decision { Accepted, HoldSmallSample, HoldDamage }

        public readonly struct Result
        {
            public readonly int Sampled;
            public readonly int Damaged;
            public readonly Decision Decision;

            // For display only. The exact fraction is Damaged / Sampled.
            public decimal? DamagePercent => Sampled == 0 ? (decimal?)null : 100m * Damaged / Sampled;

            internal Result(int sampled, int damaged, Decision decision)
            {
                Sampled = sampled;
                Damaged = damaged;
                Decision = decision;
            }
        }

        // Each observation samples a tree. Any reported defect counts for that tree.
        // Invalid definitions/references throw; an unmet contract returns a hold.
        public static (CargoFit.Verdict Status, Result? Audit) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> batch,
            IReadOnlyList<(string TreeId, bool HasDefect)> observations,
            int minimumSample, int maxDamageBasisPoints)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            const int fullScale = 10_000;
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            if (observations == null) throw new ArgumentNullException(nameof(observations));
            if (batch.Count == 0) throw new ArgumentException("Empty batch.", nameof(batch));
            if (minimumSample < 1) throw new ArgumentOutOfRangeException(nameof(minimumSample));
            if (maxDamageBasisPoints < 0 || maxDamageBasisPoints > fullScale)
                throw new ArgumentOutOfRangeException(nameof(maxDamageBasisPoints));

            var trees = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in batch)
                if (string.IsNullOrWhiteSpace(id) || !trees.Add(id))
                    throw new ArgumentException("Missing or duplicate tree ID.", nameof(batch));

            var sampled = new HashSet<string>(StringComparer.Ordinal);
            var damaged = new HashSet<string>(StringComparer.Ordinal);
            foreach (var observation in observations)
            {
                if (!trees.Contains(observation.TreeId))
                    throw new ArgumentException("Tree outside batch.", nameof(observations));
                sampled.Add(observation.TreeId);
                if (observation.HasDefect) damaged.Add(observation.TreeId);
            }

            Decision decision = Decision.Accepted;
            if (sampled.Count < minimumSample)
                decision = Decision.HoldSmallSample;
            else if ((long)damaged.Count * fullScale > (long)sampled.Count * maxDamageBasisPoints)
                decision = Decision.HoldDamage;

            return (fit.Status, new Result(sampled.Count, damaged.Count, decision));
        }
    }
}
