using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailPocket
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoMatch, Matched }

        public readonly struct Trailer
        {
            public readonly string MountCode;
            public readonly long LengthMm;
            public readonly long GrossKg;

            public Trailer(string mountCode, long lengthMm, long grossKg)
            {
                MountCode = mountCode;
                LengthMm = lengthMm;
                GrossKg = grossKg;
            }
        }

        public readonly struct Pocket
        {
            public readonly string Id;
            public readonly string MountCode;
            public readonly long LengthMm;
            public readonly long MaxGrossKg;
            // Caller supplies availability for the entire trip [fromMinute, toMinute).
            public readonly bool IsFree;

            public Pocket(string id, string mountCode, long lengthMm, long maxGrossKg, bool isFree)
            {
                Id = id;
                MountCode = mountCode;
                LengthMm = lengthMm;
                MaxGrossKg = maxGrossKg;
                IsFree = isFree;
            }
        }

        public static (Outcome Status, string PocketId, long? SpareMm) Select(
            Trailer trailer, CargoFit.Feature? declared, IReadOnlyList<Pocket> pockets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible, null, null);

            if (string.IsNullOrWhiteSpace(trailer.MountCode) || trailer.LengthMm <= 0 ||
                trailer.GrossKg <= 0 || pockets == null)
                return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestSpare = long.MaxValue;
            foreach (var pocket in pockets)
            {
                if (string.IsNullOrWhiteSpace(pocket.Id) || !ids.Add(pocket.Id) ||
                    string.IsNullOrWhiteSpace(pocket.MountCode) || pocket.LengthMm <= 0 ||
                    pocket.MaxGrossKg <= 0)
                    return (Outcome.InvalidInput, null, null);

                if (!pocket.IsFree || pocket.MountCode != trailer.MountCode ||
                    pocket.LengthMm < trailer.LengthMm || pocket.MaxGrossKg < trailer.GrossKg)
                    continue;

                long spare = checked(pocket.LengthMm - trailer.LengthMm);
                if (spare < bestSpare || (spare == bestSpare && string.CompareOrdinal(pocket.Id, bestId) < 0))
                {
                    bestId = pocket.Id;
                    bestSpare = spare;
                }
            }

            if (bestId == null) return (Outcome.NoMatch, null, null);
            return (Outcome.Matched, bestId, bestSpare);
        }
    }
}
