using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class CeramicCartons
    {
        public readonly struct Definition
        {
            public readonly string Id;
            public readonly long CoverageMm2;

            public Definition(string id, long coverageMm2)
            {
                Id = id;
                CoverageMm2 = coverageMm2;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Overflow, Success }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long Cartons;
            public readonly long SurplusMm2;
            // Fraction left after extracting whole mm², always 0..999.
            public readonly int SurplusThousandths;

            internal Result(Status state, long cartons = 0, long surplusMm2 = 0, int surplusThousandths = 0)
            {
                State = state;
                Cartons = cartons;
                SurplusMm2 = surplusMm2;
                SurplusThousandths = surplusThousandths;
            }
        }

        // One selected product per order. A valid catalog may lack that product.
        public static Result Calculate(CargoFit.Feature? declared, long floorMm2, int reservePermille,
            string productId, IReadOnlyList<Definition> catalog)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            if (floorMm2 <= 0 || reservePermille < 0 || string.IsNullOrWhiteSpace(productId) || catalog == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long coverage = 0;
            foreach (var item in catalog)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.CoverageMm2 <= 0 || !ids.Add(item.Id))
                    return new Result(Status.InvalidData);
                if (item.Id == productId) coverage = item.CoverageMm2;
            }
            if (coverage == 0) return new Result(Status.NoSolution);

            // Keep both areas in thousandths of mm² until the single ceiling division.
            BigInteger demand = (BigInteger)floorMm2 * (1000L + reservePermille);
            BigInteger carton = (BigInteger)coverage * 1000;
            BigInteger count = BigInteger.DivRem(demand, carton, out var remainder);
            if (!remainder.IsZero) count++;
            if (count > long.MaxValue) return new Result(Status.Overflow);

            BigInteger surplus = remainder.IsZero ? BigInteger.Zero : carton - remainder;
            return new Result(Status.Success, (long)count, (long)(surplus / 1000), (int)(surplus % 1000));
        }
    }
}
