using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackShock
    {
        public enum Status { InvalidInput, NoSolution, Inspect }

        // Half-open simulation minutes [FromMinute, ToMinute). Id is the rack ID.
        public readonly struct Stay
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Stay(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public readonly struct Sample
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly long AccelMmS2;

            public Sample(string id, long minute, long accelMmS2)
            {
                Id = id;
                Minute = minute;
                AccelMmS2 = accelMmS2;
            }
        }

        public readonly struct Flag
        {
            public readonly string RackId;
            public readonly long FirstAlarmMinute;

            internal Flag(string rackId, long firstAlarmMinute)
            {
                RackId = rackId;
                FirstAlarmMinute = firstAlarmMinute;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Flag> Racks { get; }

            internal Result(Status state, List<Flag> racks)
            {
                State = state;
                Racks = racks.AsReadOnly();
            }
        }

        // WORKING_VALUE inputs are fictional. Threshold and |acceleration| are mm/s².
        // Alarm is strict: |a| > threshold. At ToMinute the rack is already removed.
        // NoSolution means valid data with no rack present during any alarm sample.
        public static Result Evaluate(long thresholdMmS2,
            IReadOnlyList<Stay> stays, IReadOnlyList<Sample> samples)
        {
            var empty = new List<Flag>();
            if (thresholdMmS2 < 0 || stays == null || samples == null)
                return new Result(Status.InvalidInput, empty);

            var rackIds = new HashSet<string>(StringComparer.Ordinal);
            var stayCopy = new Stay[stays.Count];
            for (int i = 0; i < stays.Count; i++)
            {
                var stay = stays[i];
                if (!ValidId(stay.Id) || !rackIds.Add(stay.Id) ||
                    stay.FromMinute < 0 || stay.ToMinute <= stay.FromMinute)
                    return new Result(Status.InvalidInput, empty);
                stayCopy[i] = stay;
            }

            var sampleIds = new HashSet<string>(StringComparer.Ordinal);
            var sampleCopy = new Sample[samples.Count];
            long previousMinute = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                if (!ValidId(sample.Id) || !sampleIds.Add(sample.Id) || sample.Minute < 0)
                    return new Result(Status.InvalidInput, empty);
                if (i > 0 && sample.Minute < previousMinute)
                    return new Result(Status.InvalidInput, empty);
                previousMinute = sample.Minute;
                sampleCopy[i] = sample;
            }

            var firstAlarm = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var sample in sampleCopy)
            {
                if (!AboveThreshold(sample.AccelMmS2, thresholdMmS2))
                    continue;

                foreach (var stay in stayCopy)
                {
                    if (sample.Minute < stay.FromMinute || sample.Minute >= stay.ToMinute)
                        continue;
                    if (!firstAlarm.ContainsKey(stay.Id))
                        firstAlarm.Add(stay.Id, sample.Minute);
                }
            }

            if (firstAlarm.Count == 0)
                return new Result(Status.NoSolution, empty);

            var flags = new List<Flag>(firstAlarm.Count);
            foreach (var pair in firstAlarm)
                flags.Add(new Flag(pair.Key, pair.Value));
            flags.Sort((a, b) => string.CompareOrdinal(a.RackId, b.RackId));
            return new Result(Status.Inspect, flags);
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool AboveThreshold(long accelMmS2, long thresholdMmS2)
        {
            if (accelMmS2 >= 0)
                return accelMmS2 > thresholdMmS2;
            if (accelMmS2 == long.MinValue)
                return true;
            return -accelMmS2 > thresholdMmS2;
        }
    }
}
