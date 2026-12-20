using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelGrossLoad
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long PalletTareGrams;
            public readonly long ReelTareGrams;
            public readonly long RemainingMeters;
            public readonly long GramsPerMeter;

            public Pallet(string id, long palletTareGrams, long reelTareGrams,
                long remainingMeters, long gramsPerMeter)
            {
                Id = id;
                PalletTareGrams = palletTareGrams;
                ReelTareGrams = reelTareGrams;
                RemainingMeters = remainingMeters;
                GramsPerMeter = gramsPerMeter;
            }
        }

        public enum Outcome { Unknown, Incompatible, InvalidData, Fits, OverCapacity }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly long? TotalGrams;
            // Zero-based in loading order. Null unless the load exceeds capacity.
            public readonly int? FirstOverloadIndex;

            internal Result(Outcome status, long? totalGrams = null, int? firstOverloadIndex = null)
            {
                Status = status;
                TotalGrams = totalGrams;
                FirstOverloadIndex = firstOverloadIndex;
            }
        }

        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Pallet> pallets, long capacityGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Outcome.Incompatible);
            if (pallets == null || capacityGrams < 0) return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            int? first = null;
            for (int i = 0; i < pallets.Count; i++)
            {
                var pallet = pallets[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                    pallet.PalletTareGrams <= 0 || pallet.ReelTareGrams <= 0 ||
                    pallet.RemainingMeters < 0 || pallet.GramsPerMeter <= 0)
                    return new Result(Outcome.InvalidData);

                try
                {
                    total = checked(total + pallet.PalletTareGrams + pallet.ReelTareGrams
                        + pallet.RemainingMeters * pallet.GramsPerMeter);
                }
                catch (OverflowException)
                {
                    return new Result(Outcome.InvalidData);
                }

                if (!first.HasValue && total > capacityGrams) first = i;
            }

            return new Result(first.HasValue ? Outcome.OverCapacity : Outcome.Fits, total, first);
        }
    }
}
