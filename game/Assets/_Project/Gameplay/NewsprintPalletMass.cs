using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintPalletMass
    {
        public readonly struct Bundle
        {
            public readonly string Id;
            public readonly long Copies;

            public Bundle(string id, long copies)
            {
                Id = id;
                Copies = copies;
            }
        }

        public enum Decision { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        public readonly struct Result
        {
            public readonly Decision Status;
            // The first LoadedCount bundles in input order form the entire load.
            public readonly int LoadedCount;
            public readonly long GrossGrams;
            public readonly string FirstDeferredId;

            internal Result(Decision status, int loaded = 0, long gross = 0, string deferred = null)
            {
                Status = status;
                LoadedCount = loaded;
                GrossGrams = gross;
                FirstDeferredId = deferred;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Bundle> bundles,
            long copyGrams, long bandGrams, long tareGrams, long limitGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Decision.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Decision.Incompatible);

            if (bundles == null || copyGrams <= 0 || bandGrams < 0 || tareGrams < 0 || limitGrams < 0)
                return new Result(Decision.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long gross = tareGrams;
            int loaded = 0;
            string deferred = null;
            foreach (var bundle in bundles)
            {
                if (string.IsNullOrWhiteSpace(bundle.Id) || !ids.Add(bundle.Id) || bundle.Copies <= 0 ||
                    bundle.Copies > (long.MaxValue - bandGrams) / copyGrams)
                    return new Result(Decision.InvalidData);

                // Validate the tail even when loading stopped at an earlier bundle.
                if (deferred != null) continue;
                long mass = bundle.Copies * copyGrams + bandGrams;
                if (mass > limitGrams - gross)
                {
                    deferred = bundle.Id;
                    continue;
                }
                gross += mass;
                loaded++;
            }

            bool infeasible = tareGrams > limitGrams || (loaded == 0 && deferred != null);
            return new Result(infeasible ? Decision.Infeasible : Decision.Planned, loaded, gross, deferred);
        }
    }
}
