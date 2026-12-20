using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferSplit
    {
        public readonly struct Departure
        {
            public readonly string TripId, DestinationId;
            public readonly long Minute, FreeSlots;

            public Departure(string tripId, string destinationId, long minute, long freeSlots)
            {
                TripId = tripId;
                DestinationId = destinationId;
                Minute = minute;
                FreeSlots = freeSlots;
            }
        }

        public readonly struct Allocation
        {
            public readonly Departure Trip;
            public readonly long Pallets;

            internal Allocation(Departure trip, long pallets)
            {
                Trip = trip;
                Pallets = pallets;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public IReadOnlyList<Allocation> Allocations { get; }
            public long Remaining { get; }

            internal Result(CargoFit.Verdict status, List<Allocation> allocations, long remaining)
            {
                Status = status;
                Allocations = allocations.AsReadOnly();
                Remaining = remaining;
            }
        }

        // Simulation minutes from one epoch. Optional cutoff is exclusive.
        public static Result Split(long pallets, string destinationId, long readyMinute,
            CargoFit.Feature? declared, IReadOnlyList<Departure> departures, long? untilMinute = null)
        {
            if (pallets < 0) throw new ArgumentOutOfRangeException(nameof(pallets));
            if (readyMinute < 0) throw new ArgumentOutOfRangeException(nameof(readyMinute));
            if (untilMinute < readyMinute) throw new ArgumentOutOfRangeException(nameof(untilMinute));
            if (string.IsNullOrWhiteSpace(destinationId))
                throw new ArgumentException("Missing destination ID.", nameof(destinationId));
            if (departures == null) throw new ArgumentNullException(nameof(departures));

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var allocations = new List<Allocation>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, allocations, pallets);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Departure>();
            foreach (var trip in departures)
            {
                if (string.IsNullOrWhiteSpace(trip.TripId) || string.IsNullOrWhiteSpace(trip.DestinationId)
                    || trip.Minute < 0 || trip.FreeSlots < 0 || !ids.Add(trip.TripId))
                    throw new ArgumentException("Invalid departure or duplicate trip ID.", nameof(departures));

                if (trip.FreeSlots > 0 && StringComparer.Ordinal.Equals(destinationId, trip.DestinationId)
                    && trip.Minute >= readyMinute && (!untilMinute.HasValue || trip.Minute < untilMinute.Value))
                    eligible.Add(trip);
            }

            eligible.Sort((a, b) =>
            {
                int order = a.Minute.CompareTo(b.Minute);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.TripId, b.TripId);
            });

            // Never sum capacities. Each subtraction is bounded by the remaining batch.
            long remaining = pallets;
            foreach (var trip in eligible)
            {
                if (remaining == 0) break;
                long count = Math.Min(remaining, trip.FreeSlots);
                allocations.Add(new Allocation(trip, count));
                remaining -= count;
            }
            return new Result(status, allocations, remaining);
        }
    }
}
