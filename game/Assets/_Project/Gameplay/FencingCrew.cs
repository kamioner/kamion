using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingCrew
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoWindow, Found }

        public readonly struct Shift
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Shift(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        // Minuty symulacji na jednej osi. ID dyżurów są wspólne dla obu grafików.
        public static (Status Status, long? StartMinute, long? WaitMinutes) Find(
            CargoFit.Feature? declared, long arrivalMinute, long durationMinutes,
            IReadOnlyList<Shift> operators, IReadOnlyList<Shift> crew)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (arrivalMinute < 0 || durationMinutes <= 0 || durationMinutes > long.MaxValue - arrivalMinute ||
                !TryMerge(operators, ids, out var left) || !TryMerge(crew, ids, out var right))
                return (Status.InvalidData, null, null);

            int i = 0, j = 0;
            while (i < left.Count && j < right.Count)
            {
                var a = left[i];
                var b = right[j];
                long start = Math.Max(arrivalMinute, Math.Max(a.FromMinute, b.FromMinute));
                long end = Math.Min(a.ToMinute, b.ToMinute);
                // Różnica nie wymaga dodawania czasu pracy do późnego startu.
                if (end - start >= durationMinutes)
                    return (Status.Found, start, start - arrivalMinute);

                if (a.ToMinute <= b.ToMinute) i++;
                if (b.ToMinute <= a.ToMinute) j++;
            }
            return (Status.NoWindow, null, null);
        }

        private static bool TryMerge(IReadOnlyList<Shift> shifts, HashSet<string> ids, out List<Shift> merged)
        {
            merged = new List<Shift>();
            if (shifts == null) return false;
            foreach (var shift in shifts)
            {
                if (string.IsNullOrWhiteSpace(shift.Id) || !ids.Add(shift.Id) ||
                    shift.FromMinute < 0 || shift.ToMinute <= shift.FromMinute)
                    return false;
                merged.Add(shift);
            }

            merged.Sort((a, b) => a.FromMinute != b.FromMinute
                ? a.FromMinute.CompareTo(b.FromMinute)
                : string.CompareOrdinal(a.Id, b.Id));

            int count = 0;
            for (int i = 0; i < merged.Count; i++)
            {
                var next = merged[i];
                if (count == 0 || next.FromMinute > merged[count - 1].ToMinute)
                    merged[count++] = next;
                else
                {
                    var previous = merged[count - 1];
                    if (next.ToMinute > previous.ToMinute)
                        merged[count - 1] = new Shift(previous.Id, previous.FromMinute, next.ToMinute);
                }
            }
            merged.RemoveRange(count, merged.Count - count);
            return true;
        }
    }
}
