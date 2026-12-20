using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-8708 · Czas otwarcia drzwi: przycięcie otwarć różnych drzwi do okna kursu,
    // długość sumy przedziałów oraz najdłuższe ciągłe otwarcie dowolnych drzwi.
    // Czas w ciągłych minutach symulacji, przedziały półotwarte [od, do).
    public static class DairyHaulDoor
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoOpenings, Computed }

        // Jedno zdarzenie otwarcia drzwi [From, To) o identyfikatorze Id,
        // odwołujące się do zarejestrowanych drzwi DoorId.
        public readonly struct Opening
        {
            public readonly string Id;
            public readonly string DoorId;
            public readonly long From, To;

            public Opening(string id, string doorId, long from, long to)
                => (Id, DoorId, From, To) = (id, doorId, from, to);
        }

        // Wynik dla kursu: scalone przedziały [From, To) w kolejności chronologicznej.
        public readonly struct Report
        {
            public readonly long TotalOpenMinutes;         // suma długości scalonych przedziałów
            public readonly long LongestContinuousMinutes; // najdłuższe ciągłe otwarcie dowolnych drzwi
            public readonly long LongestFrom, LongestTo;   // ten okres; remis: pierwszy w kolejności zdarzeń
            public readonly IReadOnlyList<(long From, long To)> Periods;

            internal Report(long totalOpenMinutes, long longestContinuousMinutes,
                long longestFrom, long longestTo, IReadOnlyList<(long From, long To)> periods)
            {
                TotalOpenMinutes = totalOpenMinutes;
                LongestContinuousMinutes = longestContinuousMinutes;
                LongestFrom = longestFrom;
                LongestTo = longestTo;
                Periods = periods;
            }
        }

        // Otwarcia przycinane do okna kursu [courseStart, courseEnd); koniec obsługi na granicy
        // okna jest dopuszczalny, otwarcie wychodzące poza okno jest przycinane, a stykające
        // się otwarcia tworzą jeden okres bez przerwy. Zdarzenia zachowują kolejność wejściową
        // (lista nie jest sortowana w miejscu); remisy po (From, ID ordinal). Wejście nie jest
        // modyfikowane. Unknown/Incompatible zwracane bez wyniku; NoOpenings oznacza kurs
        // niewykonalny (żadne drzwi nieotwarte w czasie kursu) — odróżniony od błędnych danych.
        public static (Outcome Status, Report? Report) Evaluate(
            CargoFit.Feature? declared, long courseStart, long courseEnd,
            IReadOnlyList<string> doors, IReadOnlyList<Opening> openings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);

            if (courseStart < 0 || courseEnd <= courseStart || doors == null || openings == null)
                return (Outcome.InvalidData, null);

            var doorIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var door in doors)
                if (!ValidId(door) || !doorIds.Add(door))
                    return (Outcome.InvalidData, null);

            // Kopia — lista wejściowa nie jest modyfikowana ani sortowana w miejscu.
            var events = new List<Opening>(openings.Count);
            var eventIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var o in openings)
            {
                if (!ValidId(o.Id) || !eventIds.Add(o.Id) || !ValidId(o.DoorId) ||
                    !doorIds.Contains(o.DoorId) || o.From < 0 || o.To <= o.From)
                    return (Outcome.InvalidData, null);
                events.Add(o);
            }

            // Kolejność zdarzeń: po (From, ID ordinal).
            events.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            var periods = new List<(long From, long To)>(events.Count);
            foreach (var o in events)
            {
                long from = Math.Max(o.From, courseStart);
                long to = Math.Min(o.To, courseEnd);
                if (from >= to) continue; // przycięte do zera — poza oknem kursu

                int last = periods.Count - 1;
                if (last >= 0 && from <= periods[last].To)
                {
                    // Stykające się lub nakładające otwarcia: jeden okres bez przerwy.
                    if (to > periods[last].To) periods[last] = (periods[last].From, to);
                }
                else
                {
                    periods.Add((from, to));
                }
            }

            if (periods.Count == 0)
                return (Outcome.NoOpenings, null);

            long total = 0, longest = 0, longestFrom = 0, longestTo = 0;
            foreach (var p in periods)
            {
                // Przedziały rozłączne w [courseStart, courseEnd), więc suma mieści się w long.
                long length = checked(p.To - p.From);
                total = checked(total + length);
                if (length > longest) // remis: pierwszy okres w kolejności zdarzeń
                {
                    longest = length;
                    longestFrom = p.From;
                    longestTo = p.To;
                }
            }
            return (Outcome.Computed, new Report(total, longest, longestFrom, longestTo, periods));
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
