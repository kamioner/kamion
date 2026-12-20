using System;

namespace Game.Gameplay
{
    public static class CulletHopper
    {
        public enum Status { BlockedByFit, InvalidData, Infeasible, Scheduled }

        public readonly struct Drop
        {
            public readonly long Minute;
            public readonly long BeforeG;
            public readonly long AfterG;

            internal Drop(long minute, long beforeG, long deliveryG)
            {
                Minute = minute;
                BeforeG = beforeG;
                AfterG = checked(beforeG + deliveryG);
            }
        }

        // One hopper and one delivery. The initial mass is measured at arrival.
        // The instantaneous drop must fall in [openMinute, closeMinute).
        public static (CargoFit.Verdict Fit, Status State, Drop? Result) Schedule(
            CargoFit.Feature? declared, string hopperId, string deliveryId,
            long capacityG, long initialG, long deliveryG, long drainGPerMinute,
            long arrivalMinute, long openMinute, long closeMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.BlockedByFit, null);

            if (string.IsNullOrWhiteSpace(hopperId) || string.IsNullOrWhiteSpace(deliveryId) ||
                capacityG <= 0 || initialG < 0 || initialG > capacityG || deliveryG <= 0 ||
                drainGPerMinute < 0 || arrivalMinute < 0 || openMinute < 0 || closeMinute <= openMinute)
                return (fit, Status.InvalidData, null);

            long first = Math.Max(arrivalMinute, openMinute);
            if (first >= closeMinute || deliveryG > capacityG)
                return (fit, Status.Infeasible, null);

            long excess = initialG - (capacityG - deliveryG);
            long wait = first - arrivalMinute;
            if (excess > 0)
            {
                if (drainGPerMinute == 0)
                    return (fit, Status.Infeasible, null);

                // Round up without adding the rate to a potentially maximal mass.
                wait = Math.Max(wait, 1 + (excess - 1) / drainGPerMinute);
                if (wait >= closeMinute - arrivalMinute)
                    return (fit, Status.Infeasible, null);
            }

            // Clamp before multiplication, even for a very late opening.
            long remaining = drainGPerMinute > 0 && wait > initialG / drainGPerMinute
                ? 0 : initialG - wait * drainGPerMinute;
            return (fit, Status.Scheduled, new Drop(arrivalMinute + wait, remaining, deliveryG));
        }
    }
}
