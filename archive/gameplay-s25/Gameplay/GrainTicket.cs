using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainTicket
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoMatch, Matched }

        public readonly struct Weighing
        {
            public readonly string Id, RigId, TripId, PointId;
            public readonly long Minute, Kg;

            public Weighing(string id, string rigId, string tripId, string pointId, long minute, long kg)
            {
                Id = id;
                RigId = rigId;
                TripId = tripId;
                PointId = pointId;
                Minute = minute;
                Kg = kg;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) &&
                !string.IsNullOrWhiteSpace(RigId) && !string.IsNullOrWhiteSpace(TripId) &&
                !string.IsNullOrWhiteSpace(PointId) && Minute >= 0 && Kg >= 0;
        }

        // Caller supplies one pre-unloading gross and unordered tare tickets from the same epoch.
        public static (Outcome Status, long? NetKg, string GrossId, string TareId) Match(
            CargoFit.Feature? declared, Weighing gross, IReadOnlyList<Weighing> tares)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);
            if (!gross.Valid || tares == null)
                return (Outcome.InvalidInput, null, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal) { gross.Id };
            Weighing? first = null;
            foreach (var tare in tares)
            {
                if (!tare.Valid || !ids.Add(tare.Id))
                    return (Outcome.InvalidInput, null, null, null);
                if (tare.Minute <= gross.Minute || tare.RigId != gross.RigId ||
                    tare.TripId != gross.TripId || tare.PointId != gross.PointId)
                    continue;

                if (!first.HasValue || tare.Minute < first.Value.Minute ||
                    (tare.Minute == first.Value.Minute && string.CompareOrdinal(tare.Id, first.Value.Id) < 0))
                    first = tare;
            }

            if (!first.HasValue)
                return (Outcome.NoMatch, null, null, null);
            // A later ticket must never hide an impossible first pair.
            if (first.Value.Kg > gross.Kg)
                return (Outcome.InvalidInput, null, null, null);
            return (Outcome.Matched, checked(gross.Kg - first.Value.Kg), gross.Id, first.Value.Id);
        }
    }
}
