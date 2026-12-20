using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenPalletBuild
    {
        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Success }

        public readonly struct Package
        {
            public readonly string Id;
            public readonly int MassG, HeightMm;

            public Package(string id, int massG, int heightMm)
            {
                Id = id;
                MassG = massG;
                HeightMm = heightMm;
            }
        }

        public readonly struct Pallet
        {
            public readonly IReadOnlyList<string> PackageIds;
            public readonly int GrossG, HeightMm;

            internal Pallet(List<string> ids, int grossG, int heightMm)
            {
                PackageIds = ids.AsReadOnly();
                GrossG = grossG;
                HeightMm = heightMm;
            }
        }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Pallet> Pallets;
            public readonly string OversizedId;

            internal Result(CargoFit.Verdict fit, Outcome status,
                IReadOnlyList<Pallet> pallets = null, string oversizedId = null)
            {
                Fit = fit;
                Status = status;
                Pallets = pallets ?? Array.Empty<Pallet>();
                OversizedId = oversizedId;
            }
        }

        // Each occurrence in order represents one package. Never reopen a closed pallet.
        public static Result Build(CargoFit.Feature? declared, int maxGrossG, int maxHeightMm,
            int tareG, int baseMm, IReadOnlyList<Package> definitions, IReadOnlyList<string> order)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            Result Invalid() => new Result(fit, Outcome.InvalidData);
            if (maxGrossG <= 0 || maxHeightMm <= 0 || tareG < 0 || baseMm < 0 ||
                tareG > maxGrossG || baseMm > maxHeightMm || definitions == null || order == null)
                return Invalid();

            var catalog = new Dictionary<string, Package>(StringComparer.Ordinal);
            foreach (var item in definitions)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.MassG <= 0 || item.HeightMm <= 0 ||
                    !catalog.TryAdd(item.Id, item))
                    return Invalid();
            }

            // Validate all references before reporting an infeasible shipment.
            string oversized = null;
            foreach (string id in order)
            {
                if (id == null || !catalog.TryGetValue(id, out var item))
                    return Invalid();
                if (oversized == null &&
                    (item.MassG > maxGrossG - tareG || item.HeightMm > maxHeightMm - baseMm))
                    oversized = id;
            }
            if (oversized != null)
                return new Result(fit, Outcome.Infeasible, oversizedId: oversized);

            var pallets = new List<Pallet>();
            var ids = new List<string>();
            int gross = tareG, height = baseMm;
            foreach (string id in order)
            {
                var item = catalog[id];
                // Compare remaining capacity before adding, even at int.MaxValue.
                if (item.MassG > maxGrossG - gross || item.HeightMm > maxHeightMm - height)
                {
                    pallets.Add(new Pallet(ids, gross, height));
                    ids = new List<string>();
                    gross = tareG;
                    height = baseMm;
                }
                ids.Add(id);
                gross += item.MassG;
                height += item.HeightMm;
            }
            if (ids.Count > 0)
                pallets.Add(new Pallet(ids, gross, height));
            return new Result(fit, Outcome.Success, pallets.AsReadOnly());
        }
    }
}
