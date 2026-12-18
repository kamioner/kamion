using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintFeeder
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoDeparture, Planned }

        // Id identifies a single departure. Multiple departures may serve the same zone.
        public readonly struct Departure
        {
            public readonly string Id;
            public readonly string ZoneId;
            public readonly long Minute;
            public readonly int FreeSlots;

            public Departure(string id, string zoneId, long minute, int freeSlots)
            {
                Id = id;
                ZoneId = zoneId;
                Minute = minute;
                FreeSlots = freeSlots;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly Departure? Selected;
            public readonly long? SpareMinutes;

            internal Result(Outcome status, Departure? selected = null, long? spareMinutes = null)
            {
                Status = status;
                Selected = selected;
                SpareMinutes = spareMinutes;
            }
        }

        // Absolute simulation minutes, including departures after midnight.
        public static Result Plan(CargoFit.Feature? declared, string zoneId, int packages,
            long arrivalMinute, long transferMinutes, IReadOnlyList<Departure> departures)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Outcome.Incompatible);

            if (string.IsNullOrWhiteSpace(zoneId) || packages <= 0 || departures == null ||
                arrivalMinute < 0 || transferMinutes < 0 || arrivalMinute > long.MaxValue - transferMinutes)
                return new Result(Outcome.InvalidData);

            long ready = arrivalMinute + transferMinutes;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Departure? best = null;
            foreach (var trip in departures)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || string.IsNullOrWhiteSpace(trip.ZoneId) ||
                    trip.Minute < 0 || trip.FreeSlots < 0 || !ids.Add(trip.Id))
                    return new Result(Outcome.InvalidData);

                if (trip.ZoneId != zoneId || trip.FreeSlots < packages || trip.Minute < ready)
                    continue;

                if (!best.HasValue || trip.Minute < best.Value.Minute ||
                    (trip.Minute == best.Value.Minute && string.CompareOrdinal(trip.Id, best.Value.Id) < 0))
                    best = trip;
            }

            return best.HasValue
                ? new Result(Outcome.Planned, best, best.Value.Minute - ready)
                : new Result(Outcome.NoDeparture);
        }
    }
}
