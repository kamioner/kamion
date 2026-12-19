using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletMagnet
    {
        // MassG includes MetalG, both before and after separation.
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly long MetalG;

            public Batch(string id, long massG, long metalG)
            {
                Id = id;
                MassG = massG;
                MetalG = metalG;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Batch> Cleaned { get; }
            public long InputG { get; }
            public long RecoveredG { get; }
            public long OutputG => InputG - RecoveredG;
            public long RemainingMetalG { get; }
            public long UnusedCapacityG { get; }

            internal Result(Batch[] cleaned, long input, long recovered, long remaining, long unused)
            {
                Cleaned = Array.AsReadOnly(cleaned);
                InputG = input;
                RecoveredG = recovered;
                RemainingMetalG = remaining;
                UnusedCapacityG = unused;
            }
        }

        // Input order is route order. A full separator lets subsequent metal pass.
        public static (CargoFit.Verdict Status, Result Trip) Simulate(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, long capacityG)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (capacityG < 0) throw new ArgumentOutOfRangeException(nameof(capacityG));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var cleaned = new Batch[batches.Count];
            long input = 0, remaining = 0, unused = capacityG;
            for (int i = 0; i < cleaned.Length; i++)
            {
                Batch batch = batches[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id))
                    throw new ArgumentException($"Missing or duplicate batch ID at index {i}.", nameof(batches));
                if (batch.MassG <= 0 || batch.MetalG < 0 || batch.MetalG > batch.MassG)
                    throw new ArgumentOutOfRangeException(nameof(batches), $"Invalid mass at index {i}.");

                input = checked(input + batch.MassG);
                long captured = Math.Min(unused, batch.MetalG);
                unused -= captured;
                cleaned[i] = new Batch(batch.Id, batch.MassG - captured, batch.MetalG - captured);
                remaining = checked(remaining + cleaned[i].MetalG);
            }

            return (status, new Result(cleaned, input, capacityG - unused, remaining, unused));
        }
    }
}
