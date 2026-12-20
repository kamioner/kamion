namespace Game.Gameplay
{
    public static class PotatoWashLine
    {
        public enum Status { Unknown, Incompatible, InvalidData, InsufficientWater, Complete }

        public readonly struct Result
        {
            public Status State { get; }
            // Planned batches for the entire shipment, regardless of available water.
            public long FullBatches { get; }
            public long PartialBatchKg { get; }
            public long RequiredLitres { get; }
            public long UnwashedKg { get; }

            internal Result(Status state, long full = 0, long partialKg = 0,
                long requiredLitres = 0, long unwashedKg = 0)
            {
                State = state;
                FullBatches = full;
                PartialBatchKg = partialKg;
                RequiredLitres = requiredLitres;
                UnwashedKg = unwashedKg;
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, long massKg,
            long capacityKg, long litresPerCycle, long availableLitres)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (massKg < 0 || capacityKg <= 0 || litresPerCycle <= 0 || availableLitres < 0)
                return new Result(Status.InvalidData);

            long full = massKg / capacityKg;
            long partialKg = massKg % capacityKg;
            long cycles = full + (partialKg == 0 ? 0 : 1);
            if (cycles > long.MaxValue / litresPerCycle) return new Result(Status.InvalidData);

            long required = cycles * litresPerCycle;
            if (availableLitres >= required)
                return new Result(Status.Complete, full, partialKg, required);

            // With a shortage only full batches can run, so the product cannot exceed massKg.
            long washedKg = (availableLitres / litresPerCycle) * capacityKg;
            return new Result(Status.InsufficientWater, full, partialKg, required, massKg - washedKg);
        }
    }
}
