using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenDoorAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string RecipientId;

            public Pallet(string id, string recipientId)
            {
                Id = id;
                RecipientId = recipientId;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Success }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<int> TemporaryRemovalsByStop;
            public readonly long? Total;

            internal Result(CargoFit.Verdict fit, Outcome status, int[] counts = null, long? total = null)
            {
                Fit = fit;
                Status = status;
                TemporaryRemovalsByStop = Array.AsReadOnly(counts ?? Array.Empty<int>());
                Total = total;
            }
        }

        // Stops are events. The first visit delivers all pallets for that recipient.
        public static Result Evaluate(IReadOnlyList<Pallet> fromDoor,
            IReadOnlyList<string> stops, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (fromDoor == null || stops == null || fromDoor.Count < 0 || stops.Count < 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new List<string>();
            foreach (var pallet in fromDoor)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.RecipientId) || !ids.Add(pallet.Id))
                    return invalid;
                remaining.Add(pallet.RecipientId);
            }

            var visits = new HashSet<string>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop)) return invalid;
                visits.Add(stop);
            }

            if (!visits.IsSupersetOf(remaining))
                return new Result(fit, Outcome.Infeasible);

            var counts = new int[stops.Count];
            long total = 0;
            for (int i = 0; i < stops.Count; i++)
            {
                string stop = stops[i];
                if (!visits.Remove(stop)) continue;
                int last = remaining.LastIndexOf(stop);
                if (last < 0) continue;

                // Stable removal leaves foreign pallets in their original order.
                int delivered = remaining.RemoveAll(id => id == stop);
                counts[i] = last + 1 - delivered;
                total = checked(total + counts[i]);
            }
            return new Result(fit, Outcome.Success, counts, total);
        }
    }
}
