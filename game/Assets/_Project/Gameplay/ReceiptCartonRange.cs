using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptCartonRange
    {
        public readonly struct Interval
        {
            public readonly long First;
            public readonly long Last;

            public Interval(long first, long last)
            {
                First = first;
                Last = last;
            }

            internal bool Valid => First >= 0 && First <= Last;
        }

        // Both endpoints are included. Only Compatible carries a computed result.
        public static (CargoFit.Verdict Status, IReadOnlyList<Interval> Missing,
            IReadOnlyList<Interval> OutsidePlan) Check(CargoFit.Feature? declared,
            Interval plan, IReadOnlyList<Interval> received)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Interval>(), Array.Empty<Interval>());

            if (!plan.Valid) throw new ArgumentOutOfRangeException(nameof(plan));
            if (received == null) throw new ArgumentNullException(nameof(received));

            var sorted = new List<Interval>(received.Count);
            foreach (var item in received)
            {
                if (!item.Valid) throw new ArgumentOutOfRangeException(nameof(received));
                sorted.Add(item);
            }
            sorted.Sort((a, b) => a.First.CompareTo(b.First));

            var missing = new List<Interval>();
            var outside = new List<Interval>();
            long next = plan.First;
            bool complete = false;
            int i = 0;
            while (i < sorted.Count)
            {
                var current = sorted[i++];
                long end = current.Last;
                // Subtract from a nonnegative start to avoid incrementing long.MaxValue.
                while (i < sorted.Count && sorted[i].First - 1 <= end)
                    end = Math.Max(end, sorted[i++].Last);

                if (current.First < plan.First)
                    outside.Add(new Interval(current.First, Math.Min(end, plan.First - 1)));
                if (end > plan.Last)
                    outside.Add(new Interval(Math.Max(current.First, plan.Last + 1), end));

                if (end < plan.First || current.First > plan.Last) continue;
                if (current.First > next)
                    missing.Add(new Interval(next, current.First - 1));
                if (end >= plan.Last) complete = true;
                else next = end + 1;
            }
            if (!complete) missing.Add(new Interval(next, plan.Last));
            return (status, missing.AsReadOnly(), outside.AsReadOnly());
        }
    }
}
