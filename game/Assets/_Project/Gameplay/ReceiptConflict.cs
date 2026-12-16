using System;
using System.Collections.Generic;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Gameplay
{
    public readonly struct ReceiptConflict
    {
        public readonly int OriginalIndex;
        public readonly CashEvent Original;
        public readonly int VariantIndex;
        public readonly CashEvent Variant;

        public bool AmountChanged => Original.SignedPln != Variant.SignedPln;
        public bool TimeChanged => Original.SimulationTime != Variant.SimulationTime;
        public int OriginalDayIndex => Original.SimulationTime.Days;
        public int VariantDayIndex => Variant.SimulationTime.Days;
        public bool DayChanged => OriginalDayIndex != VariantDayIndex;

        private ReceiptConflict(int originalIndex, CashEvent original, int variantIndex, CashEvent variant)
        {
            OriginalIndex = originalIndex;
            Original = original;
            VariantIndex = variantIndex;
            Variant = variant;
        }

        /// <summary>
        /// Scan one company's original journal before Audit. Compare each distinct variant
        /// once against the first occurrence in input order. Indices are zero-based.
        /// </summary>
        public static IReadOnlyList<ReceiptConflict> Find(IEnumerable<CashEvent> events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));

            var first = new Dictionary<Guid, (int Index, CashEvent Event)>();
            var seen = new HashSet<(Guid, TimeSpan, decimal)>();
            var conflicts = new List<ReceiptConflict>();
            int index = 0;
            foreach (var item in events)
            {
                if (item.Id == Guid.Empty) throw new ArgumentException("Missing cash event ID.", nameof(events));
                int current = index++;
                if (!seen.Add((item.Id, item.SimulationTime, item.SignedPln))) continue;

                if (first.TryGetValue(item.Id, out var original))
                    conflicts.Add(new ReceiptConflict(original.Index, original.Event, current, item));
                else
                    first.Add(item.Id, (current, item));
            }
            return conflicts.AsReadOnly();
        }
    }
}
