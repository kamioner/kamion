using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintBundles
    {
        public enum Status { Unknown, Incompatible, InvalidData, Planned }

        public readonly struct Delivery
        {
            public readonly string EventId;
            public readonly string KioskId;
            public readonly long Copies;

            public Delivery(string eventId, string kioskId, long copies)
            {
                EventId = eventId;
                KioskId = kioskId;
                Copies = copies;
            }
        }

        public readonly struct Kiosk
        {
            public readonly string Id;
            public readonly long FullBundles;
            public readonly long PartialCopies; // Zero means no partial bundle.

            internal Kiosk(string id, long copies, long capacity)
            {
                Id = id;
                FullBundles = copies / capacity;
                PartialCopies = copies % capacity;
            }
        }

        public readonly struct Result
        {
            public readonly Status Decision;
            public readonly IReadOnlyList<Kiosk> Kiosks;
            public readonly long TotalLabels;

            internal Result(Status decision, Kiosk[] kiosks = null, long totalLabels = 0)
            {
                Decision = decision;
                Kiosks = kiosks ?? Array.Empty<Kiosk>();
                TotalLabels = totalLabels;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, long capacity, IReadOnlyList<Delivery> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (capacity <= 0 || deliveries == null) return new Result(Status.InvalidData);

            var events = new HashSet<string>(StringComparer.Ordinal);
            var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var delivery in deliveries)
            {
                if (string.IsNullOrWhiteSpace(delivery.EventId) || !events.Add(delivery.EventId) ||
                    string.IsNullOrWhiteSpace(delivery.KioskId) || delivery.Copies < 0)
                    return new Result(Status.InvalidData);

                totals.TryGetValue(delivery.KioskId, out long copies);
                if (delivery.Copies > long.MaxValue - copies) return new Result(Status.InvalidData);
                totals[delivery.KioskId] = copies + delivery.Copies;
            }

            var kiosks = new Kiosk[totals.Count];
            int index = 0;
            long labels = 0;
            foreach (var entry in totals)
            {
                var kiosk = new Kiosk(entry.Key, entry.Value, capacity);
                // One label per bundle, at most one per copy.
                long count = kiosk.FullBundles + (kiosk.PartialCopies == 0 ? 0 : 1);
                if (count > long.MaxValue - labels) return new Result(Status.InvalidData);
                labels += count;
                kiosks[index++] = kiosk;
            }
            return new Result(Status.Planned, kiosks, labels);
        }
    }
}
