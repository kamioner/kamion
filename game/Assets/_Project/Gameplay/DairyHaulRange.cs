using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulRange
    {
        public enum Outcome { InvalidData, BelowReserve, Completed }

        // One leg of the route: half-open [FromMinute, ToMinute) in continuous simulation minutes,
        // draining WhPerMinute from the aggregate. The drain itself is non-negative.
        public readonly struct Segment
        {
            public readonly string Id;
            public readonly int FromMinute, ToMinute, WhPerMinute;

            public Segment(string id, int fromMinute, int toMinute, int whPerMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                WhPerMinute = whPerMinute;
            }
        }

        // Completed carries the stock left after the whole route; a stock equal to the reserve still arrives.
        // BelowReserve names the first segment whose end state breaks the reserve.
        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly int RemainingWh;
            public readonly string FailedSegmentId;

            internal Result(Outcome status, int remainingWh = 0, string failedSegmentId = null)
            {
                Status = status;
                RemainingWh = remainingWh;
                FailedSegmentId = failedSegmentId;
            }
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // The input list is only read, never reordered or modified. Segments apply in the given order.
        // Unknown/Incompatible return the verdict alone, without a result, before any validation.
        public static (CargoFit.Verdict Fit, Result? Plan) Evaluate(
            CargoFit.Feature? declared, int stockWh, int reserveWh, IReadOnlyList<Segment> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stockWh < 0 || reserveWh < 0 || route == null)
                return (fit.Status, new Result(Outcome.InvalidData));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < route.Count; i++)
            {
                var s = route[i];
                if (!ValidId(s.Id) || !ids.Add(s.Id) ||
                    s.FromMinute < 0 || s.ToMinute <= s.FromMinute || s.WhPerMinute < 0)
                    return (fit.Status, new Result(Outcome.InvalidData));
            }

            long energy = stockWh;
            for (int i = 0; i < route.Count; i++)
            {
                var s = route[i];
                // Both factors originate from int, so duration * rate fits in long and the running
                // sum can never underflow: the loop stops at the first state below the reserve.
                long consumed = checked((long)(s.ToMinute - s.FromMinute) * s.WhPerMinute);
                energy = checked(energy - consumed);
                if (energy < reserveWh)
                    return (fit.Status, new Result(Outcome.BelowReserve, 0, s.Id));
            }
            return (fit.Status, new Result(Outcome.Completed, (int)energy));
        }
    }
}
