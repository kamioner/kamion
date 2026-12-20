using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsTipShaftPairs
    {
        public enum Outcome { Blocked, InvalidData, NoPairs, Paired }

        // Each lot belongs to one exact nominal length class in mm.
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly string ThreadId;
            public readonly int LengthMm;
            public readonly long Quantity;

            public Lot(string id, string threadId, int lengthMm, long quantity)
            {
                Id = id;
                ThreadId = threadId;
                LengthMm = lengthMm;
                Quantity = quantity;
            }
        }

        public sealed class Result
        {
            public long PairCount { get; }
            public IReadOnlyList<(string ThreadId, int LengthMm, long Pairs,
                long TipsLeft, long ShaftsLeft)> Classes { get; }

            internal Result(long count, List<(string, int, long, long, long)> classes)
            {
                PairCount = count;
                Classes = classes.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, Result Value) Match(
            CargoFit.Feature? declared, IReadOnlyList<Lot> tips, IReadOnlyList<Lot> shafts)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(string ThreadId, int LengthMm), (long Tips, long Shafts)>();

            bool AddLots(IReadOnlyList<Lot> lots, bool isTip)
            {
                if (lots == null) return false;
                foreach (var lot in lots)
                {
                    if (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id) ||
                        string.IsNullOrWhiteSpace(lot.ThreadId) ||
                        lot.LengthMm <= 0 || lot.Quantity <= 0)
                        return false;

                    var key = (lot.ThreadId, lot.LengthMm);
                    totals.TryGetValue(key, out var stock);
                    checked
                    {
                        if (isTip) stock.Tips += lot.Quantity;
                        else stock.Shafts += lot.Quantity;
                    }
                    totals[key] = stock;
                }
                return true;
            }

            try
            {
                if (!AddLots(tips, true) || !AddLots(shafts, false))
                    return (verdict, Outcome.InvalidData, null);

                var keys = new List<(string ThreadId, int LengthMm)>(totals.Keys);
                keys.Sort((a, b) =>
                {
                    int order = string.CompareOrdinal(a.ThreadId, b.ThreadId);
                    return order != 0 ? order : a.LengthMm.CompareTo(b.LengthMm);
                });

                long count = 0;
                var rows = new List<(string, int, long, long, long)>(keys.Count);
                foreach (var key in keys)
                {
                    var stock = totals[key];
                    // Classes are disjoint, so each local maximum is attainable simultaneously.
                    long pairs = Math.Min(stock.Tips, stock.Shafts);
                    count = checked(count + pairs);
                    rows.Add((key.ThreadId, key.LengthMm, pairs, stock.Tips - pairs, stock.Shafts - pairs));
                }
                return (verdict, count == 0 ? Outcome.NoPairs : Outcome.Paired, new Result(count, rows));
            }
            catch (OverflowException)
            {
                return (verdict, Outcome.InvalidData, null);
            }
        }
    }
}
