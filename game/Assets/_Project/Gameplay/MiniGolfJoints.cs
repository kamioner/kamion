using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfJoints
    {
        public enum Outcome { InvalidData, NoConnection, Shortage, Ready }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Zero-based index of the outgoing module at the first missing connection.
            public int? BreakIndex { get; }
            public IReadOnlyList<string> Joints { get; }
            public IReadOnlyList<(string Type, long Count)> Remaining { get; }
            public IReadOnlyList<(string Type, long Count)> Shortages { get; }

            internal Result(Outcome status, int? breakIndex = null, List<string> joints = null,
                List<(string, long)> remaining = null, List<(string, long)> shortages = null)
            {
                Status = status;
                BreakIndex = breakIndex;
                Joints = (joints ?? new List<string>()).AsReadOnly();
                Remaining = (remaining ?? new List<(string, long)>()).AsReadOnly();
                Shortages = (shortages ?? new List<(string, long)>()).AsReadOnly();
            }
        }

        static bool Valid(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Verdict, Result Operation) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Entry, string Exit)> modules,
            IReadOnlyList<(string Exit, string Entry, string Type)> rules,
            IReadOnlyList<(string Type, long Count)> stock)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            (CargoFit.Verdict, Result) Invalid() => (verdict, new Result(Outcome.InvalidData));
            if (modules == null || modules.Count == 0 || rules == null || stock == null)
                return Invalid();

            foreach (var module in modules)
                if (!Valid(module.Entry) || !Valid(module.Exit)) return Invalid();

            var table = new Dictionary<(string, string), string>();
            foreach (var rule in rules)
                if (!Valid(rule.Exit) || !Valid(rule.Entry) || !Valid(rule.Type) ||
                    !table.TryAdd((rule.Exit, rule.Entry), rule.Type)) return Invalid();

            var balance = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (!Valid(item.Type) || item.Count < 0 || balance.ContainsKey(item.Type))
                    return Invalid();
                balance.Add(item.Type, item.Count);
            }

            var joints = new List<string>();
            for (int i = 1; i < modules.Count; i++)
            {
                if (!table.TryGetValue((modules[i - 1].Exit, modules[i].Entry), out var type))
                    return (verdict, new Result(Outcome.NoConnection, i - 1));

                joints.Add(type);
                // At most Count - 1 debits from a nonnegative long, including absent stock.
                balance.TryGetValue(type, out long count);
                balance[type] = checked(count - 1);
            }

            var remaining = new List<(string, long)>();
            var shortages = new List<(string, long)>();
            foreach (var item in balance)
            {
                if (item.Value < 0) shortages.Add((item.Key, checked(-item.Value)));
                else if (item.Value > 0) remaining.Add((item.Key, item.Value));
            }

            var status = shortages.Count == 0 ? Outcome.Ready : Outcome.Shortage;
            return (verdict, new Result(status, null, joints, remaining, shortages));
        }
    }
}
