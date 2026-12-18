using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateLocker
    {
        public enum Kind { Pickup, Deposit }
        public enum Outcome { InvalidData, Completed, NoSpace, MissingBundle }

        public readonly struct Event
        {
            public readonly string BundleId;
            public readonly long Minute;
            public readonly Kind Action;
            public readonly int Slots;

            // A deposit defines the bundle once. A pickup references it without repeating its size.
            public Event(string bundleId, long minute, Kind action, int slots = 0)
            {
                BundleId = bundleId;
                Minute = minute;
                Action = action;
                Slots = slots;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly int OccupiedSlots;
            public readonly Event? FailedEvent;

            internal Result(Outcome status, int occupiedSlots, Event? failedEvent = null)
            {
                Status = status;
                OccupiedSlots = occupiedSlots;
                FailedEvent = failedEvent;
            }
        }

        // Starts empty. Occupancy covers [deposit, pickup) and stops before the first failed event.
        public static (CargoFit.Verdict Fit, Result? Operation) Evaluate(
            CargoFit.Feature? declared, int capacity, IReadOnlyList<Event> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);
            if (capacity <= 0 || events == null)
                return (fit, new Result(Outcome.InvalidData, 0));

            var timeline = new List<Event>();
            var definitions = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in events)
            {
                if (string.IsNullOrWhiteSpace(item.BundleId) || item.BundleId != item.BundleId.Trim() ||
                    item.Minute < 0 || !ValidAction(item, definitions))
                    return (fit, new Result(Outcome.InvalidData, 0));
                timeline.Add(item);
            }

            timeline.Sort(Compare);
            var present = new Dictionary<string, int>(StringComparer.Ordinal);
            int occupied = 0;
            foreach (var item in timeline)
            {
                if (item.Action == Kind.Pickup)
                {
                    if (!present.TryGetValue(item.BundleId, out int slots))
                        return (fit, new Result(Outcome.MissingBundle, occupied, item));
                    present.Remove(item.BundleId);
                    occupied -= slots;
                }
                else
                {
                    // Compare against free slots before adding, even at int.MaxValue.
                    if (item.Slots > capacity - occupied)
                        return (fit, new Result(Outcome.NoSpace, occupied, item));
                    present.Add(item.BundleId, item.Slots);
                    occupied += item.Slots;
                }
            }
            return (fit, new Result(Outcome.Completed, occupied));
        }

        private static bool ValidAction(Event item, HashSet<string> definitions)
        {
            switch (item.Action)
            {
                case Kind.Deposit: return item.Slots > 0 && definitions.Add(item.BundleId);
                case Kind.Pickup: return item.Slots == 0;
                default: return false;
            }
        }

        private static int Compare(Event left, Event right)
        {
            int order = left.Minute.CompareTo(right.Minute);
            if (order != 0) return order;
            order = left.Action.CompareTo(right.Action); // Pickup precedes Deposit.
            return order != 0 ? order : string.CompareOrdinal(left.BundleId, right.BundleId);
        }
    }
}
