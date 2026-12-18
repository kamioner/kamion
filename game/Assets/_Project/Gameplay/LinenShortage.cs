using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenShortage
    {
        public readonly struct Guesthouse
        {
            public readonly string Id;
            public readonly int ArrivalMinute;
            public readonly int Requested;

            public Guesthouse(string id, int arrivalMinute, int requested)
            {
                Id = id;
                ArrivalMinute = arrivalMinute;
                Requested = requested;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public IReadOnlyDictionary<string, int> Allocation { get; }
            public int? Remaining { get; }

            internal Result(CargoFit.Verdict verdict, Dictionary<string, int> allocation = null,
                int? remaining = null)
            {
                Verdict = verdict;
                Allocation = allocation;
                Remaining = remaining;
            }
        }

        // A blocked course has no allocation or remainder. Short stock permits partial delivery.
        public static Result Allocate(CargoFit.Feature? declared, int available,
            IReadOnlyList<Guesthouse> guesthouses)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return new Result(verdict);

            if (available < 0) throw new ArgumentOutOfRangeException(nameof(available));
            if (guesthouses == null) throw new ArgumentNullException(nameof(guesthouses));

            var order = new List<Guesthouse>(guesthouses.Count);
            var allocation = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var house in guesthouses)
            {
                if (string.IsNullOrWhiteSpace(house.Id) || !allocation.TryAdd(house.Id, 0))
                    throw new ArgumentException("Expected unique nonblank IDs.", nameof(guesthouses));
                if (house.ArrivalMinute < 0 || house.Requested < 0)
                    throw new ArgumentOutOfRangeException(nameof(guesthouses));
                order.Add(house);
            }

            order.Sort((a, b) =>
            {
                int time = a.ArrivalMinute.CompareTo(b.ArrivalMinute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            // Find the largest affordable number of full rounds without iterating per set.
            // Count and Requested are both Int32, so their product fits in Int64.
            int rounds = 0;
            int upper = available;
            while (rounds < upper)
            {
                int mid = (int)(((long)rounds + upper + 1) / 2);
                long cost = 0;
                foreach (var house in order) cost += Math.Min(mid, house.Requested);
                if (cost <= available) rounds = mid;
                else upper = mid - 1;
            }

            int remaining = available;
            foreach (var house in order)
            {
                int given = Math.Min(rounds, house.Requested);
                allocation[house.Id] = given;
                remaining -= given;
            }

            foreach (var house in order)
            {
                if (remaining == 0) break;
                if (allocation[house.Id] == house.Requested) continue;
                allocation[house.Id]++;
                remaining--;
            }
            return new Result(verdict, allocation, remaining);
        }
    }
}
