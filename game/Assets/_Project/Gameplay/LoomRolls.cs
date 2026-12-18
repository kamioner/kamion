using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomRolls
    {
        public readonly struct Defect
        {
            public readonly string Id;
            public readonly long FromMm, ToMm;

            public Defect(string id, long fromMm, long toMm)
            {
                Id = id;
                FromMm = fromMm;
                ToMm = toMm;
            }
        }

        public sealed class Report
        {
            public long UsableMm { get; }
            // Half-open, [0, 0) if the entire roll is defective.
            public long FromMm { get; }
            public long ToMm { get; }
            public long LongestMm => ToMm - FromMm;
            public bool Accepted { get; }

            internal Report(long usable, long start, long end, long required)
            {
                UsableMm = usable;
                FromMm = start;
                ToMm = end;
                Accepted = LongestMm >= required;
            }
        }

        public static (CargoFit.Verdict Status, Report Result) Inspect(
            CargoFit.Feature? declared, long lengthMm, long requiredMm, IReadOnlyList<Defect> defects)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (lengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(lengthMm));
            if (requiredMm <= 0) throw new ArgumentOutOfRangeException(nameof(requiredMm));
            if (defects == null) throw new ArgumentNullException(nameof(defects));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new Defect[defects.Count];
            for (int i = 0; i < sorted.Length; i++)
            {
                var d = defects[i];
                if (string.IsNullOrWhiteSpace(d.Id) || !ids.Add(d.Id))
                    throw new ArgumentException("Expected unique nonblank defect IDs.", nameof(defects));
                if (d.FromMm < 0 || d.FromMm >= d.ToMm || d.ToMm > lengthMm)
                    throw new ArgumentOutOfRangeException(nameof(defects), "Invalid defect interval.");
                sorted[i] = d;
            }

            Array.Sort(sorted, (a, b) => a.FromMm != b.FromMm
                ? a.FromMm.CompareTo(b.FromMm) : string.CompareOrdinal(a.Id, b.Id));

            long cursor = 0, usable = 0, start = 0, end = 0;
            void AddGap(long until)
            {
                if (until <= cursor) return;
                long gap = until - cursor;
                usable = checked(usable + gap);
                if (gap > end - start)
                {
                    start = cursor;
                    end = until;
                }
            }

            // Only count gaps outside the union. Nested defects never rewind the cursor.
            foreach (var defect in sorted)
            {
                AddGap(defect.FromMm);
                cursor = Math.Max(cursor, defect.ToMm);
            }
            AddGap(lengthMm);
            return (status, new Report(usable, start, end, requiredMm));
        }
    }
}
