using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9908 · Ławki do windy: dzieli kolejkę palet ze złożonymi ławkami unihokeja
    // na maksymalne kolejne partie do windy według masy (g) i miejsc (liczba palet
    // w partii). Wskazuje pierwszą paletę niemożliwą do przewiezienia (przekracza
    // limit pustej windy). Kolejność kolejki jest zachowana, partie powstają
    // zachłannie: do bieżącej partii dochodzi kolejna paleta, o ile mieści się
    // w limicie miejsc i masy; w przeciwnym razie partia jest domykana.
    // Wejście nie jest modyfikowane. Limity są domknięte (równe limitowi pasuje).
    public static class FloorballBenchLift
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Valid
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long MassG;

            public Pallet(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public sealed class Batch
        {
            public readonly int Index;
            public readonly IReadOnlyList<string> PalletIds;
            public readonly int PlacesUsed;
            public readonly long TotalMassG;
            public readonly long RemainingMassG;

            internal Batch(int index, List<string> palletIds, int placesUsed, long totalMassG, long remainingMassG)
            {
                Index = index;
                PalletIds = palletIds.AsReadOnly();
                PlacesUsed = placesUsed;
                TotalMassG = totalMassG;
                RemainingMassG = remainingMassG;
            }
        }

        public sealed class Report
        {
            public readonly int LiftPlaces;
            public readonly long LiftCapacityG;
            public readonly int QueueCount;
            public readonly IReadOnlyList<Batch> Batches;
            public readonly int BatchCount;
            public readonly string FirstImpossiblePalletId;
            public readonly bool IsFeasible;

            internal Report(
                int liftPlaces,
                long liftCapacityG,
                int queueCount,
                List<Batch> batches,
                string firstImpossiblePalletId)
            {
                LiftPlaces = liftPlaces;
                LiftCapacityG = liftCapacityG;
                QueueCount = queueCount;
                Batches = batches.AsReadOnly();
                BatchCount = batches.Count;
                FirstImpossiblePalletId = firstImpossiblePalletId;
                IsFeasible = firstImpossiblePalletId == null;
            }
        }

        // Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        // Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        // Błędne dane (null kolejka lub paleta, puste/białe/nieprzycięte/duplikatowe ID,
        // masa <= 0, liftPlaces <= 0, liftCapacityG <= 0) dają InvalidData bez wyniku.
        // Paleta cięższa niż liftCapacityG sama w sobie (pusta winda) jest niemożliwa:
        // daje Infeasible z wynikiem zawierającym partie sprzed niej i FirstImpossiblePalletId.
        // W przeciwnym razie Valid z maksymalnymi kolejnymi partiami.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> queue,
            int liftPlaces,
            long liftCapacityG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            if (queue == null || liftPlaces <= 0 || liftCapacityG <= 0L)
                return (fit.Status, Outcome.InvalidData, null);

            var ids = new HashSet<string>(queue.Count, StringComparer.Ordinal);
            for (int i = 0; i < queue.Count; i++)
            {
                var pallet = queue[i];
                if (!IsValidId(pallet.Id) || !ids.Add(pallet.Id) || pallet.MassG <= 0L)
                    return (fit.Status, Outcome.InvalidData, null);
            }

            var batches = new List<Batch>();
            var currentIds = new List<string>();
            long currentMassG = 0L;
            string firstImpossible = null;

            for (int i = 0; i < queue.Count; i++)
            {
                var pallet = queue[i];

                // Paleta zajmuje jedno miejsce; niemożliwa, gdy sama przekracza
                // limit masy pustej windy (miejsca przy liftPlaces >= 1 zawsze wystarczy).
                if (pallet.MassG > liftCapacityG)
                {
                    firstImpossible = pallet.Id;
                    break;
                }

                // Strzeżenie przed przepełnieniem: currentMassG <= liftCapacityG,
                // więc odejmowanie jest bezpieczne.
                long remaining = liftCapacityG - currentMassG;
                if (currentIds.Count >= liftPlaces || pallet.MassG > remaining)
                {
                    batches.Add(new Batch(
                        batches.Count,
                        currentIds,
                        currentIds.Count,
                        currentMassG,
                        remaining));
                    currentIds = new List<string>();
                    currentMassG = 0L;
                }

                currentIds.Add(pallet.Id);
                currentMassG += pallet.MassG;
            }

            if (currentIds.Count > 0)
            {
                batches.Add(new Batch(
                    batches.Count,
                    currentIds,
                    currentIds.Count,
                    currentMassG,
                    liftCapacityG - currentMassG));
            }

            var status = firstImpossible == null ? Outcome.Valid : Outcome.Infeasible;
            return (fit.Status, status, new Report(
                liftPlaces,
                liftCapacityG,
                queue.Count,
                batches,
                firstImpossible));
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
