using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackDepth
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly int DepthMm;

            public Window(string id, int depthMm)
            {
                Id = id;
                DepthMm = depthMm;
            }
        }

        public readonly struct Plan
        {
            public readonly int AddedCount;
            public readonly int FreeMm;
            public readonly Window? FirstRejected;

            internal Plan(int addedCount, int freeMm, Window? firstRejected)
            {
                AddedCount = addedCount;
                FreeMm = freeMm;
                FirstRejected = firstRejected;
            }
        }

        // Compatible with no plan means the existing load already exceeds capacity.
        // A valid plan may add zero windows. Invalid input raises ArgumentException.
        public static (CargoFit.Verdict Status, Plan? LoadingPlan) Evaluate(
            CargoFit.Feature? declared, int capacityMm, int spacerMm,
            IReadOnlyList<Window> loaded, IReadOnlyList<Window> queue)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (capacityMm <= 0) throw new ArgumentOutOfRangeException(nameof(capacityMm));
            if (spacerMm < 0) throw new ArgumentOutOfRangeException(nameof(spacerMm));

            // Validate even the suffix beyond the first rejection.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Validate(loaded, nameof(loaded), ids);
            Validate(queue, nameof(queue), ids);

            long free = capacityMm;
            for (int i = 0; i < loaded.Count; i++)
            {
                if (i > 0) free -= spacerMm;
                free -= loaded[i].DepthMm;
                if (free < 0) return (verdict, null);
            }

            for (int i = 0; i < queue.Count; i++)
            {
                Window next = queue[i];
                long needed = next.DepthMm;
                if (loaded.Count > 0 || i > 0) needed += spacerMm;
                if (needed > free) return (verdict, new Plan(i, (int)free, next));
                free -= needed;
            }
            return (verdict, new Plan(queue.Count, (int)free, null));
        }

        static void Validate(IReadOnlyList<Window> windows, string parameter, HashSet<string> ids)
        {
            if (windows == null) throw new ArgumentNullException(parameter);
            foreach (Window window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || !ids.Add(window.Id))
                    throw new ArgumentException("Window IDs must be nonblank and unique.", parameter);
                if (window.DepthMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Window depth must be positive.");
            }
        }
    }
}
