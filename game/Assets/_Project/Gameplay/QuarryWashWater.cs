using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryWashWater
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Impossible, Success }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long DrawLiters;
            public readonly long ReturnLiters;

            public Batch(string id, long drawLiters, long returnLiters)
            {
                Id = id;
                DrawLiters = drawLiters;
                ReturnLiters = returnLiters;
            }
        }

        // Batches run in the supplied order. Only Success has a top-up amount.
        public static (Status Status, long? TopUpLiters) Calculate(
            CargoFit.Feature? declared, long initialLiters, long capacityLiters,
            IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (initialLiters < 0 || initialLiters > capacityLiters || batches == null)
                return (Status.InvalidInput, null);

            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.ReturnLiters < 0 ||
                    batch.DrawLiters < batch.ReturnLiters)
                    return (Status.InvalidInput, null);
            }

            // Losses never decrease. Bound them by capacity before adding the draw,
            // so even a series requiring more than long.MaxValue cannot overflow.
            long lost = 0;
            long required = 0;
            foreach (var batch in batches)
            {
                if (batch.DrawLiters > capacityLiters - lost)
                    return (Status.Impossible, null);

                required = Math.Max(required, lost + batch.DrawLiters);
                lost += batch.DrawLiters - batch.ReturnLiters;
            }

            return (Status.Success, Math.Max(0L, required - initialLiters));
        }
    }
}
