namespace Game.Gameplay
{
    public static class RinkDeck
    {
        public enum Status { Unknown, Incompatible, InvalidDimensions, Overflow, Ready }

        public readonly struct Plan
        {
            public readonly int Rows;
            public readonly int Columns;
            public readonly bool Rotated;
            public readonly long Panels;
            public readonly long WasteMm2;

            internal Plan(int rows, int columns, bool rotated, long wasteMm2)
            {
                Rows = rows;
                Columns = columns;
                Rotated = rotated;
                Panels = (long)rows * columns;
                WasteMm2 = wasteMm2;
            }
        }

        // Columns span the width. Each cell consumes one full panel, including edge cuts.
        public static (Status Status, Plan? Layout) Calculate(CargoFit.Feature? declared,
            int widthMm, int lengthMm, int panelWidthMm, int panelLengthMm, bool allowRotation)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (widthMm <= 0 || lengthMm <= 0 || panelWidthMm <= 0 || panelLengthMm <= 0)
                return (Status.InvalidDimensions, null);

            int rows = Ceil(lengthMm, panelLengthMm);
            int columns = Ceil(widthMm, panelWidthMm);
            bool rotated = false;
            if (allowRotation)
            {
                int turnedRows = Ceil(lengthMm, panelWidthMm);
                int turnedColumns = Ceil(widthMm, panelLengthMm);
                if ((long)turnedRows * turnedColumns < (long)rows * columns)
                {
                    rows = turnedRows;
                    columns = turnedColumns;
                    rotated = true;
                }
            }

            // Each covered side is less than twice int.MaxValue. Subtract before narrowing.
            long coveredWidth = (long)columns * (rotated ? panelLengthMm : panelWidthMm);
            long coveredLength = (long)rows * (rotated ? panelWidthMm : panelLengthMm);
            ulong waste = (ulong)coveredWidth * (ulong)coveredLength - (ulong)widthMm * (ulong)lengthMm;
            if (waste > long.MaxValue) return (Status.Overflow, null);
            return (Status.Ready, new Plan(rows, columns, rotated, (long)waste));
        }

        private static int Ceil(int size, int step) => 1 + (size - 1) / step;
    }
}
