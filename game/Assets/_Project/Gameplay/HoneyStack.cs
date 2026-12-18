namespace Game.Gameplay
{
    public static class HoneyStack
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSpace, Fits }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly int Layers;
            public readonly long Cartons;

            internal Result(Status state, int layers = 0, long cartons = 0)
            {
                State = state;
                Layers = layers;
                Cartons = cartons;
            }
        }

        // One SKU and one packing definition per call.
        public static Result Calculate(CargoFit.Feature? declared, string skuId, int limitMm,
            int carrierMm, int cartonMm, int separatorMm, int cartonsPerLayer)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (string.IsNullOrWhiteSpace(skuId) || limitMm <= 0 || carrierMm < 0 ||
                cartonMm <= 0 || separatorMm < 0 || cartonsPerLayer <= 0)
                return new Result(Status.InvalidData);

            // Only subsequent layers need a separator. Widen before adding heights.
            long remaining = (long)limitMm - carrierMm - cartonMm;
            if (remaining < 0)
                return new Result(Status.NoSpace);

            int layers = checked((int)(1 + remaining / ((long)cartonMm + separatorMm)));
            return new Result(Status.Fits, layers, checked((long)layers * cartonsPerLayer));
        }
    }
}
