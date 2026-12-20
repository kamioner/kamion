using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CurlingSheetRelease
    {
        public enum Outcome
        {
            CargoBlocked,
            InvalidData,
            Infeasible,
            Ready
        }

        public readonly struct Requirement
        {
            public string SheetId { get; }
            public string CategoryId { get; }
            public long Quantity { get; }

            public Requirement(string sheetId, string categoryId, long quantity)
            {
                SheetId = sheetId;
                CategoryId = categoryId;
                Quantity = quantity;
            }
        }

        public readonly struct DeliveryLine
        {
            public string CategoryId { get; }
            public long Quantity { get; }

            public DeliveryLine(string categoryId, long quantity)
            {
                CategoryId = categoryId;
                Quantity = quantity;
            }
        }

        public readonly struct Receipt
        {
            public string Id { get; }
            public string SheetId { get; }
            public long Minute { get; }
            public IReadOnlyList<DeliveryLine> Lines { get; }

            public Receipt(string id, string sheetId, long minute, IReadOnlyList<DeliveryLine> lines)
            {
                Id = id;
                SheetId = sheetId;
                Minute = minute;
                Lines = lines;
            }
        }

        public readonly struct Shortage
        {
            public string CategoryId { get; }
            public long MissingQuantity { get; }

            public Shortage(string categoryId, long missingQuantity)
            {
                CategoryId = categoryId;
                MissingQuantity = missingQuantity;
            }
        }

        public sealed class SheetStatus
        {
            public string SheetId { get; }
            public bool IsReady { get; }
            public long? ReadyMinute { get; }
            public IReadOnlyList<Shortage> Missing { get; }

            internal SheetStatus(string sheetId, long? readyMinute, List<Shortage> missing)
            {
                SheetId = sheetId;
                IsReady = readyMinute.HasValue;
                ReadyMinute = readyMinute;
                Missing = missing.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<SheetStatus> Sheets { get; }
            public bool AllReady { get; }

            internal Report(List<SheetStatus> sheets, bool allReady)
            {
                Sheets = sheets.AsReadOnly();
                AllReady = allReady;
            }
        }

        private sealed class CategoryState
        {
            public long Required { get; }
            public long Received { get; set; }

            public CategoryState(long required)
            {
                Required = required;
            }
        }

        private sealed class SheetState
        {
            public Dictionary<string, CategoryState> Categories { get; } =
                new Dictionary<string, CategoryState>(StringComparer.Ordinal);
            public int UnmetCount { get; set; }
            public long? ReadyMinute { get; set; }
        }

        // All times are continuous simulation minutes (>= 0).
        // Equal-minute receipts preserve input order; output sheets and shortages use ordinal ID order.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Result) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<string> sheets,
            IReadOnlyList<Requirement> requirements,
            IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (sheets == null || requirements == null || receipts == null)
                return (fit, Outcome.InvalidData, null);

            var sheetStates = new Dictionary<string, SheetState>(StringComparer.Ordinal);
            foreach (string sheetId in sheets)
            {
                if (string.IsNullOrWhiteSpace(sheetId) || sheetStates.ContainsKey(sheetId))
                    return (fit, Outcome.InvalidData, null);

                sheetStates.Add(sheetId, new SheetState());
            }

            foreach (Requirement req in requirements)
            {
                if (string.IsNullOrWhiteSpace(req.SheetId) ||
                    string.IsNullOrWhiteSpace(req.CategoryId) ||
                    req.Quantity <= 0 ||
                    !sheetStates.TryGetValue(req.SheetId, out SheetState sheet) ||
                    sheet.Categories.ContainsKey(req.CategoryId))
                    return (fit, Outcome.InvalidData, null);

                sheet.Categories.Add(req.CategoryId, new CategoryState(req.Quantity));
                sheet.UnmetCount++;
            }

            var receiptIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (Receipt receipt in receipts)
            {
                if (string.IsNullOrWhiteSpace(receipt.Id) ||
                    !receiptIds.Add(receipt.Id) ||
                    string.IsNullOrWhiteSpace(receipt.SheetId) ||
                    receipt.Minute < 0 ||
                    receipt.Lines == null ||
                    receipt.Lines.Count == 0 ||
                    !sheetStates.TryGetValue(receipt.SheetId, out SheetState sheet))
                    return (fit, Outcome.InvalidData, null);

                foreach (DeliveryLine line in receipt.Lines)
                {
                    if (string.IsNullOrWhiteSpace(line.CategoryId) ||
                        line.Quantity <= 0 ||
                        !sheet.Categories.ContainsKey(line.CategoryId))
                        return (fit, Outcome.InvalidData, null);
                }
            }

            foreach (SheetState sheet in sheetStates.Values)
            {
                if (sheet.UnmetCount == 0)
                    sheet.ReadyMinute = 0L;
            }

            // LINQ OrderBy is stable, so receipts sharing a minute retain their input event order.
            foreach (Receipt receipt in receipts.OrderBy(r => r.Minute))
            {
                SheetState sheet = sheetStates[receipt.SheetId];
                foreach (DeliveryLine line in receipt.Lines)
                {
                    CategoryState category = sheet.Categories[line.CategoryId];
                    long updated;
                    try
                    {
                        updated = checked(category.Received + line.Quantity);
                    }
                    catch (OverflowException)
                    {
                        return (fit, Outcome.InvalidData, null);
                    }

                    bool wasMet = category.Received >= category.Required;
                    category.Received = updated;
                    if (!wasMet && category.Received >= category.Required)
                        sheet.UnmetCount--;
                }

                if (!sheet.ReadyMinute.HasValue && sheet.UnmetCount == 0)
                    sheet.ReadyMinute = receipt.Minute;
            }

            bool allReady = true;
            var statuses = new List<SheetStatus>(sheetStates.Count);
            foreach (string sheetId in sheetStates.Keys.OrderBy(id => id, StringComparer.Ordinal))
            {
                SheetState sheet = sheetStates[sheetId];
                var missing = new List<Shortage>();
                if (!sheet.ReadyMinute.HasValue)
                {
                    allReady = false;
                    foreach (KeyValuePair<string, CategoryState> entry in
                        sheet.Categories.OrderBy(k => k.Key, StringComparer.Ordinal))
                    {
                        if (entry.Value.Received < entry.Value.Required)
                            missing.Add(new Shortage(entry.Key, entry.Value.Required - entry.Value.Received));
                    }
                }

                statuses.Add(new SheetStatus(sheetId, sheet.ReadyMinute, missing));
            }

            return (fit, allReady ? Outcome.Ready : Outcome.Infeasible, new Report(statuses, allReady));
        }
    }
}
