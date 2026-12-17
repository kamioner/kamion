using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkScalePair
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoTare, Ambiguous, NegativeNet, Matched }

        public readonly struct Ticket
        {
            public readonly string RigId;
            public readonly string TripId;
            public readonly long Seconds;
            public readonly long Kg;

            public Ticket(string rigId, string tripId, long seconds, long kg)
            {
                RigId = rigId;
                TripId = tripId;
                Seconds = seconds;
                Kg = kg;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(RigId) &&
                !string.IsNullOrWhiteSpace(TripId) && Seconds >= 0 && Kg > 0;
        }

        // Eligible times are [gross.Seconds - maxAgeSeconds, gross.Seconds).
        public static (Status State, Ticket? Tare, long? NetKg) Match(
            CargoFit.Feature? declared, Ticket gross, IReadOnlyList<Ticket> tares, long maxAgeSeconds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null);
            if (!gross.Valid || tares == null || maxAgeSeconds < 0)
                return (Status.InvalidInput, null, null);

            Ticket? latest = null;
            bool tied = false;
            foreach (var tare in tares)
            {
                if (!tare.Valid)
                    return (Status.InvalidInput, null, null);
                if (!StringComparer.Ordinal.Equals(gross.RigId, tare.RigId) ||
                    !StringComparer.Ordinal.Equals(gross.TripId, tare.TripId) ||
                    tare.Seconds >= gross.Seconds || gross.Seconds - tare.Seconds > maxAgeSeconds)
                    continue;

                if (!latest.HasValue || tare.Seconds > latest.Value.Seconds)
                {
                    latest = tare;
                    tied = false;
                }
                else if (tare.Seconds == latest.Value.Seconds)
                    tied = true;
            }

            if (!latest.HasValue)
                return (Status.NoTare, null, null);
            if (tied)
                return (Status.Ambiguous, null, null);
            if (latest.Value.Kg > gross.Kg)
                return (Status.NegativeNet, latest, null);
            return (Status.Matched, latest, gross.Kg - latest.Value.Kg);
        }
    }
}
