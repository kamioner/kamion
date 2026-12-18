using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourBay
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Success }

        // Whole minutes from the same epoch, end excluded.
        public readonly struct Period
        {
            public readonly long Start, End;
            public Period(long start, long end) => (Start, End) = (start, end);
            internal bool Valid => Start >= 0 && Start < End;
            internal bool Overlaps(Period other) => Start < other.End && other.Start < End;
        }

        public readonly struct Bay
        {
            public readonly string Id;
            public readonly long LengthMm, RollMm;
            public readonly IReadOnlyList<Period> Reservations;

            public Bay(string id, long lengthMm, long rollMm, IReadOnlyList<Period> reservations)
            {
                Id = id;
                LengthMm = lengthMm;
                RollMm = rollMm;
                Reservations = reservations;
            }
        }

        // liftMm is the extra length beyond the vehicle when deployed.
        public static (Status Outcome, string BayId, long RollMm, long SpareMm) Plan(
            CargoFit.Feature? declared, long vehicleMm, long liftMm, Period requested,
            IReadOnlyList<Bay> bays)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null, 0, 0);

            if (bays == null || !requested.Valid || vehicleMm <= 0 || liftMm < 0 ||
                vehicleMm > long.MaxValue - liftMm)
                return (Status.InvalidData, null, 0, 0);

            long needed = vehicleMm + liftMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Bay best = default;
            foreach (var bay in bays)
            {
                if (string.IsNullOrWhiteSpace(bay.Id) || !ids.Add(bay.Id) ||
                    bay.LengthMm <= 0 || bay.RollMm < 0 || bay.Reservations == null)
                    return (Status.InvalidData, null, 0, 0);

                bool busy = false;
                foreach (var reservation in bay.Reservations)
                {
                    if (!reservation.Valid) return (Status.InvalidData, null, 0, 0);
                    busy |= requested.Overlaps(reservation);
                }

                if (busy || bay.LengthMm < needed) continue;
                if (best.Id == null || bay.RollMm < best.RollMm ||
                    (bay.RollMm == best.RollMm && string.CompareOrdinal(bay.Id, best.Id) < 0))
                    best = bay;
            }

            if (best.Id == null) return (Status.Infeasible, null, 0, 0);
            return (Status.Success, best.Id, best.RollMm, best.LengthMm - needed);
        }
    }
}
