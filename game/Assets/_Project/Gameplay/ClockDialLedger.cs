using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class ClockDialLedger
    {
        public readonly struct Entry
        {
            public readonly string InvoiceId, TowerId, StageId;
            public readonly long Grosze;
            public readonly long? PaidMinute;

            // Null marks an invoiced stage without payment confirmation.
            public Entry(string invoiceId, string towerId, string stageId, long grosze, long? paidMinute)
            {
                InvoiceId = invoiceId;
                TowerId = towerId;
                StageId = stageId;
                Grosze = grosze;
                PaidMinute = paidMinute;
            }
        }

        public sealed class Report
        {
            public long Day { get; }
            public string TowerId { get; }
            public long TotalGrosze { get; }
            public IReadOnlyList<Entry> Payments { get; }

            internal Report(long day, string towerId, long total, List<Entry> payments)
            {
                Day = day;
                TowerId = towerId;
                TotalGrosze = total;
                Payments = payments.AsReadOnly();
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Supply the complete history across days. Minute zero is midnight of day zero.
        // Invalid history throws ArgumentException. An unrepresentable total throws OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Report> Reports) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Entry> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);
            if (history == null) throw new ArgumentNullException(nameof(history));

            var invoices = new Dictionary<string, Entry>(StringComparer.Ordinal);
            foreach (var entry in history)
            {
                if (!ValidId(entry.InvoiceId) || !ValidId(entry.TowerId) || !ValidId(entry.StageId)
                    || entry.Grosze <= 0 || entry.PaidMinute < 0)
                    throw new ArgumentException("Invalid invoice data.", nameof(history));

                if (invoices.TryGetValue(entry.InvoiceId, out var previous))
                {
                    if (previous.Grosze != entry.Grosze || previous.TowerId != entry.TowerId
                        || previous.StageId != entry.StageId)
                        throw new ArgumentException("Conflicting invoice data.", nameof(history));

                    if (!entry.PaidMinute.HasValue || previous.PaidMinute <= entry.PaidMinute)
                        continue;
                }
                invoices[entry.InvoiceId] = entry;
            }

            const int minutesPerDay = 24 * 60;
            var groups = invoices.Values.Where(e => e.PaidMinute.HasValue)
                .OrderBy(e => e.PaidMinute)
                .ThenBy(e => e.InvoiceId, StringComparer.Ordinal)
                .GroupBy(e => (Day: e.PaidMinute.Value / minutesPerDay, Tower: e.TowerId));

            // GroupBy preserves first appearance and payment order inside each group.
            var reports = new List<Report>();
            foreach (var group in groups)
            {
                long total = 0;
                foreach (var payment in group)
                    total = checked(total + payment.Grosze);
                reports.Add(new Report(group.Key.Day, group.Key.Tower, total, group.ToList()));
            }
            return (fit.Status, reports.AsReadOnly());
        }
    }
}
