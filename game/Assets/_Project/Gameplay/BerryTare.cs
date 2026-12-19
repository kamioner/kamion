using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryTare
    {
        public readonly struct Pallet
        {
            public readonly string Id, CarrierType, CrateType;
            public readonly int CrateCount;
            public readonly long GrossGrams;

            public Pallet(string id, string carrierType, string crateType, int crateCount, long grossGrams)
            {
                Id = id;
                CarrierType = carrierType;
                CrateType = crateType;
                CrateCount = crateCount;
                GrossGrams = grossGrams;
            }
        }

        public enum Outcome { Success, Unknown, Incompatible, InvalidData }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly IReadOnlyList<CargoFit.Feature> Missing;
            public readonly long? NetGrams, GrossGrams;

            internal Result(Outcome status, IReadOnlyList<CargoFit.Feature> missing,
                long? net = null, long? gross = null)
            {
                Status = status;
                Missing = missing;
                NetGrams = net;
                GrossGrams = gross;
            }
        }

        // Each pallet holds one carrier and a positive number of identical crates.
        public static Result Calculate(CargoFit.Feature? declared, IReadOnlyList<Pallet> pallets,
            IReadOnlyDictionary<string, long> carrierGrams, IReadOnlyDictionary<string, long> crateGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown, fit.Missing);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Outcome.Incompatible, fit.Missing);

            var invalid = new Result(Outcome.InvalidData, fit.Missing);
            if (pallets == null || pallets.Count == 0 ||
                !TryCatalog(carrierGrams, out var carriers) || !TryCatalog(crateGrams, out var crates))
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long net = 0, gross = 0;
            try
            {
                checked
                {
                    foreach (var pallet in pallets)
                    {
                        if (!ValidId(pallet.Id) || !ids.Add(pallet.Id) ||
                            pallet.GrossGrams <= 0 || pallet.CrateCount <= 0 ||
                            pallet.CarrierType == null || !carriers.TryGetValue(pallet.CarrierType, out long carrier) ||
                            pallet.CrateType == null || !crates.TryGetValue(pallet.CrateType, out long crate))
                            return invalid;

                        long tare = carrier + crate * pallet.CrateCount;
                        if (pallet.GrossGrams < tare) return invalid;
                        net += pallet.GrossGrams - tare;
                        gross += pallet.GrossGrams;
                    }
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }

            return new Result(Outcome.Success, fit.Missing, net, gross);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Trim() == id;

        // Preserve ordinal matching even when the caller uses a case-insensitive dictionary.
        private static bool TryCatalog(IReadOnlyDictionary<string, long> source, out Dictionary<string, long> values)
        {
            values = new Dictionary<string, long>(StringComparer.Ordinal);
            if (source == null) return false;
            foreach (var item in source)
            {
                if (!ValidId(item.Key) || item.Value <= 0 || !values.TryAdd(item.Key, item.Value))
                    return false;
            }
            return true;
        }
    }
}
