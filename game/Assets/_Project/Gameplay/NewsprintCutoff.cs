using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintCutoff
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Overflow, Calculated }

        public readonly struct Correction
        {
            public readonly string Id;
            public readonly string PointId;
            public readonly long Minute;
            public readonly long Copies;

            public Correction(string id, string pointId, long minute, long copies)
            {
                Id = id;
                PointId = pointId;
                Minute = minute;
                Copies = copies;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? TotalCopies;
            public readonly IReadOnlyList<Correction> Orders;
            public readonly IReadOnlyList<string> LateIds;

            internal Result(Status state, long? total = null,
                List<Correction> orders = null, List<string> late = null)
            {
                State = state;
                TotalCopies = total;
                Orders = orders == null ? Array.Empty<Correction>() : orders.AsReadOnly();
                LateIds = late == null ? Array.Empty<string>() : late.AsReadOnly();
            }
        }

        // Absolute simulation minutes. An empty edition is valid, including all cancellations.
        public static Result Evaluate(long cutoffMinute, IReadOnlyList<Correction> corrections,
            CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (cutoffMinute < 0 || corrections == null) return new Result(Status.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var history = new Dictionary<(string, long), long>();
            var latest = new SortedDictionary<string, Correction>(StringComparer.Ordinal);
            var late = new List<string>();
            foreach (var item in corrections)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.PointId)
                    || item.Minute < 0 || item.Copies < 0 || !ids.Add(item.Id))
                    return new Result(Status.InvalidInput);

                // Even superseded or late events must agree within a point-minute.
                var key = (item.PointId, item.Minute);
                if (history.TryGetValue(key, out long copies) && copies != item.Copies)
                    return new Result(Status.InvalidInput);
                history[key] = item.Copies;

                if (item.Minute > cutoffMinute)
                    late.Add(item.Id);
                else if (!latest.TryGetValue(item.PointId, out var previous)
                    || item.Minute > previous.Minute
                    || (item.Minute == previous.Minute && string.CompareOrdinal(item.Id, previous.Id) < 0))
                    latest[item.PointId] = item;
            }

            long total = 0;
            var orders = new List<Correction>();
            foreach (var order in latest.Values)
            {
                if (order.Copies == 0) continue;
                if (order.Copies > long.MaxValue - total) return new Result(Status.Overflow);
                total += order.Copies;
                orders.Add(order);
            }
            late.Sort(StringComparer.Ordinal);
            return new Result(Status.Calculated, total, orders, late);
        }
    }
}
