using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryBeltRestart
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Completed }

        public readonly struct Pause
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Pause(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        // All minutes use the same epoch. NoSolution means the finish exceeds Int64.
        public static (Outcome Status, long? FinishMinute) Calculate(
            CargoFit.Feature? declared, long startMinute, long targetKg, long kgPerMinute,
            IReadOnlyList<Pause> pauses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null);

            if (startMinute < 0 || targetKg < 0 || kgPerMinute <= 0 || pauses == null)
                return (Outcome.InvalidInput, null);

            var ordered = new Pause[pauses.Count];
            for (int i = 0; i < ordered.Length; i++)
            {
                var pause = pauses[i];
                if (string.IsNullOrWhiteSpace(pause.Id) || pause.FromMinute < 0 ||
                    pause.ToMinute <= pause.FromMinute)
                    return (Outcome.InvalidInput, null);
                ordered[i] = pause;
            }

            Array.Sort(ordered, (a, b) =>
            {
                int byStart = a.FromMinute.CompareTo(b.FromMinute);
                return byStart != 0 ? byStart : string.CompareOrdinal(a.Id, b.Id);
            });

            // Constant rate lets us retain progress in whole working minutes.
            long remaining = targetKg == 0 ? 0 : 1 + (targetKg - 1) / kgPerMinute;
            long cursor = startMinute;
            foreach (var pause in ordered)
            {
                if (remaining == 0 || pause.FromMinute - cursor >= remaining) break;
                if (pause.ToMinute <= cursor) continue;
                if (pause.FromMinute > cursor) remaining -= pause.FromMinute - cursor;
                cursor = pause.ToMinute;
            }

            if (remaining > long.MaxValue - cursor) return (Outcome.NoSolution, null);
            return (Outcome.Completed, cursor + remaining);
        }
    }
}
