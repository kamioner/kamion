using System;

namespace Game.Gameplay
{
    public static class CulletPartition
    {
        public enum Status { Blocked, InvalidData, Infeasible, Loaded }

        public readonly struct Load
        {
            public readonly string ChamberId;
            public readonly string ColorId;
            public readonly long TakenG;
            public readonly long RemainingG;

            internal Load((string Id, long CapacityG) chamber, (string Id, long MassG) color)
            {
                ChamberId = chamber.Id;
                ColorId = color.Id;
                TakenG = Math.Min(chamber.CapacityG, color.MassG);
                RemainingG = color.MassG - TakenG;
            }
        }

        public readonly struct Plan
        {
            public readonly Load First;
            public readonly Load Second;
            public readonly long TotalG;

            internal Plan(Load first, Load second)
            {
                First = first;
                Second = second;
                TotalG = checked(first.TakenG + second.TakenG);
            }
        }

        // Loads follow the supplied chamber order. Both colors must contribute.
        public static (CargoFit.Verdict Fit, Status State, Plan? Result) Solve(
            CargoFit.Feature? declared,
            (string Id, long CapacityG) first, (string Id, long CapacityG) second,
            (string Id, long MassG) a, (string Id, long MassG) b)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            if (!ValidPair(first, second) || !ValidPair(a, b))
                return (fit, Status.InvalidData, null);
            if (first.CapacityG == 0 || second.CapacityG == 0 || a.MassG == 0 || b.MassG == 0)
                return (fit, Status.Infeasible, null);

            try
            {
                var direct = new Plan(new Load(first, a), new Load(second, b));
                var swapped = new Plan(new Load(first, b), new Load(second, a));
                bool directWinsTie = (string.CompareOrdinal(first.Id, second.Id) < 0)
                                  == (string.CompareOrdinal(a.Id, b.Id) < 0);
                bool useDirect = direct.TotalG > swapped.TotalG ||
                                 (direct.TotalG == swapped.TotalG && directWinsTie);
                return (fit, Status.Loaded, useDirect ? direct : swapped);
            }
            catch (OverflowException)
            {
                // An overflowing candidate necessarily beats any representable total.
                return (fit, Status.InvalidData, null);
            }
        }

        static bool ValidPair((string Id, long G) x, (string Id, long G) y)
        {
            return !string.IsNullOrWhiteSpace(x.Id) && !string.IsNullOrWhiteSpace(y.Id)
                && x.Id != y.Id && x.G >= 0 && y.G >= 0;
        }
    }
}
