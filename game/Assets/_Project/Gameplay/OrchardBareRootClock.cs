using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardBareRootClock
    {
        public readonly struct Change
        {
            public readonly long Minute;
            public readonly bool Uncover;

            public Change(long minute, bool uncover)
            {
                Minute = minute;
                Uncover = uncover;
            }
        }

        public enum Status { NotEvaluated, InvalidData, WithinLimit, LimitExceeded }

        // Continuous simulation minutes. Equal timestamps follow input order.
        // FirstOverLimitMinute marks the end of the first full excess minute.
        public static (CargoFit.Verdict Fit, Status State, long? ExposedMinutes, long? FirstOverLimitMinute)
            Evaluate(CargoFit.Feature? declared, IReadOnlyList<Change> changes,
                long receiptMinute, long limitMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.NotEvaluated, null, null);
            if (changes == null || receiptMinute < 0 || limitMinutes < 0)
                return (fit, Status.InvalidData, null, null);

            bool exposed = false;
            long previous = 0;
            long total = 0;
            long? first = null;
            foreach (var change in changes)
            {
                if (change.Minute < previous || change.Minute > receiptMinute || change.Uncover == exposed)
                    return (fit, Status.InvalidData, null, null);

                if (exposed) CountUntil(change.Minute);
                previous = change.Minute;
                exposed = change.Uncover;
            }
            if (exposed) CountUntil(receiptMinute);
            return (fit, first.HasValue ? Status.LimitExceeded : Status.WithinLimit, total, first);

            void CountUntil(long end)
            {
                // Disjoint intervals ensure total <= end. Add one only when it fits.
                long duration = end - previous;
                if (!first.HasValue && duration > limitMinutes - total)
                    first = checked(previous + (limitMinutes - total) + 1);
                total = checked(total + duration);
            }
        }
    }
}
