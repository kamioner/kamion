using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourFeet
    {
        public readonly struct Panel
        {
            public readonly string Id, Start, End;

            public Panel(string id, string start, string end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> Conflicts { get; }
            public int? FootCount { get; }

            internal Result(int count, List<string> conflicts)
            {
                Conflicts = conflicts.AsReadOnly();
                if (conflicts.Count == 0) FootCount = count;
            }
        }

        // Invalid definitions throw. A valid but infeasible layout reports all overloaded ends.
        public static (CargoFit.Verdict Status, Result Operation) Count(
            IReadOnlyList<Panel> panels, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (panels == null) throw new ArgumentNullException(nameof(panels));
            if (panels.Count < 0) throw new ArgumentOutOfRangeException(nameof(panels));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var spans = new HashSet<(string, string)>();
            var ends = new HashSet<string>(StringComparer.Ordinal);
            var shared = new HashSet<string>(StringComparer.Ordinal);
            var conflicts = new SortedSet<string>(StringComparer.Ordinal);

            void Attach(string end)
            {
                if (!ends.Add(end) && !shared.Add(end)) conflicts.Add(end);
            }

            foreach (var panel in panels)
            {
                if (!ValidId(panel.Id) || !ValidId(panel.Start) || !ValidId(panel.End))
                    throw new ArgumentException("Invalid panel or endpoint ID.", nameof(panels));
                if (!ids.Add(panel.Id))
                    throw new ArgumentException("Duplicate panel ID.", nameof(panels));

                int order = string.CompareOrdinal(panel.Start, panel.End);
                if (order == 0)
                    throw new ArgumentException("Self-loop.", nameof(panels));
                if (!spans.Add(order < 0 ? (panel.Start, panel.End) : (panel.End, panel.Start)))
                    throw new ArgumentException("Duplicate span.", nameof(panels));

                Attach(panel.Start);
                Attach(panel.End);
            }

            return (status, new Result(ends.Count, new List<string>(conflicts)));
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
