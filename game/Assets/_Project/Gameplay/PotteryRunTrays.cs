using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9503: tace dla partii we wspólnej wypalarni. Sztuki rozdzielane według
    // pracowni i serii; wiersze tej samej pary (pracownia, seria) są sumowane.
    // Liczby sztuk i pojemność tacy to całkowite wartości (przykłady WORKING_VALUE w testach).
    public static class PotteryRunTrays
    {
        public enum Outcome { CargoBlocked, InvalidData, Packed }

        // Wiersz zlecenia: sztuki jednej pary (pracownia, seria). Id unikalne w zbiorze (ordinal).
        public readonly struct Row
        {
            public readonly string Id;
            public readonly string WorkshopId;
            public readonly string SeriesId;
            public readonly long Pieces;

            public Row(string id, string workshopId, string seriesId, long pieces)
            {
                Id = id;
                WorkshopId = workshopId;
                SeriesId = seriesId;
                Pieces = pieces;
            }
        }

        // Jedna para (pracownia, seria) z sumą sztuk i podziałem na tace.
        // Tace nie są współdzielone między seriami — w szczególności dwie niepełne
        // serie jednej pracowni nigdy nie dzielą tacy.
        public sealed class GroupLoad
        {
            public string WorkshopId { get; }
            public string SeriesId { get; }
            public long Pieces { get; }          // suma wierszy pary
            public long FullTrays { get; }       // pełne tace (po capacity sztuk)
            public long PartialPieces { get; }   // sztuki na niepełnej tacy (0 = brak niepełnej)
            public long FreeOnLastTray { get; }  // wolne miejsca na ostatniej tacy grupy

            internal GroupLoad(string workshopId, string seriesId, long pieces, long capacity)
            {
                WorkshopId = workshopId;
                SeriesId = seriesId;
                Pieces = pieces;
                FullTrays = pieces / capacity;
                PartialPieces = pieces % capacity;
                FreeOnLastTray = PartialPieces > 0 ? capacity - PartialPieces : 0;
            }
        }

        public sealed class Result
        {
            public long TraysNeeded { get; }         // potrzebne tace (wszystkie grupy razem)
            public long FreeSlotsOnLastTray { get; } // wolne miejsca na ostatniej tacy
            public IReadOnlyList<GroupLoad> Groups { get; } // kolejność zdarzeń (pierwsze wystąpienie pary)

            internal Result(List<GroupLoad> groups, long traysNeeded)
            {
                Groups = groups.AsReadOnly();
                TraysNeeded = traysNeeded;
                FreeSlotsOnLastTray = groups[groups.Count - 1].FreeOnLastTray;
            }
        }

        // Dla każdej pary (pracownia, seria) sztuki z wszystkich jej wierszy są sumowane;
        // grupy przetwarzane w kolejności pierwszego wystąpienia (kolejność zdarzeń,
        // pozostałe remisy po ID ordinal). Grupa o n sztukach zajmuje n / capacity pełnych
        // tac oraz, gdy reszta n % capacity > 0, jedną niepełną tacę. Tace nie są
        // współdzielone między seriami — w szczególności dwie niepełne serie jednej
        // pracowni nie dzielą tacy. Zwracane są potrzebne tace i wolne miejsca na
        // ostatniej tacy (ostatnia grupa w kolejności zdarzeń). Przy Unknown/Incompatible
        // zwracany jest sam werdykt bez wyniku; błędne dane (zakresy, przepełnienia,
        // duplikaty ID, puste listy) to InvalidData, osobny wynik niż wypakowanie.
        // Wejście nie jest modyfikowane.
        public static (CargoFit.Verdict Fit, Outcome Status, Result Output) Pack(
            CargoFit.Feature? declared, long trayCapacity, IReadOnlyList<Row> rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (rows == null || rows.Count == 0 || trayCapacity <= 0)
                return (fit, Outcome.InvalidData, null);

            var rowIds = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(string WorkshopId, string SeriesId), long>();
            var order = new List<(string WorkshopId, string SeriesId)>();
            foreach (Row row in rows)
            {
                if (!ValidId(row.Id) || !rowIds.Add(row.Id) ||
                    !ValidId(row.WorkshopId) || !ValidId(row.SeriesId) || row.Pieces <= 0)
                    return (fit, Outcome.InvalidData, null);

                var key = (row.WorkshopId, row.SeriesId);
                if (!totals.TryGetValue(key, out long sum))
                {
                    totals.Add(key, row.Pieces);
                    order.Add(key);
                    continue;
                }

                try
                {
                    totals[key] = checked(sum + row.Pieces);
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }
            }

            var groups = new List<GroupLoad>(order.Count);
            long traysNeeded = 0;
            foreach (var key in order)
            {
                long pieces = totals[key];
                var group = new GroupLoad(key.WorkshopId, key.SeriesId, pieces, trayCapacity);
                try
                {
                    traysNeeded = checked(traysNeeded + group.FullTrays + (group.PartialPieces > 0 ? 1 : 0));
                }
                catch (OverflowException)
                {
                    return (fit, Outcome.InvalidData, null);
                }
                groups.Add(group);
            }

            return (fit, Outcome.Packed, new Result(groups, traysNeeded));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
