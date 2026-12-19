using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourRepair
    {
        public readonly struct Point
        {
            public readonly string Id;
            public readonly bool Required;

            public Point(string id, bool required)
            {
                Id = id;
                Required = required;
            }
        }

        public readonly struct Inspection
        {
            public readonly string PanelId;
            public readonly string PointId;
            public readonly bool Defect;

            public Inspection(string panelId, string pointId, bool defect)
            {
                PanelId = panelId;
                PointId = pointId;
                Defect = defect;
            }
        }

        public sealed class Groups
        {
            public IReadOnlyList<string> Ready { get; }
            public IReadOnlyList<string> Repair { get; }
            public IReadOnlyList<string> Recheck { get; }

            internal Groups(List<string> ready, List<string> repair, List<string> recheck)
            {
                Ready = ready.AsReadOnly();
                Repair = repair.AsReadOnly();
                Recheck = recheck.AsReadOnly();
            }
        }

        private sealed class Panel
        {
            public readonly HashSet<string> CheckedRequired = new HashSet<string>(StringComparer.Ordinal);
            public bool HasDefect;
        }

        // Repeated inspections are events. Only a separate repair can clear a defect.
        public static (CargoFit.Verdict Status, Groups Result) Sort(
            CargoFit.Feature? declared, IEnumerable<string> panelIds,
            IEnumerable<Point> points, IEnumerable<Inspection> inspections)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (panelIds == null) throw new ArgumentNullException(nameof(panelIds));
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (inspections == null) throw new ArgumentNullException(nameof(inspections));

            var panels = new SortedDictionary<string, Panel>(StringComparer.Ordinal);
            foreach (string id in panelIds)
            {
                ValidateId(id, nameof(panelIds));
                panels.Add(id, new Panel());
            }

            var checklist = new Dictionary<string, bool>(StringComparer.Ordinal);
            int requiredCount = 0;
            foreach (var point in points)
            {
                ValidateId(point.Id, nameof(points));
                checklist.Add(point.Id, point.Required);
                if (point.Required) requiredCount = checked(requiredCount + 1);
            }
            if (requiredCount == 0)
                throw new ArgumentException("At least one mandatory inspection is required.", nameof(points));

            foreach (var entry in inspections)
            {
                ValidateId(entry.PanelId, nameof(inspections));
                ValidateId(entry.PointId, nameof(inspections));
                if (!panels.TryGetValue(entry.PanelId, out var panel))
                    throw new ArgumentException("Unknown panel.", nameof(inspections));
                if (!checklist.TryGetValue(entry.PointId, out bool required))
                    throw new ArgumentException("Unknown inspection point.", nameof(inspections));

                panel.HasDefect |= entry.Defect;
                if (required) panel.CheckedRequired.Add(entry.PointId);
            }

            var ready = new List<string>();
            var repair = new List<string>();
            var recheck = new List<string>();
            foreach (var pair in panels)
            {
                if (pair.Value.HasDefect) repair.Add(pair.Key);
                else if (pair.Value.CheckedRequired.Count == requiredCount) ready.Add(pair.Key);
                else recheck.Add(pair.Key);
            }
            return (fit.Status, new Groups(ready, repair, recheck));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.", parameter);
        }
    }
}
