using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PressBuffer
    {
        public readonly struct Delivery
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly long Sheets;

            public Delivery(string id, long minute, long sheets)
            {
                Id = id;
                Minute = minute;
                Sheets = sheets;
            }
        }

        public readonly struct Result
        {
            public readonly long? FirstStopMinute;
            public readonly long StoppedMinutes;
            public readonly long FinalSheets;

            internal Result(long? firstStopMinute, long stoppedMinutes, long finalSheets)
            {
                FirstStopMinute = firstStopMinute;
                StoppedMinutes = stoppedMinutes;
                FinalSheets = finalSheets;
            }
        }

        // Initial stock precedes deliveries at startMinute. Only [startMinute, endMinute)
        // affects stock. The entire input must be chronological, with unique delivery IDs.
        public static (CargoFit.Verdict Status, Result? Outcome) Simulate(
            CargoFit.Feature? declared, long startMinute, long endMinute,
            long initialSheets, long sheetsPerMinute, IReadOnlyList<Delivery> deliveries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (startMinute < 0) throw new ArgumentOutOfRangeException(nameof(startMinute));
            if (endMinute < startMinute) throw new ArgumentOutOfRangeException(nameof(endMinute));
            if (initialSheets < 0) throw new ArgumentOutOfRangeException(nameof(initialSheets));
            if (sheetsPerMinute <= 0) throw new ArgumentOutOfRangeException(nameof(sheetsPerMinute));
            if (deliveries == null) throw new ArgumentNullException(nameof(deliveries));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            long cursor = startMinute;
            long stock = initialSheets;
            long stopped = 0;
            long? firstStop = null;
            foreach (var delivery in deliveries)
            {
                if (string.IsNullOrWhiteSpace(delivery.Id) || !ids.Add(delivery.Id))
                    throw new ArgumentException("Expected a nonblank, unique delivery ID.", nameof(deliveries));
                if (delivery.Minute < 0 || delivery.Sheets <= 0)
                    throw new ArgumentOutOfRangeException(nameof(deliveries));
                if (delivery.Minute < previous)
                    throw new ArgumentException("Deliveries must be chronological.", nameof(deliveries));
                previous = delivery.Minute;
                if (delivery.Minute < startMinute || delivery.Minute >= endMinute) continue;

                // Equal timestamps leave no time for a press cycle between deliveries.
                AdvanceTo(delivery.Minute);
                stock = checked(stock + delivery.Sheets);
            }
            AdvanceTo(endMinute);
            return (status, new Result(firstStop, stopped, stock));

            void AdvanceTo(long until)
            {
                long duration = until - cursor;
                long running = Math.Min(duration, stock / sheetsPerMinute);
                stock -= running * sheetsPerMinute;
                if (running < duration)
                {
                    firstStop ??= cursor + running;
                    stopped += duration - running;
                }
                cursor = until;
            }
        }
    }
}
