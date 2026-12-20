using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetLift
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long GrossGrams;

            public Pallet(string id, long grossGrams)
            {
                Id = id;
                GrossGrams = grossGrams;
            }
        }

        public sealed class Trip
        {
            public IReadOnlyList<string> PalletIds { get; }
            public long GrossGrams { get; }

            internal Trip(List<string> ids, long grossGrams)
            {
                PalletIds = ids.AsReadOnly();
                GrossGrams = grossGrams;
            }
        }

        public sealed class Result
        {
            public Status Outcome { get; }
            public IReadOnlyList<Trip> Trips { get; }
            public string ImpossiblePalletId { get; }

            internal Result(Status outcome, string impossibleId = null, List<Trip> trips = null)
            {
                Outcome = outcome;
                ImpossiblePalletId = impossibleId;
                Trips = trips == null ? Array.Empty<Trip>() : trips.AsReadOnly();
            }
        }

        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Pallet> pallets,
            long maxGrossGrams, int places)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (pallets == null || maxGrossGrams <= 0 || places <= 0)
                return new Result(Status.InvalidData);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            string impossible = null;
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || pallet.GrossGrams <= 0 || !seen.Add(pallet.Id))
                    return new Result(Status.InvalidData);
                if (impossible == null && pallet.GrossGrams > maxGrossGrams)
                    impossible = pallet.Id;
            }
            if (impossible != null) return new Result(Status.Infeasible, impossible);

            // Taking the longest feasible prefix can only shorten the remaining trips
            // of any ordered plan. Compare against free capacity to avoid overflow.
            var trips = new List<Trip>();
            var ids = new List<string>();
            long gross = 0;
            foreach (var pallet in pallets)
            {
                if (ids.Count == places || pallet.GrossGrams > maxGrossGrams - gross)
                {
                    trips.Add(new Trip(ids, gross));
                    ids = new List<string>();
                    gross = 0;
                }
                ids.Add(pallet.Id);
                gross += pallet.GrossGrams;
            }
            if (ids.Count > 0) trips.Add(new Trip(ids, gross));
            return new Result(Status.Planned, trips: trips);
        }
    }
}
