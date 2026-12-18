using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoPressDiversion
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoRoute, Selected }

        public readonly struct Press
        {
            public readonly string Id;
            public readonly bool Open;
            public readonly IReadOnlyList<string> VarietyIds;
            public readonly long CapacityKg, GroszPerKg, TravelGrosz;

            public Press(string id, bool open, IReadOnlyList<string> varietyIds,
                long capacityKg, long groszPerKg, long travelGrosz)
            {
                Id = id;
                Open = open;
                VarietyIds = varietyIds;
                CapacityKg = capacityKg;
                GroszPerKg = groszPerKg;
                TravelGrosz = travelGrosz;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string PressId;
            public readonly long NetGrosz;

            internal Result(Outcome status, string pressId = null, long netGrosz = 0)
            {
                Status = status;
                PressId = pressId;
                NetGrosz = netGrosz;
            }
        }

        // The entire rejected lot must go to one press. Break-even is acceptable.
        public static Result Choose(CargoFit.Feature? declared, string varietyId,
            long lotKg, IReadOnlyList<Press> presses)
        {
            switch (CargoFit.Check(CargoFit.Feature.Pallets, declared).Status)
            {
                case CargoFit.Verdict.Compatible: break;
                case CargoFit.Verdict.Incompatible: return new Result(Outcome.Incompatible);
                default: return new Result(Outcome.Unknown);
            }

            if (string.IsNullOrWhiteSpace(varietyId) || lotKg <= 0 || presses == null)
                return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var varieties = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Outcome.NoRoute);
            foreach (var press in presses)
            {
                if (string.IsNullOrWhiteSpace(press.Id) || !ids.Add(press.Id) ||
                    press.CapacityKg < 0 || press.GroszPerKg < 0 || press.TravelGrosz < 0 ||
                    press.VarietyIds == null)
                    return new Result(Outcome.InvalidData);

                varieties.Clear();
                foreach (string id in press.VarietyIds)
                    if (string.IsNullOrWhiteSpace(id) || !varieties.Add(id))
                        return new Result(Outcome.InvalidData);

                if (!press.Open || press.CapacityKg < lotKg || !varieties.Contains(varietyId))
                    continue;

                if (press.GroszPerKg > long.MaxValue / lotKg)
                    return new Result(Outcome.InvalidData);

                long net = lotKg * press.GroszPerKg - press.TravelGrosz;
                if (net > best.NetGrosz || (net == best.NetGrosz &&
                    (best.PressId == null || string.CompareOrdinal(press.Id, best.PressId) < 0)))
                    best = new Result(Outcome.Selected, press.Id, net);
            }
            return best;
        }
    }
}
