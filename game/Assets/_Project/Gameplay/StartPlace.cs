using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Which region scene the main menu loads. Pure, tested by tools/loop-runner.</summary>
    public static class StartPlace
    {
        /// <summary>First candidate that can start, null = none. Empty candidates are skipped.</summary>
        public static string First(IEnumerable<string> candidates, Func<string, bool> startable)
        {
            foreach (var id in candidates)
                if (!string.IsNullOrEmpty(id) && startable(id)) return id;
            return null;
        }

        /// <summary>
        /// Region to load for an open delivery saved in <paramref name="saved"/>. A corner tile has no start of its own, then
        /// the nearest tile of the same route is loaded and the game streams the saved one. Null = the build lacks the place.
        /// </summary>
        public static string Resume(string saved, IReadOnlyList<string> route, Func<string, bool> inBuild, Func<string, bool> startable)
        {
            if (string.IsNullOrEmpty(saved) || !inBuild(saved)) return null;
            if (startable(saved)) return saved;
            if (route == null) return null;
            string best = null;
            int bestSteps = int.MaxValue;
            for (int i = 0; i < route.Count; i++)
            {
                if (route[i] != saved) continue;
                for (int k = 0; k < route.Count; k++)
                {
                    int steps = Math.Abs(k - i);
                    if (steps >= bestSteps || !startable(route[k])) continue;
                    best = route[k];
                    bestSteps = steps;
                }
            }
            return best;
        }
    }
}
