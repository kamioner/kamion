using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CurlingSheetSpan
    {
        public sealed class Plan
        {
            public IReadOnlyList<(string SheetId, string CoverId)> Pairs { get; }
            public IReadOnlyList<string> Missing { get; }
            public bool Complete => Missing.Count == 0;

            internal Plan(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Invalid manifests throw ArgumentException. A shortage returns a partial plan.
        public static (CargoFit.Verdict Status, Plan Result) Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long LengthMm)> sheets,
            IReadOnlyList<(string Id, long FromMm, long ToExclusiveMm)> covers)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (sheets == null) throw new ArgumentNullException(nameof(sheets));
            if (covers == null) throw new ArgumentNullException(nameof(covers));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sheet in sheets)
                if (string.IsNullOrWhiteSpace(sheet.Id) || !ids.Add(sheet.Id) || sheet.LengthMm <= 0)
                    throw new ArgumentException("Invalid sheet or duplicate ID.", nameof(sheets));

            ids.Clear();
            foreach (var cover in covers)
                if (string.IsNullOrWhiteSpace(cover.Id) || !ids.Add(cover.Id) ||
                    cover.FromMm <= 0 || cover.FromMm >= cover.ToExclusiveMm)
                    throw new ArgumentException("Invalid cover or duplicate ID.", nameof(covers));

            var byStart = covers.OrderBy(c => c.FromMm).ToArray();
            var available = new SortedSet<(long End, string Id)>(
                Comparer<(long End, string Id)>.Create((a, b) =>
                    a.End != b.End ? a.End.CompareTo(b.End) : string.CompareOrdinal(a.Id, b.Id)));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var sheet in sheets.OrderBy(s => s.LengthMm).ThenBy(s => s.Id, StringComparer.Ordinal))
            {
                while (next < byStart.Length && byStart[next].FromMm <= sheet.LengthMm)
                {
                    var cover = byStart[next++];
                    available.Add((cover.ToExclusiveMm, cover.Id));
                }

                // Expired covers cannot fit any later sheet.
                while (available.Count > 0 && available.Min.End <= sheet.LengthMm)
                    available.Remove(available.Min);

                if (available.Count == 0)
                    missing.Add(sheet.Id);
                else
                {
                    var best = available.Min;
                    available.Remove(best);
                    pairs.Add((sheet.Id, best.Id));
                }
            }
            return (status, new Plan(pairs, missing));
        }
    }
}
