using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandSplitReceipt
    {
        public enum Decision { Posted, Duplicate, Conflict, ExceedsShipment }

        public readonly struct Document
        {
            public readonly string Id;
            public readonly IReadOnlyList<(string Sector, int Accepted, int Refused)> Lines;

            public Document(string id, params (string Sector, int Accepted, int Refused)[] lines)
            {
                Id = id;
                Lines = lines;
            }
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, (int Accepted, int ToReturn, int Open)> Sectors { get; }
            public IReadOnlyList<Decision> Decisions { get; }

            internal Result(SortedDictionary<string, (int, int, int)> sectors, Decision[] decisions)
            {
                Sectors = new System.Collections.ObjectModel.ReadOnlyDictionary<string, (int, int, int)>(sectors);
                Decisions = Array.AsReadOnly(decisions);
            }
        }

        // Invalid input raises ArgumentException. A valid but rejected document leaves balances intact.
        public static (CargoFit.Verdict Status, Result Receipt) Settle(
            CargoFit.Feature? declared, IReadOnlyList<(string Sector, int Sent)> shipments,
            IReadOnlyList<Document> documents)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (shipments == null) throw new ArgumentNullException(nameof(shipments));
            if (documents == null) throw new ArgumentNullException(nameof(documents));
            if (shipments.Count == 0) throw new ArgumentException("Empty shipment.", nameof(shipments));

            var sectors = new SortedDictionary<string, (int Accepted, int ToReturn, int Open)>(StringComparer.Ordinal);
            foreach (var item in shipments)
            {
                if (string.IsNullOrWhiteSpace(item.Sector) || item.Sent <= 0)
                    throw new ArgumentException("Invalid shipment.", nameof(shipments));
                sectors.Add(item.Sector, (0, 0, item.Sent));
            }

            var seen = new Dictionary<string, Document>(StringComparer.Ordinal);
            var decisions = new Decision[documents.Count];
            for (int i = 0; i < documents.Count; i++)
            {
                var doc = documents[i];
                if (string.IsNullOrWhiteSpace(doc.Id) || doc.Lines == null || doc.Lines.Count == 0)
                    throw new ArgumentException("Invalid document.", nameof(documents));

                var pending = new Dictionary<string, (int, int, int)>(StringComparer.Ordinal);
                bool exceeds = false;
                foreach (var line in doc.Lines)
                {
                    if (string.IsNullOrWhiteSpace(line.Sector) || !sectors.TryGetValue(line.Sector, out var current)
                        || line.Accepted < 0 || line.Refused < 0 || (line.Accepted == 0 && line.Refused == 0))
                        throw new ArgumentException("Invalid document line.", nameof(documents));

                    // Subtract in stages so even two int.MaxValue quantities cannot wrap.
                    int left = current.Open - line.Accepted;
                    if (line.Refused > left)
                    {
                        exceeds = true;
                        pending.Add(line.Sector, current);
                    }
                    else
                    {
                        pending.Add(line.Sector, checked((current.Accepted + line.Accepted,
                            current.ToReturn + line.Refused, left - line.Refused)));
                    }
                }

                if (seen.TryGetValue(doc.Id, out var first))
                {
                    decisions[i] = SameLines(first, doc) ? Decision.Duplicate : Decision.Conflict;
                    continue;
                }

                // The first valid payload binds the ID even if the shipment is insufficient.
                seen.Add(doc.Id, doc);
                decisions[i] = exceeds ? Decision.ExceedsShipment : Decision.Posted;
                if (!exceeds)
                    foreach (var change in pending) sectors[change.Key] = change.Value;
            }
            return (fit.Status, new Result(sectors, decisions));
        }

        static bool SameLines(Document first, Document next)
        {
            if (first.Lines.Count != next.Lines.Count) return false;
            for (int i = 0; i < first.Lines.Count; i++)
                if (first.Lines[i] != next.Lines[i]) return false;
            return true;
        }
    }
}
