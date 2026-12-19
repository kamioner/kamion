using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-8705 · Okno załadunku: najwcześniejszy wolny przedział obsługi na rampie
    // w jej godzinach pracy, po przyjeździe pojazdu. Czas w ciągłych minutach
    // symulacji, przedziały półotwarte [od, do).
    public static class DairyHaulDock
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSlot, Found }

        // Godziny pracy rampy [Open, Close).
        public readonly struct Window
        {
            public readonly long Open, Close;
            public Window(long open, long close) => (Open, Close) = (open, close);
        }

        // Blokada rampy [Start, End) z identyfikatorem zdarzenia.
        public readonly struct Blockade
        {
            public readonly string Id;
            public readonly long Start, End;
            public Blockade(string id, long start, long end) => (Id, Start, End) = (id, start, end);
        }

        public readonly struct Ramp
        {
            public readonly string Id;
            public readonly Window Hours;
            public readonly IReadOnlyList<Blockade> Blockades;

            public Ramp(string id, Window hours, IReadOnlyList<Blockade> blockades)
                => (Id, Hours, Blockades) = (id, hours, blockades);
        }

        // Znaleziony przedział obsługi [Start, End) na rampie RampId.
        public readonly struct Slot
        {
            public readonly string RampId;
            public readonly long Start, End;

            internal Slot(string rampId, long start, long end)
                => (RampId, Start, End) = (rampId, start, end);
        }

        // Najwcześniejszy wolny przedział obsługi długości serviceMinutes w godzinach
        // pracy ramp, nie wcześniej niż arrivalMinute. Nakładające się blokady są
        // scalane; obsługa kończąca się dokładnie na początku blokady lub na granicy
        // okna jest dopuszczalna. Remisy ramp o tym samym początku: po ID ordinal.
        // Wejście nie jest modyfikowane. Unknown/Incompatible zwracane bez wyniku.
        public static (Outcome Status, Slot? Slot) Find(
            CargoFit.Feature? declared, long arrivalMinute, long serviceMinutes,
            IReadOnlyList<Ramp> ramps)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);

            if (ramps == null || arrivalMinute < 0 || serviceMinutes <= 0)
                return (Outcome.InvalidData, null);

            var rampIds = new HashSet<string>(StringComparer.Ordinal);
            Slot? best = null;
            foreach (var ramp in ramps)
            {
                if (!ValidId(ramp.Id) || !rampIds.Add(ramp.Id) ||
                    ramp.Hours.Open < 0 || ramp.Hours.Close <= ramp.Hours.Open ||
                    ramp.Blockades == null)
                    return (Outcome.InvalidData, null);

                // Kopia — lista wejściowa nie jest sortowana w miejscu.
                // Zdarzenia po (początek, ID ordinal).
                var blocks = new List<Blockade>(ramp.Blockades);
                var blockIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var block in blocks)
                    if (!ValidId(block.Id) || !blockIds.Add(block.Id) ||
                        block.Start < 0 || block.End <= block.Start)
                        return (Outcome.InvalidData, null);
                blocks.Sort((a, b) => a.Start != b.Start
                    ? a.Start.CompareTo(b.Start)
                    : string.CompareOrdinal(a.Id, b.Id));

                // Scalenie nakładających się blokad (przedziały półotwarte).
                var merged = new List<Blockade>(blocks.Count);
                foreach (var block in blocks)
                {
                    int last = merged.Count - 1;
                    if (last >= 0 && block.Start <= merged[last].End)
                    {
                        if (block.End > merged[last].End)
                            merged[last] = new Blockade(merged[last].Id, merged[last].Start, block.End);
                    }
                    else merged.Add(block);
                }

                long start = Math.Max(arrivalMinute, ramp.Hours.Open);
                foreach (var block in merged)
                {
                    if (block.End <= start) continue;
                    // Koniec obsługi dokładnie na początku blokady — mieści się.
                    if (Fits(start, serviceMinutes, block.Start)) break;
                    start = block.End;
                }

                if (!Fits(start, serviceMinutes, ramp.Hours.Close)) continue;
                var slot = new Slot(ramp.Id, start, checked(start + serviceMinutes));
                if (!best.HasValue || slot.Start < best.Value.Start ||
                    (slot.Start == best.Value.Start &&
                     string.CompareOrdinal(ramp.Id, best.Value.RampId) < 0))
                    best = slot;
            }
            return (best.HasValue ? Outcome.Found : Outcome.NoSlot, best);
        }

        // Przedział [start, start + duration) mieści się przed limit bez przepełnienia.
        static bool Fits(long start, long duration, long limit)
            => start <= long.MaxValue - duration && start + duration <= limit;

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
