using System;

namespace Game.Gameplay
{
    public static class QuarryVolume
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }
        public enum Limit { None, Volume, Payload, Tie }

        public readonly struct Result
        {
            public readonly Status Outcome;
            public readonly int LoadKg;
            public readonly Limit BindingLimit;

            internal Result(Status outcome, int loadKg = 0, Limit bindingLimit = Limit.None)
            {
                Outcome = outcome;
                LoadKg = loadKg;
                BindingLimit = bindingLimit;
            }
        }

        public static Result Calculate(int capacityLitres, int densityKgPerM3, int payloadKg,
            CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);

            if (capacityLitres <= 0 || densityKgPerM3 <= 0 || payloadKg <= 0)
                return new Result(Status.InvalidInput);

            // Two positive Int32 factors fit in Int64. Compare limits in whole kg.
            long volumeKg = (long)capacityLitres * densityKgPerM3 / 1000;
            if (volumeKg == 0)
                return new Result(Status.NoSolution);

            Limit limit = volumeKg == payloadKg ? Limit.Tie
                : volumeKg < payloadKg ? Limit.Volume : Limit.Payload;
            return new Result(Status.Success, (int)Math.Min(volumeKg, payloadKg), limit);
        }
    }
}
