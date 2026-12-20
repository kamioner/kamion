using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkFillClock
    {
        public readonly struct Window
        {
            public readonly long StartSecond;
            public readonly long EndSecond;
            public readonly long KgPerSecond;

            public Window(long startSecond, long endSecond, long kgPerSecond)
            {
                StartSecond = startSecond;
                EndSecond = endSecond;
                KgPerSecond = kgPerSecond;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidInput, Complete, Incomplete }

        // Ordered, disjoint [start, end) windows. Completion is an absolute simulation
        // second, possibly equal to end. Only a valid calculation reports remaining kg.
        public static (Status State, long? CompletionSecond, long? RemainingKg) Calculate(
            CargoFit.Feature? declared, long targetKg, IReadOnlyList<Window> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (fit != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null);
            if (targetKg <= 0 || windows == null)
                return (Status.InvalidInput, null, null);

            long previousEnd = 0;
            long remaining = targetKg;
            long? completion = null;
            for (int i = 0; i < windows.Count; i++)
            {
                Window w = windows[i];
                if (w.StartSecond < previousEnd || w.EndSecond <= w.StartSecond || w.KgPerSecond < 0)
                    return (Status.InvalidInput, null, null);
                previousEnd = w.EndSecond;

                // Validate the entire schedule even after reaching the target.
                if (completion.HasValue || w.KgPerSecond == 0) continue;
                long duration = w.EndSecond - w.StartSecond;
                long needed = 1 + (remaining - 1) / w.KgPerSecond;
                if (needed <= duration)
                    completion = checked(w.StartSecond + needed);
                else
                    // The product is strictly smaller than remaining.
                    remaining -= checked(duration * w.KgPerSecond);
            }

            if (completion.HasValue) return (Status.Complete, completion, 0L);
            return (Status.Incomplete, null, remaining);
        }
    }
}
