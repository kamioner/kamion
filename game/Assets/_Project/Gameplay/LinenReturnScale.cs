using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenReturnScale
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly long UnitGrams;

            public Item(string id, long unitGrams) => (Id, UnitGrams) = (id, unitGrams);
        }

        public readonly struct Return
        {
            public readonly string ItemId;
            public readonly int Pieces;

            public Return(string itemId, int pieces) => (ItemId, Pieces) = (itemId, pieces);
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long GrossGrams, TareGrams, ToleranceGrams;
            public readonly IReadOnlyList<Return> Returns;

            public Pallet(string id, long grossGrams, long tareGrams, long toleranceGrams,
                IReadOnlyList<Return> returns)
            {
                Id = id;
                GrossGrams = grossGrams;
                TareGrams = tareGrams;
                ToleranceGrams = toleranceGrams;
                Returns = returns;
            }
        }

        public readonly struct Reading
        {
            public readonly string PalletId;
            public readonly long NetGrams, NominalGrams, DeviationGrams, ExcessGrams;

            internal Reading(Pallet pallet, long nominal)
            {
                PalletId = pallet.Id;
                NetGrams = pallet.GrossGrams - pallet.TareGrams;
                NominalGrams = nominal;
                // Both operands are nonnegative, so the difference cannot be long.MinValue.
                DeviationGrams = NetGrams - nominal;
                ExcessGrams = Math.Max(0L, Math.Abs(DeviationGrams) - pallet.ToleranceGrams);
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public IReadOnlyList<Reading> Readings { get; }
            public IReadOnlyList<Reading> Exceedances { get; }

            internal Result(CargoFit.Verdict verdict, List<Reading> readings)
            {
                Verdict = verdict;
                readings.Sort((a, b) => string.CompareOrdinal(a.PalletId, b.PalletId));
                Readings = readings.AsReadOnly();
                Exceedances = readings.FindAll(r => r.ExcessGrams > 0).AsReadOnly();
            }
        }

        // Only compatible trips validate the manifest. Invalid data throws ArgumentException
        // or OverflowException; an empty manifest has zero nominal mass.
        public static Result Weigh(CargoFit.Feature? declared, IReadOnlyList<Item> items,
            IReadOnlyList<Pallet> pallets)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var readings = new List<Reading>();
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, readings);

            if (items == null) throw new ArgumentNullException(nameof(items));
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));

            var masses = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.UnitGrams <= 0)
                    throw new ArgumentException("Expected item ID and positive unit mass.", nameof(items));
                masses.Add(item.Id, item.UnitGrams);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique pallet ID.", nameof(pallets));
                if (pallet.TareGrams < 0 || pallet.GrossGrams < pallet.TareGrams ||
                    pallet.ToleranceGrams < 0 || pallet.Returns == null)
                    throw new ArgumentException($"Invalid weighing data for {pallet.Id}.", nameof(pallets));

                long nominal = 0;
                foreach (var line in pallet.Returns)
                {
                    if (line.Pieces <= 0 || string.IsNullOrWhiteSpace(line.ItemId) ||
                        !masses.TryGetValue(line.ItemId, out long grams))
                        throw new ArgumentException($"Invalid return on {pallet.Id}.", nameof(pallets));
                    nominal = checked(nominal + grams * line.Pieces);
                }
                readings.Add(new Reading(pallet, nominal));
            }
            return new Result(verdict, readings);
        }
    }
}
