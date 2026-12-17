namespace Game.Gameplay
{
    public static class BayRouteCoverage
    {
        /// <summary>Longest confirmed run of stops without a fitting bay.
        /// Indices are zero-based and inclusive, both -1 for no run.
        /// Empty catalogs count as misses. Null or malformed catalogs break
        /// the run and mark the result incomplete. All dimensions in metres.</summary>
        public static (int Length, int StartIndex, int EndIndex, bool IsComplete) Evaluate(
            (double Length, double Width)[][] stops, double truckLength, double truckWidth, double margin)
        {
            if (stops == null || !ValidSize(truckLength, truckWidth) || margin < 0
                || !double.IsFinite(truckLength + margin) || !double.IsFinite(truckWidth + margin))
                return (0, -1, -1, false);

            int run = 0, longest = 0, start = -1, end = -1;
            bool complete = true;
            for (int i = 0; i < stops.Length; i++)
            {
                var bays = stops[i];
                bool known = bays != null;
                bool fits = false;
                if (known)
                {
                    foreach (var bay in bays)
                    {
                        if (!ValidSize(bay.Length, bay.Width))
                        {
                            known = false;
                            break;
                        }
                        fits |= TruckBayFit.Fits(bay.Length, bay.Width, truckLength, truckWidth, margin);
                    }
                }

                complete &= known;
                run = known && !fits ? run + 1 : 0;
                if (run > longest)
                {
                    longest = run;
                    start = i - run + 1;
                    end = i;
                }
            }
            return (longest, start, end, complete);
        }

        static bool ValidSize(double length, double width) =>
            length > 0 && width > 0 && double.IsFinite(length) && double.IsFinite(width);
    }
}
