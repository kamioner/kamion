using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Computes the load resting strictly above each crate in a bottom-to-top stack,
    /// its signed margin relative to the crate limit, and all overloaded crates.
    /// A crate's own mass is never counted toward the load pressing on it from above.
    /// All masses are expressed in grams (g).
    /// </summary>
    public static class TableTennisCrateMass
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Overloaded,
            Safe
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly long LimitAboveG;

            public Crate(string id, long massG, long limitAboveG)
            {
                Id = id;
                MassG = massG;
                LimitAboveG = limitAboveG;
            }
        }

        public readonly struct CrateLoad
        {
            public readonly int Index;
            public readonly string Id;
            public readonly long OwnMassG;
            public readonly long LimitAboveG;
            public readonly long MassAboveG;
            public readonly long MarginG;
            public readonly long ExcessG;
            public readonly bool IsOverloaded;

            internal CrateLoad(
                int index,
                string id,
                long ownMassG,
                long limitAboveG,
                long massAboveG,
                long marginG,
                long excessG,
                bool isOverloaded)
            {
                Index = index;
                Id = id;
                OwnMassG = ownMassG;
                LimitAboveG = limitAboveG;
                MassAboveG = massAboveG;
                MarginG = marginG;
                ExcessG = excessG;
                IsOverloaded = isOverloaded;
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<CrateLoad> Crates;
            public readonly IReadOnlyList<CrateLoad> Overloads;
            public readonly long TotalMassG;
            public readonly int OverloadCount;
            public bool AllWithinLimit => OverloadCount == 0;

            internal Report(
                CrateLoad[] crates,
                List<CrateLoad> overloads,
                long totalMassG)
            {
                Crates = Array.AsReadOnly(crates);
                Overloads = overloads.AsReadOnly();
                TotalMassG = totalMassG;
                OverloadCount = overloads.Count;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Outcome Status;
            public readonly Report Output;

            internal Result(
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                Report output)
            {
                Verdict = verdict;
                MissingFeatures = missingFeatures;
                Status = status;
                Output = output;
            }
        }

        /// <summary>
        /// Evaluates a crate stack ordered from bottom (index 0) to top (index Count - 1).
        /// Calls <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/>
        /// before any validation; Unknown or Incompatible returns <see cref="Outcome.FitBlocked"/>
        /// with no report. Invalid identifiers, duplicates (ordinal), null/empty stacks,
        /// non-positive crate mass, negative limits, or Int64 overflow return
        /// <see cref="Outcome.InvalidData"/> with no report. Structurally valid stacks with
        /// one or more overloaded crates return <see cref="Outcome.Overloaded"/> together
        /// with the full report listing every crate and every overload in bottom-to-top order.
        /// Input collections are never mutated.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Crate> bottomToTop)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null);

            if (bottomToTop == null || bottomToTop.Count == 0)
                return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);

            int count = bottomToTop.Count;
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var loads = new CrateLoad[count];
            var overloads = new List<CrateLoad>();
            long massAbove = 0L;

            try
            {
                checked
                {
                    for (int i = count - 1; i >= 0; i--)
                    {
                        Crate crate = bottomToTop[i];
                        if (!IsValidId(crate.Id) || !seenIds.Add(crate.Id))
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
                        if (crate.MassG <= 0L || crate.LimitAboveG < 0L)
                            return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);

                        long margin = crate.LimitAboveG - massAbove;
                        bool isOverloaded = massAbove > crate.LimitAboveG;
                        long excess = isOverloaded ? massAbove - crate.LimitAboveG : 0L;

                        var entry = new CrateLoad(
                            i,
                            crate.Id,
                            crate.MassG,
                            crate.LimitAboveG,
                            massAbove,
                            margin,
                            excess,
                            isOverloaded);

                        loads[i] = entry;
                        if (isOverloaded)
                            overloads.Add(entry);

                        massAbove += crate.MassG;
                    }
                }
            }
            catch (OverflowException)
            {
                return new Result(fit.Status, fit.Missing, Outcome.InvalidData, null);
            }

            // Restore bottom-to-top stack order to match Crates.
            overloads.Reverse();

            var report = new Report(loads, overloads, massAbove);
            Outcome outcome = overloads.Count == 0 ? Outcome.Safe : Outcome.Overloaded;
            return new Result(fit.Status, fit.Missing, outcome, report);
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
