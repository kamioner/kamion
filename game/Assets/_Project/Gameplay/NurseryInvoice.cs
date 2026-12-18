using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryInvoice
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Overflow, Success }

        public readonly struct Line
        {
            public readonly long AcceptedUnits;
            public readonly long GroszPerThousand;

            public Line(long acceptedUnits, long groszPerThousand)
            {
                AcceptedUnits = acceptedUnits;
                GroszPerThousand = groszPerThousand;
            }
        }

        public static (Status Status, long? TotalGrosz) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Line> lines)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (lines == null) return (Status.InvalidInput, null);
            if (lines.Count == 0) return (Status.NoSolution, null);

            for (int i = 0; i < lines.Count; i++)
                if (lines[i].AcceptedUnits < 0 || lines[i].GroszPerThousand < 0)
                    return (Status.InvalidInput, null);

            // Integer thousandths stay exact even when the numerator exceeds Int64.
            decimal thousandths = 0;
            try
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    var line = lines[i];
                    thousandths += (decimal)line.AcceptedUnits * line.GroszPerThousand;
                }

                decimal rounded = Math.Round(thousandths / 1000m, MidpointRounding.AwayFromZero);
                return (Status.Success, (long)rounded);
            }
            catch (OverflowException)
            {
                return (Status.Overflow, null);
            }
        }
    }
}
