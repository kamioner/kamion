using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryRack
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Fits, NoSolution }

        public readonly struct Level
        {
            // One maximum plant height per tray, in millimetres.
            public readonly IReadOnlyList<long> TrayHeightsMm;
            public readonly long ShelfMm;
            public readonly long ClearanceMm;

            public Level(IReadOnlyList<long> trayHeightsMm, long shelfMm, long clearanceMm)
            {
                TrayHeightsMm = trayHeightsMm;
                ShelfMm = shelfMm;
                ClearanceMm = clearanceMm;
            }
        }

        // Levels are numbered from 1, bottom up. Total includes levels after the first excess.
        public static (Status Outcome, long? TotalMm, int? FirstOverLimitLevel) Check(
            CargoFit.Feature? declared, long limitMm, IReadOnlyList<Level> levels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);

            if (limitMm <= 0 || levels == null || levels.Count == 0)
                return (Status.InvalidInput, null, null);

            long total = 0;
            int? first = null;
            for (int i = 0; i < levels.Count; i++)
            {
                Level level = levels[i];
                var trays = level.TrayHeightsMm;
                if (trays == null || trays.Count == 0 || level.ShelfMm < 0 || level.ClearanceMm < 0)
                    return (Status.InvalidInput, null, null);

                long tallest = 0;
                for (int j = 0; j < trays.Count; j++)
                {
                    long height = trays[j];
                    if (height <= 0)
                        return (Status.InvalidInput, null, null);
                    if (height > tallest)
                        tallest = height;
                }

                try
                {
                    total = checked(total + tallest + level.ShelfMm + level.ClearanceMm);
                }
                catch (System.OverflowException)
                {
                    return (Status.InvalidInput, null, null);
                }

                if (total > limitMm && !first.HasValue)
                    first = i + 1;
            }

            return (first.HasValue ? Status.NoSolution : Status.Fits, total, first);
        }
    }
}
