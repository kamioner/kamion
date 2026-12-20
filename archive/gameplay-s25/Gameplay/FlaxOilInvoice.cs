using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilInvoice
    {
        public readonly struct Farm
        {
            public readonly string Id;
            public readonly long AdvanceGr;

            public Farm(string id, long advanceGr)
            {
                Id = id;
                AdvanceGr = advanceGr;
            }
        }

        public readonly struct Batch
        {
            public readonly string Id, FarmId;
            public readonly long AcceptedGrams, FilledBottles;

            public Batch(string id, string farmId, long acceptedGrams, long filledBottles)
            {
                Id = id;
                FarmId = farmId;
                AcceptedGrams = acceptedGrams;
                FilledBottles = filledBottles;
            }
        }

        public readonly struct Line
        {
            public readonly Farm Farm;
            public readonly long AcceptedGrams, FilledBottles, StartedKg;
            public readonly long MassFeeGr, BottleFeeGr, TotalGr, DueGr, RefundGr;

            internal Line(Farm farm, long grams, long bottles, long perKgGr, long perBottleGr)
            {
                Farm = farm;
                AcceptedGrams = grams;
                FilledBottles = bottles;
                StartedKg = grams / 1000 + (grams % 1000 == 0 ? 0 : 1);
                checked
                {
                    MassFeeGr = StartedKg * perKgGr;
                    BottleFeeGr = bottles * perBottleGr;
                    TotalGr = MassFeeGr + BottleFeeGr;
                    DueGr = Math.Max(0L, TotalGr - farm.AdvanceGr);
                    RefundGr = Math.Max(0L, farm.AdvanceGr - TotalGr);
                }
            }
        }

        // Gr = grosze PLN. Brak kursu daje null zamiast listy pozycji.
        // Błędy danych zgodnego kursu: ArgumentException lub OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Line> Lines) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Farm> farms, IReadOnlyList<Batch> batches,
            long perKgGr, long perBottleGr)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (farms == null) throw new ArgumentNullException(nameof(farms));
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (perKgGr < 0) throw new ArgumentOutOfRangeException(nameof(perKgGr));
            if (perBottleGr < 0) throw new ArgumentOutOfRangeException(nameof(perBottleGr));

            var totals = new SortedDictionary<string, (Farm Farm, long Grams, long Bottles)>(
                StringComparer.Ordinal);
            foreach (var farm in farms)
            {
                if (string.IsNullOrWhiteSpace(farm.Id) || totals.ContainsKey(farm.Id))
                    throw new ArgumentException("Puste lub powtórzone ID gospodarstwa.", nameof(farms));
                if (farm.AdvanceGr < 0) throw new ArgumentOutOfRangeException(nameof(farms));
                totals.Add(farm.Id, (farm, 0, 0));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !seen.Add(batch.Id))
                    throw new ArgumentException("Puste lub powtórzone ID partii.", nameof(batches));
                if (batch.FarmId == null || !totals.TryGetValue(batch.FarmId, out var sum))
                    throw new ArgumentException("Nieznane gospodarstwo.", nameof(batches));
                if (batch.AcceptedGrams < 0 || batch.FilledBottles < 0)
                    throw new ArgumentOutOfRangeException(nameof(batches));

                totals[batch.FarmId] = (sum.Farm, checked(sum.Grams + batch.AcceptedGrams),
                    checked(sum.Bottles + batch.FilledBottles));
            }

            var lines = new List<Line>(totals.Count);
            foreach (var sum in totals.Values)
                lines.Add(new Line(sum.Farm, sum.Grams, sum.Bottles, perKgGr, perBottleGr));
            return (fit.Status, lines.AsReadOnly());
        }
    }
}
