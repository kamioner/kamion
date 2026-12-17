using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryLane
    {
        public enum Outcome { Unknown, Incompatible, InvalidRange, Overflow, NoSpace, Selected }

        // One contiguous free section per entry. Minutes share the scenario epoch.
        public readonly struct Section
        {
            public readonly string Id;
            public readonly bool? Closed;
            public readonly long? FreeMm, FromMinute, UntilMinute;

            public Section(string id, bool? closed, long? freeMm, long? fromMinute, long? untilMinute)
            {
                Id = id;
                Closed = closed;
                FreeMm = freeMm;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly string Id;
            public readonly long? RemainingMm;

            internal Result(CargoFit.Verdict fit, Outcome status, string id = null, long? remainingMm = null)
            {
                Fit = fit;
                Status = status;
                Id = id;
                RemainingMm = remainingMm;
            }
        }

        // Clearance is the total gap reserved once for the combination.
        public static Result Select(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? minute, long? vehicleMm, long? clearanceMm, IReadOnlyList<Section> sections)
        {
            var fit = CargoFit.Check(required, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, fit == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible);

            if (minute == null || vehicleMm == null || clearanceMm == null || sections == null)
                return new Result(fit, Outcome.Unknown);
            if (minute < 0 || vehicleMm <= 0 || clearanceMm < 0)
                return new Result(fit, Outcome.InvalidRange);
            if (vehicleMm > long.MaxValue - clearanceMm)
                return new Result(fit, Outcome.Overflow);

            long needed = vehicleMm.Value + clearanceMm.Value;
            string bestId = null;
            long bestFree = long.MaxValue;
            bool incomplete = false;
            for (int i = 0; i < sections.Count; i++)
            {
                var section = sections[i];
                if (section.Closed == true) continue;
                if (section.FromMinute < 0 || section.UntilMinute <= section.FromMinute ||
                    section.UntilMinute <= 0 || section.FreeMm < 0)
                    return new Result(fit, Outcome.InvalidRange);
                if (minute < section.FromMinute || minute >= section.UntilMinute ||
                    section.FreeMm < needed) continue;

                if (section.Closed == null || section.FromMinute == null || section.UntilMinute == null ||
                    section.FreeMm == null || string.IsNullOrWhiteSpace(section.Id))
                {
                    incomplete = true;
                    continue;
                }

                long free = section.FreeMm.Value;
                if (bestId == null || free < bestFree ||
                    (free == bestFree && string.CompareOrdinal(section.Id, bestId) < 0))
                {
                    bestFree = free;
                    bestId = section.Id;
                }
            }

            if (incomplete) return new Result(fit, Outcome.Unknown);
            return bestId == null
                ? new Result(fit, Outcome.NoSpace)
                : new Result(fit, Outcome.Selected, bestId, bestFree - needed);
        }
    }
}
