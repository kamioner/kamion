using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardRowBundles
    {
        public sealed class Result
        {
            public int FullRows { get; }
            public int Missing { get; }
            public IReadOnlyList<int> Remaining { get; }

            internal Result(int fullRows, int missing, List<int> remaining)
            {
                FullRows = fullRows;
                Missing = missing;
                Remaining = remaining.AsReadOnly();
            }
        }

        // Each entry is one indivisible bundle, in arrival order.
        // An exact finish (including empty input) leaves no open row.
        public static (CargoFit.Verdict Status, Result Rows) Fill(
            CargoFit.Feature? declared, int stationsPerRow, IReadOnlyList<int> bundles)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stationsPerRow <= 0) throw new ArgumentOutOfRangeException(nameof(stationsPerRow));
            if (bundles == null) throw new ArgumentNullException(nameof(bundles));

            int fullRows = 0;
            int free = stationsPerRow;
            var remaining = new List<int>();
            foreach (int size in bundles)
            {
                if (size <= 0)
                    throw new ArgumentOutOfRangeException(nameof(bundles), "Bundle sizes must be positive.");

                // Once blocked, validate and copy the suffix without trying to fit it.
                if (remaining.Count != 0 || size > free)
                {
                    remaining.Add(size);
                    continue;
                }

                free -= size;
                if (free == 0)
                {
                    fullRows = checked(fullRows + 1);
                    free = stationsPerRow;
                }
            }

            int missing = remaining.Count == 0 && free == stationsPerRow ? 0 : free;
            return (fit.Status, new Result(fullRows, missing, remaining));
        }
    }
}
