using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoBinTare
    {
        public enum Status { Unknown, Incompatible, InvalidData, UnknownTare, GrossBelowTare, Calculated }

        public readonly struct Definition
        {
            public readonly string Id;
            public readonly long? TareKg;

            public Definition(string id, long? tareKg)
            {
                Id = id;
                TareKg = tareKg;
            }
        }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Count;

            public Batch(string id, long count)
            {
                Id = id;
                Count = count;
            }
        }

        // Only Calculated supplies a net mass. MissingId identifies the first unknown type.
        public static (Status State, long? TareKg, long? NetKg, string MissingId) Calculate(
            CargoFit.Feature? declared, long grossKg,
            IReadOnlyList<Definition> definitions, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null, null);

            if (grossKg < 0 || definitions == null || batches == null)
                return (Status.InvalidData, null, null, null);

            var tares = new Dictionary<string, long?>(StringComparer.Ordinal);
            foreach (var type in definitions)
            {
                if (string.IsNullOrWhiteSpace(type.Id) || type.TareKg < 0 ||
                    !tares.TryAdd(type.Id, type.TareKg))
                    return (Status.InvalidData, null, null, null);
            }

            string missing = null;
            long total = 0;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Count < 0)
                    return (Status.InvalidData, null, null, null);
                if (batch.Count == 0) continue;

                if (!tares.TryGetValue(batch.Id, out var kg) || !kg.HasValue)
                {
                    if (missing == null || string.CompareOrdinal(batch.Id, missing) < 0)
                        missing = batch.Id;
                    continue;
                }

                if (kg.Value > (long.MaxValue - total) / batch.Count)
                    return (Status.InvalidData, null, null, null);
                total += kg.Value * batch.Count;
            }

            if (missing != null) return (Status.UnknownTare, null, null, missing);
            if (grossKg < total) return (Status.GrossBelowTare, total, null, null);
            return (Status.Calculated, total, grossKg - total, null);
        }
    }
}
