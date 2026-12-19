using System;

namespace Game.Gameplay
{
    // B-8704: precooling of a pallet dairy shipment before loading.
    public static class DairyHaulPrecool
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Ready, Late }

        // Times are nonnegative simulation minutes from one epoch; windows are [from, to).
        // Temperatures are tenths of a degree Celsius; rate is tenths per minute.
        public readonly struct Shipment
        {
            public readonly string Id;
            public readonly int CurrentTenths;
            public readonly int TargetTenths;
            public readonly int RateTenthsPerMinute;
            public readonly long Now;
            public readonly long Deadline;

            public Shipment(string id, int currentTenths, int targetTenths,
                int rateTenthsPerMinute, long now, long deadline)
            {
                Id = id;
                CurrentTenths = currentTenths;
                TargetTenths = targetTenths;
                RateTenthsPerMinute = rateTenthsPerMinute;
                Now = now;
                Deadline = deadline;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            // First full minute of readiness (absolute); null when it would overflow long.
            public readonly long? ReadyMinute;
            // Minutes past the deadline; 0 when Ready, null only on the overflow path.
            public readonly long? LateMinutes;

            internal Result(Outcome status, long? readyMinute, long? lateMinutes)
            {
                Status = status;
                ReadyMinute = readyMinute;
                LateMinutes = lateMinutes;
            }
        }

        // Unknown/Incompatible return the verdict without a result.
        public static Result Evaluate(CargoFit.Feature? declared, Shipment shipment)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Outcome.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Outcome.Incompatible, null, null);

            if (string.IsNullOrWhiteSpace(shipment.Id) ||
                shipment.RateTenthsPerMinute <= 0 ||
                shipment.Now < 0 || shipment.Deadline < 0)
                return new Result(Outcome.InvalidData, null, null);

            long delta = (long)shipment.CurrentTenths - shipment.TargetTenths;
            // First full minute: a partial minute rounds up.
            long cooling = delta <= 0 ? 0 : 1 + (delta - 1) / shipment.RateTenthsPerMinute;

            // Compare before adding so even a deadline at long.MaxValue is safe; both bounds are nonnegative.
            long slack = shipment.Deadline - shipment.Now;
            if (cooling > slack)
            {
                long? ready = cooling <= long.MaxValue - shipment.Now
                    ? shipment.Now + cooling
                    : (long?)null;
                long? late = ready.HasValue ? ready.Value - shipment.Deadline : (long?)null;
                return new Result(Outcome.Late, ready, late);
            }

            // Ready exactly at the deadline is allowed (window boundary).
            return new Result(Outcome.Ready, shipment.Now + cooling, 0L);
        }
    }
}
