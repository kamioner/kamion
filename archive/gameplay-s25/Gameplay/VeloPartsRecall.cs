using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsRecall
    {
        public readonly struct Lot
        {
            public readonly string Code;
            public readonly string Batch;

            public Lot(string code, string batch) => (Code, Batch) = (code, batch);

            internal static int Compare(Lot x, Lot y)
            {
                int code = string.CompareOrdinal(x.Code, y.Code);
                return code != 0 ? code : string.CompareOrdinal(x.Batch, y.Batch);
            }

            internal void Validate()
            {
                ValidateId(Code);
                ValidateId(Batch);
            }
        }

        public readonly struct Line
        {
            public readonly Lot Lot;
            public readonly long Units;

            public Line(Lot lot, long units) => (Lot, Units) = (lot, units);
        }

        public sealed class Crate
        {
            public readonly string Id;
            public readonly IReadOnlyList<Line> Contents;

            public Crate(string id, IReadOnlyList<Line> contents) => (Id, Contents) = (id, contents);
        }

        public sealed class Hold
        {
            public readonly string CrateId;
            public readonly IReadOnlyList<Lot> Reasons;
            public readonly long GoodUnits;

            internal Hold(string id, List<Lot> reasons, long goodUnits)
            {
                CrateId = id;
                Reasons = reasons.AsReadOnly();
                GoodUnits = goodUnits;
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<Hold> Held;
            public readonly IReadOnlyList<string> ReleasedIds;
            public readonly long GoodUnitsHeld;
            public bool CanDispatch => ReleasedIds.Count != 0;

            internal Report(List<Hold> held, List<string> released, long goodUnits)
            {
                Held = held.AsReadOnly();
                ReleasedIds = released.AsReadOnly();
                GoodUnitsHeld = goodUnits;
            }
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty ID without surrounding whitespace.");
        }

        // A manifest defines one quantity per lot per crate. A fully held load
        // still yields a report, unlike an unavailable or unsuitable vehicle.
        public static (CargoFit.Verdict Status, Report Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates, IReadOnlyList<Lot> recalled)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (recalled == null) throw new ArgumentNullException(nameof(recalled));

            var blocked = new HashSet<Lot>();
            foreach (var lot in recalled)
            {
                lot.Validate();
                if (!blocked.Add(lot))
                    throw new ArgumentException("Duplicate recall.", nameof(recalled));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var held = new List<Hold>();
            var released = new List<string>();
            long goodHeld = 0;
            foreach (var crate in crates)
            {
                if (crate?.Contents == null || crate.Contents.Count == 0)
                    throw new ArgumentException("Missing crate contents.", nameof(crates));
                ValidateId(crate.Id);
                if (!ids.Add(crate.Id))
                    throw new ArgumentException("Duplicate crate ID.", nameof(crates));

                var seen = new HashSet<Lot>();
                var reasons = new List<Lot>();
                long good = 0;
                foreach (var line in crate.Contents)
                {
                    line.Lot.Validate();
                    if (!seen.Add(line.Lot))
                        throw new ArgumentException("Duplicate lot in crate.", nameof(crates));
                    if (line.Units <= 0)
                        throw new ArgumentOutOfRangeException(nameof(crates), "Expected positive units.");
                    if (blocked.Contains(line.Lot))
                        reasons.Add(line.Lot);
                    else
                        good = checked(good + line.Units);
                }

                if (reasons.Count == 0)
                    released.Add(crate.Id);
                else
                {
                    reasons.Sort(Lot.Compare);
                    held.Add(new Hold(crate.Id, reasons, good));
                    goodHeld = checked(goodHeld + good);
                }
            }

            held.Sort((x, y) => string.CompareOrdinal(x.CrateId, y.CrateId));
            released.Sort(StringComparer.Ordinal);
            return (fit.Status, new Report(held, released, goodHeld));
        }
    }
}
