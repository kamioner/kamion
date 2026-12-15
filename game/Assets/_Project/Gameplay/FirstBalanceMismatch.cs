using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FirstBalanceMismatch
    {
        /// <summary>Returns the first unbalanced day in chronological Audit order, or null.</summary>
        public static CashReconciliation.Day Find(IReadOnlyList<CashReconciliation.Day> audit)
        {
            if (audit == null) throw new ArgumentNullException(nameof(audit));

            for (int i = 0; i < audit.Count; i++)
            {
                var day = audit[i];
                if (day.DifferencePln != 0m) return day;
            }
            return null;
        }
    }
}
