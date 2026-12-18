using System;

namespace Game.Gameplay
{
    public static class OrchardPressJuice
    {
        public enum Status { Unknown, Incompatible, InvalidData, Success }

        public readonly struct Package
        {
            public readonly string Id;
            public readonly long CapacityMl;
            public readonly long Available;

            public Package(string id, long capacityMl, long available)
            {
                Id = id;
                CapacityMl = capacityMl;
                Available = available;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long TotalMl;
            public readonly long Filled;
            public readonly long Missing;
            public readonly long TailMl;

            internal Result(Status state, long totalMl = 0, long filled = 0, long missing = 0, long tailMl = 0)
            {
                State = state;
                TotalMl = totalMl;
                Filled = filled;
                Missing = missing;
                TailMl = tailMl;
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, long fruitKg, long yieldMlPerKg, Package package)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Incompatible);

            if (string.IsNullOrWhiteSpace(package.Id) || package.CapacityMl <= 0 || package.Available < 0 ||
                fruitKg <= 0 || yieldMlPerKg <= 0 || fruitKg > long.MaxValue / yieldMlPerKg)
                return new Result(Status.InvalidData);

            long totalMl = fruitKg * yieldMlPerKg;
            long full = Math.DivRem(totalMl, package.CapacityMl, out long tailMl);
            long filled = Math.Min(full, package.Available);
            return new Result(Status.Success, totalMl, filled, full - filled, tailMl);
        }
    }
}
