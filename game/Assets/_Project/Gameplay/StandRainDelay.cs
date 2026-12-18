using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandRainDelay
    {
        public readonly struct RainBreak
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public RainBreak(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public readonly struct Result
        {
            public readonly long EndMinute;
            public readonly long LostMinutes;

            internal Result(long endMinute, long lostMinutes)
            {
                EndMinute = endMinute;
                LostMinutes = lostMinutes;
            }
        }

        // A missing result means cargo was not cleared. Invalid scenarios throw
        // ArgumentException, and an unrepresentable finish throws OverflowException.
        public static (CargoFit.Verdict Status, Result? Operation) Calculate(
            CargoFit.Feature? declared, long startMinute, long activeMinutes,
            IReadOnlyList<RainBreak> breaks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (startMinute < 0) throw new ArgumentOutOfRangeException(nameof(startMinute));
            if (activeMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(activeMinutes));
            if (breaks == null) throw new ArgumentNullException(nameof(breaks));

            var ordered = new List<RainBreak>(breaks.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pause in breaks)
            {
                if (string.IsNullOrWhiteSpace(pause.Id) || !ids.Add(pause.Id))
                    throw new ArgumentException("Rain breaks require unique nonblank IDs.", nameof(breaks));
                if (pause.FromMinute < 0 || pause.ToMinute <= pause.FromMinute)
                    throw new ArgumentOutOfRangeException(nameof(breaks), pause.Id, "Invalid rain interval.");
                ordered.Add(pause);
            }

            ordered.Sort((a, b) =>
            {
                int order = a.FromMinute.CompareTo(b.FromMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            long end = checked(startMinute + activeMinutes);
            long coveredUntil = startMinute;
            foreach (var pause in ordered)
            {
                if (pause.FromMinute >= end) break;
                // Clip to the start and discard any overlap already counted.
                long from = Math.Max(coveredUntil, pause.FromMinute);
                if (pause.ToMinute <= from) continue;
                end = checked(end + (pause.ToMinute - from));
                coveredUntil = pause.ToMinute;
            }

            return (fit.Status, new Result(end, end - startMinute - activeMinutes));
        }
    }
}
