using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaLaneLabel
    {
        public sealed class EndReport
        {
            public IReadOnlyList<int> Missing { get; }
            public IReadOnlyList<int> Surplus { get; }
            public IReadOnlyList<int> Inactive { get; }

            // One entry per piece. Inactive pieces are reported separately from active duplicates.
            internal EndReport(SortedSet<int> active, IReadOnlyList<int> labels)
            {
                var missing = new SortedSet<int>(active);
                var surplus = new List<int>();
                var inactive = new List<int>();
                foreach (int number in labels)
                {
                    if (number <= 0) throw new ArgumentOutOfRangeException(nameof(labels));
                    if (!active.Contains(number)) inactive.Add(number);
                    else if (!missing.Remove(number)) surplus.Add(number);
                }
                surplus.Sort();
                inactive.Sort();
                Missing = new List<int>(missing).AsReadOnly();
                Surplus = surplus.AsReadOnly();
                Inactive = inactive.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public EndReport Start { get; }
            public EndReport Finish { get; }
            public IReadOnlyList<int> IncompleteLanes { get; }
            public bool CanMarkAll => IncompleteLanes.Count == 0;

            internal Report(EndReport start, EndReport finish)
            {
                Start = start;
                Finish = finish;
                var incomplete = new SortedSet<int>(start.Missing);
                incomplete.UnionWith(finish.Missing);
                IncompleteLanes = new List<int>(incomplete).AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<int> activeLanes,
            IReadOnlyList<int> start, IReadOnlyList<int> finish)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (activeLanes == null) throw new ArgumentNullException(nameof(activeLanes));
            if (start == null) throw new ArgumentNullException(nameof(start));
            if (finish == null) throw new ArgumentNullException(nameof(finish));
            var active = new SortedSet<int>();
            foreach (int number in activeLanes)
            {
                if (number <= 0) throw new ArgumentOutOfRangeException(nameof(activeLanes));
                if (!active.Add(number))
                    throw new ArgumentException("Duplicate lane number.", nameof(activeLanes));
            }

            return (fit.Status, new Report(new EndReport(active, start), new EndReport(active, finish)));
        }
    }
}
