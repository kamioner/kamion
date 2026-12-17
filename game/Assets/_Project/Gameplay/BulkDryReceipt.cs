using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkDryReceipt
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Overflow, Accepted }

        public readonly struct Batch
        {
            public readonly long MassKg;
            public readonly int MoistureBasisPoints;

            public Batch(long massKg, int moistureBasisPoints)
            {
                MassKg = massKg;
                MoistureBasisPoints = moistureBasisPoints;
            }
        }

        // A negative difference means a shortfall. Only accepted receipts have measurements.
        public static (Status Status, long? DryGrams, long? DifferenceGrams) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, long targetGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null);
            if (batches == null || batches.Count == 0 || targetGrams < 0)
                return (Status.InvalidInput, null, null);

            // One kg times one basis point is exactly one tenth of a gram.
            decimal tenths = 0;
            for (int i = 0; i < batches.Count; i++)
            {
                Batch batch = batches[i];
                int moisture = batch.MoistureBasisPoints;
                if (batch.MassKg <= 0 || moisture < 0 || moisture > 10000)
                    return (Status.InvalidInput, null, null);

                tenths += (decimal)batch.MassKg * (10000 - moisture);
                if (tenths >= ((decimal)long.MaxValue + 1) * 10)
                    return (Status.Overflow, null, null);
            }

            long grams = (long)(tenths / 10);
            return (Status.Accepted, grams, grams - targetGrams);
        }
    }
}
