using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LongestBreakReturn
    {
        /// <summary>Distinct returns after the longest gap, in DeliveryAfterGap.Find report order.</summary>
        public static IReadOnlyList<DeliveryAfterGap> Find(IReadOnlyList<DeliveryAfterGap> report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (report.Count == 0) return Array.Empty<DeliveryAfterGap>();

            int longest = report[0].GapDays;
            for (int i = 1; i < report.Count; i++)
                longest = Math.Max(longest, report[i].GapDays);

            var seen = new HashSet<Guid>();
            var returns = new List<DeliveryAfterGap>();
            foreach (var row in report)
            {
                if (row.GapDays == longest && seen.Add(row.DeliveryId))
                    returns.Add(row);
            }
            return returns.AsReadOnly();
        }
    }
}
