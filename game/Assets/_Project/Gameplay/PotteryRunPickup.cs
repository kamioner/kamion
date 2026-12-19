using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9501: odbiór palet z pracowni garncarskich. Wszystkie czasy to ciągłe
    // całkowite minuty symulacji; okno załadunku pracowni to [Open, Close).
    public static class PotteryRunPickup
    {
        public enum Outcome { CargoBlocked, InvalidData, Loaded, Refused }

        public enum State { Loaded, Refused }

        // Partia oczekująca w pracowni. Id unikalne w zbiorze (ordinal).
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long ReadyMinute; // gotowość całej partii

            public Batch(string id, long readyMinute)
            {
                Id = id;
                ReadyMinute = readyMinute;
            }
        }

        // Zlecenie odbioru z jednej pracowni. BatchId musi odwoływać zdefiniowaną partię.
        public readonly struct Workshop
        {
            public readonly string Id;
            public readonly string BatchId;
            public readonly long ArrivalMinute; // dojazd do pracowni
            public readonly long OpenMinute;    // okno [Open, Close)
            public readonly long CloseMinute;
            public readonly long LoadMinutes;   // załadunek całej partii

            public Workshop(string id, string batchId, long arrivalMinute,
                long openMinute, long closeMinute, long loadMinutes)
            {
                Id = id;
                BatchId = batchId;
                ArrivalMinute = arrivalMinute;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                LoadMinutes = loadMinutes;
            }
        }

        // Postój w jednej pracowni. Wiersze zachowują kolejność zdarzeń wejściowych;
        // przy odmowie czasy nie są wynikiem (0).
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly State Status;
            public readonly long WaitMinutes;   // oczekiwanie od dojazdu do startu załadunku
            public readonly long LoadEndMinute; // koniec załadunku

            public Stop(string id, State status, long waitMinutes, long loadEndMinute)
            {
                Id = id;
                Status = status;
                WaitMinutes = waitMinutes;
                LoadEndMinute = loadEndMinute;
            }
        }

        // Dla każdej pracowni najwcześniejszy postój po dojeździe i gotowości całej
        // partii: start = max(dojazd, gotowość partii, otwarcie okna). Koniec załadunku
        // start + Load mieści się w oknie, gdy end <= Close (end == Close pasuje).
        // Przy Unknown/Incompatible zwracany jest sam werdykt bez wyniku; błędne dane
        // (zakresy, przepełnienia, duplikaty definicji, błędne odwołania) to InvalidData,
        // niezależne od odmowy (Refused). Wejście nie jest modyfikowane.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, IReadOnlyList<Workshop> workshops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (batches == null || batches.Count == 0 || workshops == null || workshops.Count == 0)
                return (fit, Outcome.InvalidData, null);

            var ready = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (Batch batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || ready.ContainsKey(batch.Id) || batch.ReadyMinute < 0)
                    return (fit, Outcome.InvalidData, null);
                ready.Add(batch.Id, batch.ReadyMinute);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var stops = new List<Stop>(workshops.Count);
            bool anyRefused = false;
            foreach (Workshop workshop in workshops)
            {
                if (string.IsNullOrWhiteSpace(workshop.Id) || !ids.Add(workshop.Id) ||
                    string.IsNullOrWhiteSpace(workshop.BatchId) || !ready.TryGetValue(workshop.BatchId, out long readyMinute) ||
                    workshop.ArrivalMinute < 0 || workshop.OpenMinute < 0 ||
                    workshop.CloseMinute < workshop.OpenMinute || workshop.LoadMinutes < 0)
                    return (fit, Outcome.InvalidData, null);

                long start = Math.Max(Math.Max(workshop.ArrivalMinute, readyMinute), workshop.OpenMinute);
                if (workshop.LoadMinutes > long.MaxValue - start)
                    return (fit, Outcome.InvalidData, null);

                long end = start + workshop.LoadMinutes;
                if (end > workshop.CloseMinute)
                {
                    anyRefused = true;
                    stops.Add(new Stop(workshop.Id, State.Refused, 0, 0));
                }
                else
                {
                    stops.Add(new Stop(workshop.Id, State.Loaded, start - workshop.ArrivalMinute, end));
                }
            }

            return (fit, anyRefused ? Outcome.Refused : Outcome.Loaded, stops.AsReadOnly());
        }
    }
}
