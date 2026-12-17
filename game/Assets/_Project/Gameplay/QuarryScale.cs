using System;

namespace Game.Gameplay
{
    public static class QuarryScale
    {
        public enum Status { InvalidInput, NoSolution, Unknown, Incompatible, Success }

        public readonly struct Reading
        {
            public readonly string RigId;
            public readonly string TripId;
            public readonly long Minute;
            public readonly long Kg;

            public Reading(string rigId, string tripId, long minute, long kg)
            {
                RigId = rigId;
                TripId = tripId;
                Minute = minute;
                Kg = kg;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(RigId) &&
                !string.IsNullOrWhiteSpace(TripId) && Minute >= 0 && Kg > 0;
        }

        // Both readings use the same simulation epoch and window [fromMinute, toMinute).
        // Positive deviation means more material than ordered.
        public static (Status Outcome, long? NetKg, long? DeviationKg) Calculate(
            Reading tare, Reading gross, long orderedKg, CargoFit.Feature? declared,
            long fromMinute, long toMinute)
        {
            if (!tare.Valid || !gross.Valid || orderedKg <= 0 ||
                fromMinute < 0 || toMinute <= fromMinute)
                return (Status.InvalidInput, null, null);

            if (!string.Equals(tare.RigId, gross.RigId, StringComparison.Ordinal) ||
                !string.Equals(tare.TripId, gross.TripId, StringComparison.Ordinal) ||
                tare.Minute >= gross.Minute || tare.Minute < fromMinute || gross.Minute >= toMinute)
                return (Status.NoSolution, null, null);

            if (gross.Kg < tare.Kg)
                return (Status.InvalidInput, null, null);

            switch (CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status)
            {
                case CargoFit.Verdict.Compatible:
                    long net = checked(gross.Kg - tare.Kg);
                    return (Status.Success, net, checked(net - orderedKg));
                case CargoFit.Verdict.Incompatible:
                    return (Status.Incompatible, null, null);
                default:
                    return (Status.Unknown, null, null);
            }
        }
    }
}
