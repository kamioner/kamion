using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackBalance
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long Grams;

            public Window(string id, long grams) => (Id, Grams) = (id, grams);
        }

        public readonly struct Side
        {
            public readonly long LoadedGrams;
            public readonly long LimitGrams;

            public Side(long loadedGrams, long limitGrams) =>
                (LoadedGrams, LimitGrams) = (loadedGrams, limitGrams);
        }

        public readonly struct Plan
        {
            // Queue indices [0, Cut) go left, [Cut, Count) go right.
            public readonly int Cut;
            public readonly long LeftGrams;
            public readonly long RightGrams;
            public long DifferenceGrams => Math.Abs(LeftGrams - RightGrams);

            internal Plan(int cut, long left, long right) =>
                (Cut, LeftGrams, RightGrams) = (cut, left, right);
        }

        // Invalid data throws ArgumentException. An already overloaded side
        // is a valid observation, but no additional placement can fix it.
        public static (CargoFit.Verdict Verdict, Plan? Best) Find(
            CargoFit.Feature? declared, Side left, Side right, IReadOnlyList<Window> queue)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (left.LoadedGrams < 0 || left.LimitGrams < 0)
                throw new ArgumentOutOfRangeException(nameof(left));
            if (right.LoadedGrams < 0 || right.LimitGrams < 0)
                throw new ArgumentOutOfRangeException(nameof(right));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            // Even int.MaxValue windows of long.MaxValue grams fit exactly
            // in decimal. Only feasible side totals are narrowed to long.
            decimal rightMass = right.LoadedGrams;
            for (int i = 0; i < queue.Count; i++)
            {
                Window window = queue[i];
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id))
                    throw new ArgumentException("Expected unique, nonblank window IDs.", nameof(queue));
                if (window.Grams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(queue), "Window mass must be positive.");
                rightMass += window.Grams;
            }

            decimal leftMass = left.LoadedGrams;
            Plan? best = null;
            for (int cut = 0; leftMass <= left.LimitGrams; cut++)
            {
                if (rightMass <= right.LimitGrams)
                {
                    var candidate = new Plan(cut, (long)leftMass, (long)rightMass);
                    if (!best.HasValue || candidate.DifferenceGrams < best.Value.DifferenceGrams)
                        best = candidate;
                }

                if (cut == queue.Count) break;
                long grams = queue[cut].Grams;
                leftMass += grams;
                rightMass -= grams;
            }
            return (verdict, best);
        }
    }
}
