using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveLiftTrips
    {
        public readonly struct Cart
        {
            public readonly string Id;
            public readonly long MassG;

            public Cart(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public sealed class Schedule
        {
            public readonly IReadOnlyList<IReadOnlyList<string>> Trips;
            public readonly long DurationMinutes;
            public readonly long ReadyMinute;

            internal Schedule(List<IReadOnlyList<string>> trips, long duration, long start)
            {
                Trips = trips.AsReadOnly();
                DurationMinutes = duration;
                ReadyMinute = checked(start + duration);
            }
        }

        // A blocked fit has no operation. For compatible cargo, an overweight cart
        // identifies an infeasible queue. Invalid manifests and overflow throw.
        public static (CargoFit.Verdict Fit, Schedule Plan, string OverweightId) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Cart> queue, int places, long capacityG,
            long startMinute, long loadedMinutes, long returnMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (queue == null) throw new ArgumentNullException(nameof(queue));
            if (places <= 0) throw new ArgumentOutOfRangeException(nameof(places));
            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            if (startMinute < 0) throw new ArgumentOutOfRangeException(nameof(startMinute));
            if (loadedMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(loadedMinutes));
            if (returnMinutes < 0) throw new ArgumentOutOfRangeException(nameof(returnMinutes));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string overweight = null;
            foreach (var cart in queue)
            {
                if (string.IsNullOrWhiteSpace(cart.Id) || cart.Id != cart.Id.Trim() || !ids.Add(cart.Id))
                    throw new ArgumentException("Expected unique, trimmed cart IDs.", nameof(queue));
                if (cart.MassG <= 0) throw new ArgumentOutOfRangeException(nameof(queue));
                if (cart.MassG > capacityG && overweight == null) overweight = cart.Id;
            }
            if (overweight != null) return (fit, null, overweight);

            var trips = new List<IReadOnlyList<string>>();
            int next = 0;
            while (next < queue.Count)
            {
                var group = new List<string>();
                long remaining = capacityG;
                while (next < queue.Count && group.Count < places && queue[next].MassG <= remaining)
                {
                    var cart = queue[next++];
                    group.Add(cart.Id);
                    remaining -= cart.MassG;
                }
                trips.Add(group.AsReadOnly());
            }

            int returns = Math.Max(0, trips.Count - 1);
            long duration = checked(trips.Count * loadedMinutes + returns * returnMinutes);
            return (fit, new Schedule(trips, duration, startMinute), null);
        }
    }
}
