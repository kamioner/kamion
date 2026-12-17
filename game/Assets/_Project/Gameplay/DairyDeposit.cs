using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class DairyDeposit
    {
        public enum Status { Unknown, Incompatible, InvalidInput, ExcessReturns, Success }

        // One aggregate per packaging type. Rates are in grosze per unit.
        public readonly struct Line
        {
            public readonly string TypeId;
            public readonly long Opening, Issued, Returned, RateGrosze;

            public Line(string typeId, long opening, long issued, long returned, long rateGrosze)
            {
                TypeId = typeId;
                Opening = opening;
                Issued = issued;
                Returned = returned;
                RateGrosze = rateGrosze;
            }
        }

        public static (Status Outcome, IReadOnlyDictionary<string, long> Units, long? TotalGrosze)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<Line> lines)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, null, null);
            if (lines == null || lines.Count == 0) return (Status.InvalidInput, null, null);

            var units = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            bool excess = false;
            try
            {
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line.TypeId) || units.ContainsKey(line.TypeId) ||
                        line.Opening < 0 || line.Issued < 0 || line.Returned < 0 || line.RateGrosze < 0)
                        return (Status.InvalidInput, null, null);

                    // Subtract first so a return can offset an otherwise overflowing issue.
                    long remaining = checked(line.Opening - line.Returned + line.Issued);
                    units.Add(line.TypeId, remaining);
                    if (remaining < 0)
                        excess = true; // Keep validating so input errors take precedence in either order.
                    else
                        total = checked(total + remaining * line.RateGrosze);
                }
            }
            catch (OverflowException)
            {
                return (Status.InvalidInput, null, null);
            }

            if (excess) return (Status.ExcessReturns, null, null);
            return (Status.Success, new ReadOnlyDictionary<string, long>(units), total);
        }
    }
}
