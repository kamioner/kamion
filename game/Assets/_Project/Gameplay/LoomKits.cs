using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomKits
    {
        public readonly struct Line
        {
            public readonly string KitId;
            public readonly string PartId;
            public readonly int Quantity;

            public Line(string kitId, string partId, int quantity)
            {
                KitId = kitId;
                PartId = partId;
                Quantity = quantity;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(KitId)
                && !string.IsNullOrWhiteSpace(PartId) && Quantity > 0;
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly IReadOnlyList<Line> Contents;

            public Crate(string id, IReadOnlyList<Line> contents)
            {
                Id = id;
                Contents = contents;
            }
        }

        public enum Outcome { Complete, Infeasible, InvalidData }

        public sealed class Report
        {
            public Outcome Status { get; }
            public IReadOnlyList<Line> Missing { get; }
            public IReadOnlyList<Line> Surplus { get; }

            internal Report(Outcome status, List<Line> missing, List<Line> surplus)
            {
                Status = status;
                Missing = missing.AsReadOnly();
                Surplus = surplus.AsReadOnly();
            }
        }

        private static Report Invalid() =>
            new Report(Outcome.InvalidData, new List<Line>(), new List<Line>());

        // Each requirement is unique. Manifest lines may split a quantity across crates.
        public static (CargoFit.Verdict Verdict, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Line> requirements, IReadOnlyList<Crate> manifest)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (requirements == null || requirements.Count == 0 || manifest == null)
                return (verdict, Invalid());

            var required = new Dictionary<(string, string), int>();
            var delivered = new Dictionary<(string, string), int>();
            var keys = new SortedSet<(string Kit, string Part)>(
                Comparer<(string Kit, string Part)>.Create((a, b) =>
                {
                    int kit = string.CompareOrdinal(a.Kit, b.Kit);
                    return kit != 0 ? kit : string.CompareOrdinal(a.Part, b.Part);
                }));

            foreach (var line in requirements)
            {
                var key = (line.KitId, line.PartId);
                if (!line.Valid || !keys.Add(key))
                    return (verdict, Invalid());
                required.Add(key, line.Quantity);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crate in manifest)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id)
                    || crate.Contents == null || crate.Contents.Count == 0)
                    return (verdict, Invalid());

                foreach (var line in crate.Contents)
                {
                    var key = (line.KitId, line.PartId);
                    delivered.TryGetValue(key, out int count);
                    if (!line.Valid || line.Quantity > int.MaxValue - count)
                        return (verdict, Invalid());
                    delivered[key] = count + line.Quantity;
                    keys.Add(key);
                }
            }

            var missing = new List<Line>();
            var surplus = new List<Line>();
            foreach (var key in keys)
            {
                required.TryGetValue(key, out int need);
                delivered.TryGetValue(key, out int have);
                if (need > have)
                    missing.Add(new Line(key.Kit, key.Part, need - have));
                else if (have > need)
                    surplus.Add(new Line(key.Kit, key.Part, have - need));
            }

            var status = missing.Count == 0 ? Outcome.Complete : Outcome.Infeasible;
            return (verdict, new Report(status, missing, surplus));
        }
    }
}
