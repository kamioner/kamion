using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelLotChoice
    {
        public readonly struct Reel
        {
            public readonly string Id;
            public readonly string CableType;
            public readonly int LengthM;

            public Reel(string id, string cableType, int lengthM)
            {
                Id = id;
                CableType = cableType;
                LengthM = lengthM;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoMatch, Selected }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly string ReelId;
            public readonly int? SurplusM;

            internal Result(CargoFit.Verdict fit, Outcome status, string reelId = null, int? surplusM = null)
            {
                Fit = fit;
                Status = status;
                ReelId = reelId;
                SurplusM = surplusM;
            }
        }

        public static Result Choose(CargoFit.Feature? declared, string cableType, int requiredM,
            IReadOnlyList<Reel> reels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (string.IsNullOrWhiteSpace(cableType) || requiredM <= 0 || reels == null)
                return new Result(fit, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Reel best = default;
            foreach (var reel in reels)
            {
                // Validate the entire inventory, even after an exact match.
                if (string.IsNullOrWhiteSpace(reel.Id) || string.IsNullOrWhiteSpace(reel.CableType) ||
                    reel.LengthM <= 0 || !ids.Add(reel.Id))
                    return new Result(fit, Outcome.InvalidData);

                if (reel.CableType != cableType || reel.LengthM < requiredM)
                    continue;

                if (best.Id == null || reel.LengthM < best.LengthM ||
                    (reel.LengthM == best.LengthM && string.CompareOrdinal(reel.Id, best.Id) < 0))
                    best = reel;
            }

            return best.Id == null
                ? new Result(fit, Outcome.NoMatch)
                : new Result(fit, Outcome.Selected, best.Id, checked(best.LengthM - requiredM));
        }
    }
}
