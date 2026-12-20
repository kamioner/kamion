using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetStageRelease
    {
        public readonly struct Line
        {
            public readonly string Category;
            public readonly long Units;

            public Line(string category, long units)
            {
                Category = category;
                Units = units;
            }
        }

        public readonly struct Stage
        {
            public readonly string Id;
            public readonly IReadOnlyList<Line> Required;

            public Stage(string id, params Line[] required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string StageId;
            public readonly long Minute;
            public readonly IReadOnlyList<Line> Items;

            public Receipt(string id, string stageId, long minute, params Line[] items)
            {
                Id = id;
                StageId = stageId;
                Minute = minute;
                Items = items;
            }
        }

        public sealed class Release
        {
            public string StageId { get; }
            public long? ReadyMinute { get; }
            public IReadOnlyList<Line> Missing { get; }

            internal Release(string id, Balance balance)
            {
                StageId = id;
                ReadyMinute = balance.ReadyMinute;
                var missing = new List<Line>();
                foreach (var pair in balance.Remaining)
                    if (pair.Value > 0) missing.Add(new Line(pair.Key, pair.Value));
                Missing = missing.AsReadOnly();
            }
        }

        internal sealed class Balance
        {
            internal readonly SortedDictionary<string, long> Remaining =
                new SortedDictionary<string, long>(StringComparer.Ordinal);
            internal int Open;
            internal long? ReadyMinute;
        }

        // Receipts are chronological, including across midnight. Equal minutes keep input order.
        // Invalid data throws ArgumentException. A valid unfinished stage has no ready minute.
        public static (CargoFit.Verdict Status, IReadOnlyList<Release> Stages) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Stage> stages, IReadOnlyList<Receipt> receipts)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var balances = new SortedDictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var stage in stages)
            {
                CheckId(stage.Id);
                var balance = new Balance();
                balances.Add(stage.Id, balance);
                CheckLines(stage.Required);
                foreach (var line in stage.Required)
                    balance.Remaining.Add(line.Category, line.Units);
                balance.Open = balance.Remaining.Count;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var receipt in receipts)
            {
                CheckId(receipt.Id);
                CheckId(receipt.StageId);
                if (!seen.Add(receipt.Id)) throw new ArgumentException("Duplicate receipt ID.");
                if (receipt.Minute < previous) throw new ArgumentException("Invalid receipt minute.");
                previous = receipt.Minute;
                if (!balances.TryGetValue(receipt.StageId, out var balance))
                    throw new ArgumentException("Unknown stage.");

                CheckLines(receipt.Items);
                foreach (var line in receipt.Items)
                {
                    if (!balance.Remaining.TryGetValue(line.Category, out long need))
                        throw new ArgumentException("Unknown category for stage.");
                    if (need == 0) continue;
                    // Cap at demand so even repeated maximum shipments cannot overflow.
                    long left = need - Math.Min(need, line.Units);
                    balance.Remaining[line.Category] = left;
                    if (left == 0 && --balance.Open == 0)
                        balance.ReadyMinute = receipt.Minute;
                }
            }

            var releases = new List<Release>();
            foreach (var pair in balances) releases.Add(new Release(pair.Key, pair.Value));
            return (status, releases.AsReadOnly());
        }

        private static void CheckId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Invalid ID.");
        }

        private static void CheckLines(IReadOnlyList<Line> lines)
        {
            if (lines == null || lines.Count == 0) throw new ArgumentException("Missing items.");
            var categories = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                CheckId(line.Category);
                if (line.Units <= 0 || !categories.Add(line.Category))
                    throw new ArgumentException("Nonpositive quantity or duplicate category.");
            }
        }
    }
}
