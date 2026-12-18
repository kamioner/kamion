using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitOpening
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // All timestamps are simulation minutes from minute zero. Only Success has a schedule.
        public static (Outcome Status, long? LatestArrivalMinute, long? LateMinutes, string CriticalSectionId)
            Calculate(CargoFit.Feature? declared, long openingMinute, long forecastArrivalMinute,
                long unloadMinutes, IReadOnlyList<(string Id, long AssemblyMinutes)> sections)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);

            if (openingMinute < 0 || forecastArrivalMinute < 0 || unloadMinutes < 0 ||
                sections == null || sections.Count == 0)
                return (Outcome.InvalidInput, null, null, null);

            var longest = sections[0];
            for (int i = 0; i < sections.Count; i++)
            {
                var section = sections[i];
                if (string.IsNullOrWhiteSpace(section.Id) || section.AssemblyMinutes < 0)
                    return (Outcome.InvalidInput, null, null, null);

                if (section.AssemblyMinutes > longest.AssemblyMinutes ||
                    (section.AssemblyMinutes == longest.AssemblyMinutes &&
                     string.CompareOrdinal(section.Id, longest.Id) < 0))
                    longest = section;
            }

            // Subtract in stages so even two long.MaxValue durations never overflow.
            if (longest.AssemblyMinutes > openingMinute ||
                unloadMinutes > openingMinute - longest.AssemblyMinutes)
                return (Outcome.NoSolution, null, null, null);

            long latest = openingMinute - longest.AssemblyMinutes - unloadMinutes;
            return (Outcome.Success, latest, Math.Max(0L, forecastArrivalMinute - latest), longest.Id);
        }
    }
}
