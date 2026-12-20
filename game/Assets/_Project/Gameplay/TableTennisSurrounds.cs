using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Assigns table-tennis surround bands to tables. Tables are processed by
    /// increasing perimeter; each takes the free band with the shortest sufficient
    /// surplus. A band whose length equals the table perimeter fits.
    /// </summary>
    public static class TableTennisSurrounds
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Complete
        }

        public readonly struct Table
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly long WidthMm;

            public Table(string id, long lengthMm, long widthMm)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
            }
        }

        public readonly struct Band
        {
            public readonly string Id;
            public readonly long LengthMm;

            public Band(string id, long lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public readonly struct Pair
        {
            public readonly string TableId;
            public readonly string BandId;
            public readonly long PerimeterMm;
            public readonly long BandLengthMm;
            public readonly long SurplusMm;

            public Pair(string tableId, string bandId, long perimeterMm, long bandLengthMm, long surplusMm)
            {
                TableId = tableId;
                BandId = bandId;
                PerimeterMm = perimeterMm;
                BandLengthMm = bandLengthMm;
                SurplusMm = surplusMm;
            }
        }

        public sealed class Plan
        {
            public readonly IReadOnlyList<Pair> Pairs;
            public readonly IReadOnlyList<string> MissingTableIds;
            public readonly IReadOnlyList<string> UnusedBandIds;

            internal Plan(List<Pair> pairs, List<string> missingTableIds, List<string> unusedBandIds)
            {
                Pairs = pairs.AsReadOnly();
                MissingTableIds = missingTableIds.AsReadOnly();
                UnusedBandIds = unusedBandIds.AsReadOnly();
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Outcome Status;
            public readonly Plan Output;

            internal Result(
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                Plan output)
            {
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Output = output;
            }
        }

        private readonly struct RankedTable
        {
            public readonly Table Value;
            public readonly long PerimeterMm;

            public RankedTable(Table value, long perimeterMm)
            {
                Value = value;
                PerimeterMm = perimeterMm;
            }
        }

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any assignment work.
        /// Unknown or Incompatible returns the verdict without a plan.
        /// Invalid identifiers, ranges or overflow yield <see cref="Outcome.InvalidData"/>.
        /// A valid inventory that cannot cover every table is <see cref="Outcome.Infeasible"/>.
        /// Input lists are not mutated. Remaining ties follow ordinal IDs.
        /// </summary>
        public static Result Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<Table> tables,
            IReadOnlyList<Band> bands)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (tables == null || bands == null)
                return Invalid(fit.Status, fit.Missing);

            var ranked = new List<RankedTable>(tables.Count);
            var tableIds = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                checked
                {
                    for (int i = 0; i < tables.Count; i++)
                    {
                        Table table = tables[i];
                        if (!IsValidId(table.Id) || !tableIds.Add(table.Id))
                            return Invalid(fit.Status, fit.Missing);
                        if (table.LengthMm <= 0L || table.WidthMm <= 0L)
                            return Invalid(fit.Status, fit.Missing);
                        long perimeter = PerimeterMm(table.LengthMm, table.WidthMm);
                        ranked.Add(new RankedTable(table, perimeter));
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var free = new List<Band>(bands.Count);
            var bandIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < bands.Count; i++)
            {
                Band band = bands[i];
                if (!IsValidId(band.Id) || !bandIds.Add(band.Id) || band.LengthMm <= 0L)
                    return Invalid(fit.Status, fit.Missing);
                free.Add(band);
            }

            ranked.Sort((a, b) =>
            {
                int perimeter = a.PerimeterMm.CompareTo(b.PerimeterMm);
                return perimeter != 0 ? perimeter : string.CompareOrdinal(a.Value.Id, b.Value.Id);
            });

            var pairs = new List<Pair>();
            var missing = new List<string>();
            var used = new HashSet<string>(StringComparer.Ordinal);

            try
            {
                checked
                {
                    for (int t = 0; t < ranked.Count; t++)
                    {
                        RankedTable table = ranked[t];
                        int chosen = -1;
                        for (int b = 0; b < free.Count; b++)
                        {
                            Band candidate = free[b];
                            if (used.Contains(candidate.Id) || candidate.LengthMm < table.PerimeterMm)
                                continue;
                            if (chosen < 0)
                            {
                                chosen = b;
                                continue;
                            }

                            Band current = free[chosen];
                            int length = candidate.LengthMm.CompareTo(current.LengthMm);
                            if (length < 0 || (length == 0 && string.CompareOrdinal(candidate.Id, current.Id) < 0))
                                chosen = b;
                        }

                        if (chosen < 0)
                        {
                            missing.Add(table.Value.Id);
                            continue;
                        }

                        Band selected = free[chosen];
                        used.Add(selected.Id);
                        long surplus = selected.LengthMm - table.PerimeterMm;
                        pairs.Add(new Pair(
                            table.Value.Id,
                            selected.Id,
                            table.PerimeterMm,
                            selected.LengthMm,
                            surplus));
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var unused = new List<string>();
            for (int i = 0; i < free.Count; i++)
            {
                if (!used.Contains(free[i].Id))
                    unused.Add(free[i].Id);
            }
            unused.Sort(StringComparer.Ordinal);

            Outcome status = missing.Count == 0 ? Outcome.Complete : Outcome.Infeasible;
            return new Result(fit.Status, fit.Missing, status, new Plan(pairs, missing, unused));
        }

        private static long PerimeterMm(long lengthMm, long widthMm)
        {
            checked
            {
                long sum = lengthMm + widthMm;
                return sum + sum;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            return new Result(verdict, missing, Outcome.FitBlocked, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            return new Result(verdict, missing, Outcome.InvalidData, null);
        }
    }
}
