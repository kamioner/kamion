using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryDockChoice
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

        public sealed class Dock
        {
            public string Id;
            public IReadOnlyList<string> Varieties;
            public long OpenMinute, CloseMinute;
            // Remaining at max(arrival, opening).
            public long QueueMinutes, ServiceMinutes;
        }

        public readonly struct Choice
        {
            public readonly string DockId;
            public readonly long StartMinute, FinishMinute;

            internal Choice(string id, long start, long finish)
            {
                DockId = id;
                StartMinute = start;
                FinishMinute = finish;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Choice? Selection) Choose(
            CargoFit.Feature? declared, long arrivalMinute,
            IReadOnlyList<string> requiredVarieties, IReadOnlyList<Dock> docks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (arrivalMinute < 0 || docks == null || requiredVarieties == null ||
                requiredVarieties.Count == 0 || !TryReadIds(requiredVarieties, out var required))
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Choice? best = null;
            foreach (var dock in docks)
            {
                if (dock == null || !ValidId(dock.Id) || !ids.Add(dock.Id) ||
                    dock.OpenMinute < 0 || dock.CloseMinute <= dock.OpenMinute ||
                    dock.QueueMinutes < 0 || dock.ServiceMinutes <= 0 ||
                    !TryReadIds(dock.Varieties, out var supported))
                    return (fit, Outcome.InvalidData, null);

                long ready = Math.Max(arrivalMinute, dock.OpenMinute);
                if (dock.QueueMinutes > long.MaxValue - ready - dock.ServiceMinutes)
                    return (fit, Outcome.InvalidData, null);

                if (!required.IsSubsetOf(supported)) continue;
                long start = ready + dock.QueueMinutes;
                long finish = start + dock.ServiceMinutes;
                if (finish > dock.CloseMinute) continue;

                if (!best.HasValue || finish < best.Value.FinishMinute ||
                    (finish == best.Value.FinishMinute &&
                     string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Choice(dock.Id, start, finish);
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool TryReadIds(IReadOnlyList<string> values, out HashSet<string> ids)
        {
            ids = new HashSet<string>(StringComparer.Ordinal);
            if (values == null) return false;
            foreach (string value in values)
                if (!ValidId(value) || !ids.Add(value)) return false;
            return true;
        }
    }
}
