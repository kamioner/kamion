namespace Game.Gameplay
{
    public static class FencingPanels
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoLayout, Success }

        public readonly struct Layout
        {
            public readonly int Rows;
            public readonly int Columns;
            public readonly bool Rotated;
            public readonly long Required;
            public readonly long Shortage;

            internal Layout(int rows, int columns, bool rotated, long stock)
            {
                Rows = rows;
                Columns = columns;
                Rotated = rotated;
                // Both factors are positive Int32 values, so their product fits in Int64.
                Required = (long)rows * columns;
                Shortage = stock < Required ? Required - stock : 0;
            }
        }

        // Columns span the platform width. A stock shortage does not invalidate a layout.
        public static (Status Status, Layout? Grid) Plan(
            int widthMm, int heightMm, int panelWidthMm, int panelHeightMm,
            long stock, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (widthMm <= 0 || heightMm <= 0 || panelWidthMm <= 0 || panelHeightMm <= 0 || stock < 0)
                return (Status.InvalidInput, null);

            // Both exact orientations require the same count. Try the preferred one first.
            if (widthMm % panelWidthMm == 0 && heightMm % panelHeightMm == 0)
                return (Status.Success, new Layout(heightMm / panelHeightMm, widthMm / panelWidthMm, false, stock));

            if (widthMm % panelHeightMm == 0 && heightMm % panelWidthMm == 0)
                return (Status.Success, new Layout(heightMm / panelWidthMm, widthMm / panelHeightMm, true, stock));

            return (Status.NoLayout, null);
        }
    }
}
