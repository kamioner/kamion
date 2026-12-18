using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenClientStock
    {
        public enum Movement { Receipt, Return }
        public enum Outcome { NotChecked, InvalidData, Complete, ExcessReturn }

        public readonly struct Stock
        {
            public readonly string SiteId, KindId;
            public readonly int Pieces;

            public Stock(string siteId, string kindId, int pieces)
            {
                SiteId = siteId;
                KindId = kindId;
                Pieces = pieces;
            }

            internal bool ValidIds => !string.IsNullOrWhiteSpace(SiteId) &&
                                      !string.IsNullOrWhiteSpace(KindId);
        }

        public readonly struct Entry
        {
            public readonly Movement Action;
            public readonly Stock Amount;

            public Entry(Movement action, Stock amount)
            {
                Action = action;
                Amount = amount;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            // Snapshot after the accepted prefix. Index is zero-based.
            public IReadOnlyList<Stock> Balances { get; }
            public int? ExcessIndex { get; }
            public Stock? Shortage { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, Stock[] balances = null,
                int? excessIndex = null, Stock? shortage = null)
            {
                Fit = fit;
                Status = status;
                Balances = Array.AsReadOnly(balances ?? Array.Empty<Stock>());
                ExcessIndex = excessIndex;
                Shortage = shortage;
            }
        }

        // Opening is sparse. An unlisted pair starts at zero.
        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<Stock> opening,
            IReadOnlyList<Entry> journal)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotChecked);

            Result Invalid() => new Result(fit, Outcome.InvalidData);
            if (opening == null || journal == null) return Invalid();

            var counts = new Dictionary<(string Site, string Kind), int>();
            foreach (var row in opening)
            {
                if (!row.ValidIds || row.Pieces < 0 ||
                    !counts.TryAdd((row.SiteId, row.KindId), row.Pieces))
                    return Invalid();
            }

            // Malformed input anywhere in the journal invalidates the request.
            foreach (var entry in journal)
            {
                if (!entry.Amount.ValidIds || entry.Amount.Pieces <= 0 ||
                    (entry.Action != Movement.Receipt && entry.Action != Movement.Return))
                    return Invalid();
            }

            int? excessIndex = null;
            Stock? shortage = null;
            for (int i = 0; i < journal.Count; i++)
            {
                var entry = journal[i];
                var row = entry.Amount;
                var key = (row.SiteId, row.KindId);
                counts.TryGetValue(key, out int available);
                if (entry.Action == Movement.Receipt)
                {
                    if (row.Pieces > int.MaxValue - available) return Invalid();
                    counts[key] = available + row.Pieces;
                }
                else if (row.Pieces > available)
                {
                    excessIndex = i;
                    shortage = new Stock(row.SiteId, row.KindId, row.Pieces - available);
                    break;
                }
                else counts[key] = available - row.Pieces;
            }

            var balances = new Stock[counts.Count];
            int next = 0;
            foreach (var pair in counts)
                balances[next++] = new Stock(pair.Key.Site, pair.Key.Kind, pair.Value);
            Array.Sort(balances, (a, b) =>
            {
                int site = string.CompareOrdinal(a.SiteId, b.SiteId);
                return site != 0 ? site : string.CompareOrdinal(a.KindId, b.KindId);
            });
            return new Result(fit, excessIndex.HasValue ? Outcome.ExcessReturn : Outcome.Complete,
                balances, excessIndex, shortage);
        }
    }
}
