using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetCredit
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Ready }
        public enum Reason { Accepted, UnknownLine, UnknownPack, WrongLine, AlreadyReturned, Opened, TooEarly, Late }

        public readonly struct Line
        {
            public readonly string Id, PatternId;
            public readonly long PriceGrosz, DeadlineMinute;
            public readonly IReadOnlyList<string> PackIds;

            public Line(string id, string patternId, long priceGrosz, long deadlineMinute,
                params string[] packIds)
            {
                Id = id;
                PatternId = patternId;
                PriceGrosz = priceGrosz;
                DeadlineMinute = deadlineMinute;
                PackIds = packIds;
            }
        }

        public readonly struct Request
        {
            public readonly string LineId, PackId;
            public readonly long Minute;
            public readonly bool Opened;

            public Request(string lineId, string packId, long minute, bool opened)
            {
                LineId = lineId;
                PackId = packId;
                Minute = minute;
                Opened = opened;
            }
        }

        public sealed class Plan
        {
            public long TotalGrosz { get; }
            public IReadOnlyList<(Request Item, Reason Reason, long Grosz)> Decisions { get; }

            internal Plan(long total, List<(Request, Reason, long)> decisions)
            {
                TotalGrosz = total;
                Decisions = decisions.AsReadOnly();
            }
        }

        // History contains only accepted pack IDs from this invoice.
        public static (Status Status, Plan Plan, IReadOnlyList<Reason> Reasons) Evaluate(
            CargoFit.Feature? declared, long invoiceMinute, IReadOnlyList<Line> lines,
            IReadOnlyList<string> history, IReadOnlyList<Request> requests)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null, null);

            (Status, Plan, IReadOnlyList<Reason>) invalid = (Status.InvalidData, null, null);
            if (invoiceMinute < 0 || lines == null || lines.Count == 0 ||
                history == null || requests == null) return invalid;

            var lineIds = new HashSet<string>(System.StringComparer.Ordinal);
            var packs = new Dictionary<string, Line>(System.StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Id) || !lineIds.Add(line.Id) ||
                    string.IsNullOrWhiteSpace(line.PatternId) || line.PriceGrosz <= 0 ||
                    line.DeadlineMinute < invoiceMinute || line.PackIds == null ||
                    line.PackIds.Count == 0) return invalid;

                foreach (var id in line.PackIds)
                    if (string.IsNullOrWhiteSpace(id) || !packs.TryAdd(id, line)) return invalid;
            }

            var returned = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (var id in history)
                if (string.IsNullOrWhiteSpace(id) || !packs.ContainsKey(id) || !returned.Add(id))
                    return invalid;

            var decisions = new List<(Request, Reason, long)>();
            var reasons = new List<Reason>();
            long total = 0;
            foreach (var item in requests)
            {
                if (string.IsNullOrWhiteSpace(item.LineId) || string.IsNullOrWhiteSpace(item.PackId) ||
                    item.Minute < 0) return invalid;

                long amount = 0;
                Reason reason;
                if (!lineIds.Contains(item.LineId)) reason = Reason.UnknownLine;
                else if (!packs.TryGetValue(item.PackId, out var line)) reason = Reason.UnknownPack;
                else if (line.Id != item.LineId) reason = Reason.WrongLine;
                else if (returned.Contains(item.PackId)) reason = Reason.AlreadyReturned;
                else if (item.Opened) reason = Reason.Opened;
                else if (item.Minute < invoiceMinute) reason = Reason.TooEarly;
                else if (item.Minute > line.DeadlineMinute) reason = Reason.Late;
                else
                {
                    reason = Reason.Accepted;
                    amount = line.PriceGrosz;
                    if (amount > long.MaxValue - total) return invalid;
                    total += amount;
                    returned.Add(item.PackId);
                }
                reasons.Add(reason);
                decisions.Add((item, reason, amount));
            }

            if (total == 0) return (Status.Infeasible, null, reasons.AsReadOnly());
            return (Status.Ready, new Plan(total, decisions), reasons.AsReadOnly());
        }
    }
}
