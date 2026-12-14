using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Single conflict zone in the driving lab. Times in simulation seconds.</summary>
    public static class MergeGap
    {
        /// <summary>
        /// Checks [entry, trailerExit) against a complete main-road trace from entry
        /// to knownUntil. Touching endpoints are clear. Null means unknown, empty means
        /// observed clear. No clearance is inferred beyond the observation horizon.
        /// </summary>
        public static bool IsClear(double entry, double cabExit, double trailerExit,
            IReadOnlyList<(double Enter, double Exit)> traffic, double knownUntil)
        {
            if (traffic == null || !Finite(entry) || !Finite(knownUntil) ||
                !(entry < cabExit && cabExit < trailerExit && trailerExit <= knownUntil))
                return false;

            for (int i = 0; i < traffic.Count; i++)
            {
                var car = traffic[i];
                if (!Finite(car.Enter) || !Finite(car.Exit) || car.Enter >= car.Exit)
                    return false;
                if (car.Enter < trailerExit && entry < car.Exit)
                    return false;
            }
            return true;
        }

        static bool Finite(double time) => !double.IsNaN(time) && !double.IsInfinity(time);
    }
}
