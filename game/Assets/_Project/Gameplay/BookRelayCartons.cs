using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayCartons
    {
        public readonly struct Volume
        {
            public readonly string Id;
            public readonly int ThicknessMm;

            public Volume(string id, int thicknessMm)
            {
                Id = id;
                ThicknessMm = thicknessMm;
            }
        }

        public readonly struct Branch
        {
            public readonly string Id;
            public readonly IReadOnlyList<Volume> Catalogue;

            public Branch(string id, IReadOnlyList<Volume> catalogue)
            {
                Id = id;
                Catalogue = catalogue;
            }
        }

        public sealed class Carton
        {
            public string BranchId { get; }
            public int UsedMm { get; }
            public IReadOnlyList<string> VolumeIds { get; }

            internal Carton(string branchId, int usedMm, List<string> ids)
            {
                BranchId = branchId;
                UsedMm = usedMm;
                VolumeIds = ids.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public IReadOnlyList<Carton> Cartons { get; }
            public string OversizedVolumeId { get; }

            internal Result(CargoFit.Verdict verdict, List<Carton> cartons = null, string oversized = null)
            {
                Verdict = verdict;
                Cartons = cartons?.AsReadOnly();
                OversizedVolumeId = oversized;
            }
        }

        // Invalid data throws. A compatible trip without cartons identifies the blocking copy.
        // An empty catalogue is valid and produces an empty list.
        public static Result Pack(CargoFit.Feature? declared, int rowLengthMm, IReadOnlyList<Branch> branches)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return new Result(verdict);
            if (rowLengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(rowLengthMm));
            if (branches == null) throw new ArgumentNullException(nameof(branches));

            // Validate the entire manifest before reporting an infeasible trip.
            var ordered = new SortedDictionary<string, IReadOnlyList<Volume>>(StringComparer.Ordinal);
            var copies = new HashSet<string>(StringComparer.Ordinal);
            foreach (var branch in branches)
            {
                if (string.IsNullOrWhiteSpace(branch.Id) || branch.Catalogue == null)
                    throw new ArgumentException("Missing branch ID or catalogue.", nameof(branches));
                ordered.Add(branch.Id, branch.Catalogue);
                foreach (var volume in branch.Catalogue)
                {
                    if (string.IsNullOrWhiteSpace(volume.Id) || !copies.Add(volume.Id))
                        throw new ArgumentException("Missing or duplicate volume ID.", nameof(branches));
                    if (volume.ThicknessMm <= 0)
                        throw new ArgumentOutOfRangeException(nameof(branches), "Thickness must be positive.");
                }
            }

            var cartons = new List<Carton>();
            foreach (var branch in ordered)
            {
                var ids = new List<string>();
                int used = 0;
                foreach (var volume in branch.Value)
                {
                    if (volume.ThicknessMm > rowLengthMm)
                        return new Result(verdict, oversized: volume.Id);

                    // Compare remaining space first so even int.MaxValue rows are safe.
                    if (volume.ThicknessMm > rowLengthMm - used)
                    {
                        cartons.Add(new Carton(branch.Key, used, ids));
                        ids = new List<string>();
                        used = 0;
                    }
                    ids.Add(volume.Id);
                    used += volume.ThicknessMm;
                }
                if (ids.Count > 0) cartons.Add(new Carton(branch.Key, used, ids));
            }
            return new Result(verdict, cartons);
        }
    }
}
