using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletRedirect
    {
        public enum Status { CargoBlocked, InvalidData, Infeasible, Selected }

        public sealed class Plant
        {
            public string Id;
            public IReadOnlyList<string> ColorIds;
            public long CapacityG;
            public long TravelMinutes, WaitMinutes, UnloadMinutes;
            public long OpenMinute, CloseMinute;
            public long PayoutGr, DetourCostGr;
        }

        public readonly struct Plan
        {
            public readonly string PlantId;
            public readonly long ArrivalMinute, StartMinute, EndMinute, NetGr;

            internal Plan(Plant plant, long arrival, long start, long end)
            {
                PlantId = plant.Id;
                ArrivalMinute = arrival;
                StartMinute = start;
                EndMinute = end;
                NetGr = plant.PayoutGr - plant.DetourCostGr;
            }

            internal bool Beats(Plan other) =>
                NetGr != other.NetGr ? NetGr > other.NetGr :
                EndMinute != other.EndMinute ? EndMinute < other.EndMinute :
                string.CompareOrdinal(PlantId, other.PlantId) < 0;
        }

        // WaitMinutes is queue time after opening. Only unloading must fit [open, close).
        public static (CargoFit.Verdict Fit, Status State, Plan? Result) Choose(
            CargoFit.Feature? declared, string refusedId, string colorId, long massG,
            long refusalMinute, IReadOnlyList<Plant> plants)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null);

            if (!ValidId(refusedId) || !ValidId(colorId) || massG <= 0 ||
                refusalMinute < 0 || plants == null)
                return (fit, Status.InvalidData, null);

            Plan? best = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var colors = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in plants)
            {
                if (p == null || !ValidId(p.Id) || !ids.Add(p.Id) || p.ColorIds == null ||
                    p.CapacityG < 0 || p.TravelMinutes < 0 || p.WaitMinutes < 0 ||
                    p.UnloadMinutes <= 0 || p.OpenMinute < 0 || p.CloseMinute <= p.OpenMinute ||
                    p.PayoutGr < 0 || p.DetourCostGr < 0)
                    return (fit, Status.InvalidData, null);

                colors.Clear();
                foreach (string color in p.ColorIds)
                    if (!ValidId(color) || !colors.Add(color))
                        return (fit, Status.InvalidData, null);

                long arrival, start, end;
                try
                {
                    arrival = checked(refusalMinute + p.TravelMinutes);
                    start = checked(Math.Max(arrival, p.OpenMinute) + p.WaitMinutes);
                    end = checked(start + p.UnloadMinutes);
                }
                catch (OverflowException)
                {
                    return (fit, Status.InvalidData, null);
                }

                if (p.Id == refusedId || !colors.Contains(colorId) || massG > p.CapacityG ||
                    end > p.CloseMinute)
                    continue;

                var candidate = new Plan(p, arrival, start, end);
                if (!best.HasValue || candidate.Beats(best.Value))
                    best = candidate;
            }

            return (fit, best.HasValue ? Status.Selected : Status.Infeasible, best);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
