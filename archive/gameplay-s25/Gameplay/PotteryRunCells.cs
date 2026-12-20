using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunCells
    {
        // Orientacja siatki kubków względem tacy: ucho (szerszy bok kubka) wzdłuż
        // długości albo wzdłuż szerokości tacy.
        public enum Orientation { HandleAlongLength, HandleAlongWidth }

        public enum Status { CargoBlocked, InvalidData, NoSolution, Fitted }

        // Definicja tacy: prostokąt o wymiarach wewnętrznych w mm. Id unikalne w zbiorze (ordinal).
        public readonly struct Tray
        {
            public readonly string Id;
            public readonly long InnerLengthMm;
            public readonly long InnerWidthMm;

            public Tray(string id, long innerLengthMm, long innerWidthMm)
            {
                Id = id;
                InnerLengthMm = innerLengthMm;
                InnerWidthMm = innerWidthMm;
            }
        }

        // Kubek: średnica korpusu i występ ucha poza korpus (mm). Szerokość kubka
        // z uchem to BodyDiameterMm + HandleProjectionMm.
        public readonly struct Mug
        {
            public readonly long BodyDiameterMm;
            public readonly long HandleProjectionMm;

            public Mug(long bodyDiameterMm, long handleProjectionMm)
            {
                BodyDiameterMm = bodyDiameterMm;
                HandleProjectionMm = handleProjectionMm;
            }
        }

        // Zdarzenie: zapytanie o konkretną tacę z preferowaną (wejściową) orientacją siatki.
        public readonly struct Request
        {
            public readonly string TrayId;
            public readonly Orientation Preferred;

            public Request(string trayId, Orientation preferred)
            {
                TrayId = trayId;
                Preferred = preferred;
            }
        }

        // Plan jednej tacy: liczba kubków, wybrana orientacja i siatka
        // (Columns wzdłuż długości tacy, Rows wzdłuż szerokości).
        public readonly struct CellPlan
        {
            public readonly string TrayId;
            public readonly long Capacity;
            public readonly Orientation Chosen;
            public readonly long Columns;
            public readonly long Rows;

            public CellPlan(string trayId, long capacity, Orientation chosen, long columns, long rows)
            {
                TrayId = trayId;
                Capacity = capacity;
                Chosen = chosen;
                Columns = columns;
                Rows = rows;
            }
        }

        // Plans zachowuje kolejność zdarzeń (requests). NoSolution zachowuje plany,
        // ale co najmniej jedna taca nie mieści ani jednego kubka (Capacity 0).
        // Unknown i Incompatible zwracają werdykt bez wyniku; błędne dane (zakresy,
        // przepełnienia, duplikaty definicji, błędne odwołania) dają InvalidData.
        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<CellPlan> Plans) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Tray> trays, Mug mug, long dividerMm,
            IReadOnlyList<Request> requests)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null);

            if (trays == null || requests == null || mug.BodyDiameterMm <= 0 ||
                mug.HandleProjectionMm < 0 || dividerMm < 0 ||
                mug.HandleProjectionMm > long.MaxValue - mug.BodyDiameterMm)
                return (fit, Status.InvalidData, null);

            var byId = new Dictionary<string, Tray>(StringComparer.Ordinal);
            foreach (var tray in trays)
            {
                if (string.IsNullOrWhiteSpace(tray.Id) || tray.InnerLengthMm <= 0 ||
                    tray.InnerWidthMm <= 0 || !byId.TryAdd(tray.Id, tray))
                    return (fit, Status.InvalidData, null);
            }

            foreach (var request in requests)
                if (string.IsNullOrWhiteSpace(request.TrayId) || !byId.ContainsKey(request.TrayId))
                    return (fit, Status.InvalidData, null);

            long handleWidth = mug.BodyDiameterMm + mug.HandleProjectionMm; // bezpieczne: sprawdzone wyżej
            var plans = new List<CellPlan>(requests.Count);
            bool anyEmpty = false;
            foreach (var request in requests)
            {
                var tray = byId[request.TrayId];
                long colsA = Cells(tray.InnerLengthMm, handleWidth, dividerMm);
                long rowsA = Cells(tray.InnerWidthMm, mug.BodyDiameterMm, dividerMm);
                long colsB = Cells(tray.InnerLengthMm, mug.BodyDiameterMm, dividerMm);
                long rowsB = Cells(tray.InnerWidthMm, handleWidth, dividerMm);

                long capA, capB;
                try
                {
                    capA = checked(colsA * rowsA);
                    capB = checked(colsB * rowsB);
                }
                catch (OverflowException)
                {
                    // Pojemność poza zakresem Int64 — dane poza zakresem wyniku.
                    return (fit, Status.InvalidData, null);
                }

                // Lepsza z dwóch jednolitych orientacji; przy remisie orientacja wejściowa.
                Orientation chosen = capA > capB ? Orientation.HandleAlongLength
                    : capB > capA ? Orientation.HandleAlongWidth
                    : request.Preferred;
                long capacity = Math.Max(capA, capB);
                long columns = chosen == Orientation.HandleAlongLength ? colsA : colsB;
                long rows = chosen == Orientation.HandleAlongLength ? rowsA : rowsB;
                if (capacity == 0)
                    anyEmpty = true;
                plans.Add(new CellPlan(request.TrayId, capacity, chosen, columns, rows));
            }

            return (fit, anyEmpty ? Status.NoSolution : Status.Fitted, plans.AsReadOnly());
        }

        // Maksymalna liczba komórek o rozstawie pitch na odcinku dim z przegrodą
        // divider między sąsiednimi komórkami: n*pitch + (n-1)*divider <= dim.
        // Pojedyncza komórka nie wymaga przegrody. Argumenty są nieujemne.
        private static long Cells(long dim, long pitch, long divider)
        {
            if (pitch > dim)
                return 0;
            long step;
            try
            {
                step = checked(pitch + divider);
            }
            catch (OverflowException)
            {
                // Krok przekracza zakres Int64, więc mieści się tylko jedna komórka.
                return 1;
            }
            return 1 + (dim - pitch) / step;
        }
    }
}
