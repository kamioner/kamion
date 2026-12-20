using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10211 · Dostęp do palet od tyłu: niezależne rzędy naczepy liczone od drzwi
    // (indeks 0 = paleta przy samych drzwiach, pierwsza do wyjęcia). Dla kolejności
    // torów (postoje w kolejności wejścia) wyznacza na każdym postoju palety,
    // które trzeba chwilowo wyjąć, by dostać się do dostawy. Paleta dostarczona
    // opuszcza rząd na stałe, pozostałe palety wracają na swoje miejsca w pierwotnej
    // kolejności. Paleta zasłaniająca wspólna dla kilku dostaw na jednym postoju
    // jest liczona raz na postój. Kolejność zdarzeń zachowana (postoje i dostawy
    // w kolejności wejścia); pozostałe remisy rozstrzygane po ID ordinal.
    // Wejście nie jest modyfikowane.
    public static class ArcheryRearUnload
    {
        public enum Outcome { FitBlocked, InvalidData, Infeasible, Unloaded }

        // Rząd od drzwi naczepy: PalletIds[0] leży najbliżej drzwi.
        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> PalletIds;

            public Row(string id, IReadOnlyList<string> palletIds)
            {
                Id = id;
                PalletIds = palletIds;
            }
        }

        // Postój dla jednego toru; dostawy realizowane w kolejności wejścia.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly string LaneId;
            public readonly IReadOnlyList<Delivery> Deliveries;

            public Stop(string id, string laneId, IReadOnlyList<Delivery> deliveries)
            {
                Id = id;
                LaneId = laneId;
                Deliveries = deliveries;
            }
        }

        public readonly struct Delivery
        {
            public readonly string Id;
            public readonly string PalletId;

            public Delivery(string id, string palletId)
            {
                Id = id;
                PalletId = palletId;
            }
        }

        // Paleta chwilowo wyjęta na czas dostawy (Depth = liczba palet między nią a drzwiami).
        public readonly struct Removal
        {
            public readonly string PalletId;
            public readonly string RowId;
            public readonly int Depth;

            internal Removal(string palletId, string rowId, int depth)
            {
                PalletId = palletId;
                RowId = rowId;
                Depth = depth;
            }
        }

        public sealed class DeliveryReport
        {
            public readonly string DeliveryId;
            public readonly string PalletId;
            public readonly string RowId;
            public readonly int DepthFromDoor;

            internal DeliveryReport(string deliveryId, string palletId, string rowId, int depthFromDoor)
            {
                DeliveryId = deliveryId;
                PalletId = palletId;
                RowId = rowId;
                DepthFromDoor = depthFromDoor;
            }
        }

        public sealed class StopReport
        {
            public readonly string StopId;
            public readonly string LaneId;
            public readonly IReadOnlyList<DeliveryReport> Deliveries;
            // Chwilowe wyjęcia na tym postoju: raz na paletę, posortowane po
            // (RowId ordinal, Depth rosnąco) — kolejność wyjmowania od drzwi.
            public readonly IReadOnlyList<Removal> TemporaryRemovals;

            internal StopReport(
                string stopId,
                string laneId,
                List<DeliveryReport> deliveries,
                List<Removal> temporaryRemovals)
            {
                StopId = stopId;
                LaneId = laneId;
                Deliveries = deliveries.AsReadOnly();
                TemporaryRemovals = temporaryRemovals.AsReadOnly();
            }
        }

        // Stan rzędu po zakończeniu postoju (dostarczone usunięte, reszta w kolejności).
        public sealed class RowSnapshot
        {
            public readonly string RowId;
            public readonly IReadOnlyList<string> Pallets;

            internal RowSnapshot(string rowId, List<string> pallets)
            {
                RowId = rowId;
                Pallets = pallets.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public readonly IReadOnlyList<StopReport> Stops;
            public readonly IReadOnlyList<RowSnapshot> RemainingRows;
            public readonly bool Complete;
            // Wypełnione tylko przy Infeasible: dostawa palety już dostarczonej wcześniej.
            public readonly int FailedStopIndex;
            public readonly string FailedStopId;
            public readonly string FailedDeliveryId;
            public readonly string FailedPalletId;

            internal Report(
                List<StopReport> stops,
                List<RowSnapshot> remainingRows,
                bool complete,
                int failedStopIndex,
                string failedStopId,
                string failedDeliveryId,
                string failedPalletId)
            {
                Stops = stops.AsReadOnly();
                RemainingRows = remainingRows.AsReadOnly();
                Complete = complete;
                FailedStopIndex = failedStopIndex;
                FailedStopId = failedStopId;
                FailedDeliveryId = failedDeliveryId;
                FailedPalletId = failedPalletId;
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolekcje, puste/błędne/duplikatowe ID, nieznane odwołania
        // do palet, puste listy) dają InvalidData bez wyniku. Dostawa palety, która nie
        // jest już na naczepie (dostarczona na wcześniejszym postoju), to poprawne dane
        // i niewykonalność: Infeasible z raportem postojów wykonanych i oznaczeniem błędu.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Row> rows,
            IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (rows == null || stops == null)
                return (fit.Status, Outcome.InvalidData, null);

            // Rzędy: ID unikalne, palety bez duplikatów w rzędzie i między rzędami.
            var workingRows = new List<List<string>>(rows.Count);
            var rowIds = new List<string>(rows.Count);
            var rowIndexById = new Dictionary<string, int>(rows.Count, StringComparer.Ordinal);
            var rowOfPallet = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (!IsValidId(row.Id) || rowIndexById.ContainsKey(row.Id) || row.PalletIds == null)
                    return (fit.Status, Outcome.InvalidData, null);

                var copy = new List<string>(row.PalletIds.Count);
                for (int j = 0; j < row.PalletIds.Count; j++)
                {
                    string palletId = row.PalletIds[j];
                    if (!IsValidId(palletId) || rowOfPallet.ContainsKey(palletId))
                        return (fit.Status, Outcome.InvalidData, null);

                    rowOfPallet.Add(palletId, row.Id);
                    copy.Add(palletId);
                }

                rowIndexById.Add(row.Id, i);
                workingRows.Add(copy);
                rowIds.Add(row.Id);
            }

            // Postoje i dostawy: ID unikalne, odwołania do istniejących palet.
            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            var deliveryIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                if (!IsValidId(stop.Id) || !stopIds.Add(stop.Id) || !IsValidId(stop.LaneId) ||
                    stop.Deliveries == null || stop.Deliveries.Count == 0)
                    return (fit.Status, Outcome.InvalidData, null);

                for (int j = 0; j < stop.Deliveries.Count; j++)
                {
                    var delivery = stop.Deliveries[j];
                    if (!IsValidId(delivery.Id) || !deliveryIds.Add(delivery.Id) ||
                        !IsValidId(delivery.PalletId) || !rowOfPallet.ContainsKey(delivery.PalletId))
                        return (fit.Status, Outcome.InvalidData, null);
                }
            }

            var stopReports = new List<StopReport>(stops.Count);
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                var deliveries = new List<DeliveryReport>(stop.Deliveries.Count);
                // Wspólna przeszkoda liczona raz na postój: słownik po PalletId.
                var removals = new Dictionary<string, Removal>(StringComparer.Ordinal);

                for (int j = 0; j < stop.Deliveries.Count; j++)
                {
                    var delivery = stop.Deliveries[j];
                    if (!rowOfPallet.TryGetValue(delivery.PalletId, out string rowId))
                    {
                        // Paleta istniała w danych, ale została dostarczona wcześniej.
                        return (fit.Status, Outcome.Infeasible, new Report(
                            stopReports, SnapshotRows(rowIds, workingRows), false,
                            i, stop.Id, delivery.Id, delivery.PalletId));
                    }

                    int rowIndex = rowIndexById[rowId];
                    var row = workingRows[rowIndex];
                    int depth = row.IndexOf(delivery.PalletId);
                    if (depth < 0)
                        return (fit.Status, Outcome.InvalidData, null);

                    for (int k = 0; k < depth; k++)
                    {
                        string blocker = row[k];
                        if (!removals.ContainsKey(blocker))
                            removals.Add(blocker, new Removal(blocker, rowId, k));
                    }

                    deliveries.Add(new DeliveryReport(delivery.Id, delivery.PalletId, rowId, depth));

                    // Dostarczona paleta opuszcza rząd; reszta zachowuje kolejność.
                    row.RemoveAt(depth);
                    rowOfPallet.Remove(delivery.PalletId);
                }

                var removalList = new List<Removal>(removals.Values);
                removalList.Sort((a, b) =>
                {
                    int byRow = string.CompareOrdinal(a.RowId, b.RowId);
                    return byRow != 0 ? byRow : a.Depth.CompareTo(b.Depth);
                });

                stopReports.Add(new StopReport(stop.Id, stop.LaneId, deliveries, removalList));
            }

            return (fit.Status, Outcome.Unloaded,
                new Report(stopReports, SnapshotRows(rowIds, workingRows), true, -1, null, null, null));
        }

        private static List<RowSnapshot> SnapshotRows(List<string> rowIds, List<List<string>> workingRows)
        {
            var snapshots = new List<RowSnapshot>(rowIds.Count);
            for (int i = 0; i < rowIds.Count; i++)
                snapshots.Add(new RowSnapshot(rowIds[i], new List<string>(workingRows[i])));
            return snapshots;
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
