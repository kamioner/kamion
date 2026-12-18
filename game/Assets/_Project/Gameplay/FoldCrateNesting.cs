using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateNesting
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int FoldedMm, PitchMm, ManufacturerLimit;

            public Crate(string id, int foldedMm, int pitchMm, int manufacturerLimit)
            {
                Id = id;
                FoldedMm = foldedMm;
                PitchMm = pitchMm;
                ManufacturerLimit = manufacturerLimit;
            }
        }

        public enum Outcome { InvalidData, NoSpace, Fits }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string CrateId;
            public readonly int Count, HeightMm;

            internal Result(Outcome status, string crateId = null, int count = 0, int heightMm = 0)
            {
                Status = status;
                CrateId = crateId;
                Count = count;
                HeightMm = heightMm;
            }
        }

        // One homogeneous stack. Clearance includes the base and one lid.
        public static (CargoFit.Verdict Verdict, Result? Stack) Calculate(
            CargoFit.Feature? declared, int clearanceMm, int baseMm, int lidMm,
            IReadOnlyList<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            var invalid = new Result(Outcome.InvalidData);
            if (clearanceMm < 0 || baseMm < 0 || lidMm < 0 || crates == null || crates.Count == 0)
                return (verdict, invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Outcome.NoSpace);
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id ||
                    !ids.Add(crate.Id) || crate.FoldedMm <= 0 || crate.PitchMm <= 0 ||
                    crate.PitchMm > crate.FoldedMm || crate.ManufacturerLimit <= 0)
                    return (verdict, invalid);

                long first = (long)baseMm + lidMm + crate.FoldedMm;
                if (first > clearanceMm) continue;

                long count = Math.Min(crate.ManufacturerLimit, 1 + (clearanceMm - first) / crate.PitchMm);
                if (count < best.Count || (count == best.Count &&
                    string.CompareOrdinal(crate.Id, best.CrateId) >= 0)) continue;

                long height = first + (count - 1) * crate.PitchMm;
                best = new Result(Outcome.Fits, crate.Id, checked((int)count), checked((int)height));
            }
            return (verdict, best);
        }
    }
}
