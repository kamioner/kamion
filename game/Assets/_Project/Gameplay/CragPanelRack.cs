using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragPanelRack
    {
        public enum Outcome { Blocked, InvalidData, Complete, Shortage }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyDictionary<string, string> SlotByPanel { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                Dictionary<string, string> map = null, List<string> missing = null)
            {
                Verdict = verdict;
                Status = status;
                SlotByPanel = map;
                Missing = missing;
            }
        }

        // One free slot per panel. Only Complete and Shortage carry a plan.
        public static Result Plan(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, int ThicknessMm)> panels,
            IReadOnlyList<(string Id, int WidthMm)> slots, int guardPerSideMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked);

            if (guardPerSideMm < 0 || !Valid(panels) || !Valid(slots))
                return new Result(verdict, Outcome.InvalidData);

            var ordered = new List<(string Id, int ThicknessMm)>(panels);
            var free = new List<(string Id, int WidthMm)>(slots);
            ordered.Sort((a, b) => a.ThicknessMm != b.ThicknessMm
                ? b.ThicknessMm.CompareTo(a.ThicknessMm) : string.CompareOrdinal(a.Id, b.Id));
            free.Sort((a, b) => a.WidthMm != b.WidthMm
                ? a.WidthMm.CompareTo(b.WidthMm) : string.CompareOrdinal(a.Id, b.Id));

            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            var missing = new List<string>();
            foreach (var panel in ordered)
            {
                long requiredMm = panel.ThicknessMm + 2L * guardPerSideMm;
                int index = free.FindIndex(slot => slot.WidthMm >= requiredMm);
                if (index < 0)
                {
                    missing.Add(panel.Id);
                    continue;
                }

                map.Add(panel.Id, free[index].Id);
                free.RemoveAt(index);
            }

            return new Result(verdict, missing.Count == 0 ? Outcome.Complete : Outcome.Shortage,
                map, missing);
        }

        private static bool Valid(IReadOnlyList<(string Id, int SizeMm)> items)
        {
            if (items == null) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
                if (string.IsNullOrWhiteSpace(item.Id) || item.SizeMm <= 0 || !ids.Add(item.Id))
                    return false;
            return true;
        }
    }
}
