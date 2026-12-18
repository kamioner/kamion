using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandBufferPeak
    {
        public readonly struct Storage
        {
            public readonly string Id;
            public readonly long FromMinute, UntilMinute, Places;

            public Storage(string id, long fromMinute, long untilMinute, long places)
            {
                Id = id;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Places = places;
            }
        }

        public readonly struct Result
        {
            public readonly long PeakPlaces;
            public readonly long? FirstPeakMinute, FirstExcessMinute;

            internal Result(long peak, long? firstPeak, long? firstExcess)
            {
                PeakPlaces = peak;
                FirstPeakMinute = firstPeak;
                FirstExcessMinute = firstExcess;
            }
        }

        // Invalid definitions throw. A capacity violation is a valid measurement.
        public static (CargoFit.Verdict Status, Result? Measurement) Calculate(
            CargoFit.Feature? declared, long capacity, IReadOnlyList<Storage> storage)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (storage == null) throw new ArgumentNullException(nameof(storage));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, long Delta, string Id)>();
            foreach (var item in storage)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Expected a unique storage ID.", nameof(storage));
                if (item.FromMinute < 0 || item.UntilMinute <= item.FromMinute || item.Places <= 0)
                    throw new ArgumentOutOfRangeException(nameof(storage), item.Id);
                events.Add((item.FromMinute, item.Places, item.Id));
                events.Add((item.UntilMinute, -item.Places, item.Id));
            }

            // Release first to avoid transient overflow during a full exchange.
            events.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                if (time != 0) return time;
                int phase = Math.Sign(a.Delta).CompareTo(Math.Sign(b.Delta));
                return phase != 0 ? phase : string.CompareOrdinal(a.Id, b.Id);
            });

            long occupied = 0, peak = 0;
            long? firstPeak = null, firstExcess = null;
            for (int i = 0; i < events.Count;)
            {
                long minute = events[i].Minute;
                do
                {
                    occupied = checked(occupied + events[i++].Delta);
                } while (i < events.Count && events[i].Minute == minute);

                if (occupied > peak)
                {
                    peak = occupied;
                    firstPeak = minute;
                }
                if (occupied > capacity && !firstExcess.HasValue) firstExcess = minute;
            }
            return (fit.Status, new Result(peak, firstPeak, firstExcess));
        }
    }
}
