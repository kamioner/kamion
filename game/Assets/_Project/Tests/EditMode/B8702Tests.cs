using System;
using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.DairyHaulLayer.Crate;
using Pallet = Game.Gameplay.DairyHaulLayer.Pallet;

namespace Game.Tests.EditMode
{
    // Fictional dairy pallet and crate sizes in mm and g (WORKING_VALUE).
    public sealed class B8702Tests
    {
        private const CargoFit.Feature ColdPallets =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        private static Pallet Eur() =>
            new Pallet("EUR", 1200, 800, 144, 25000L, 1800, 1000000L);

        private static Crate Milk() =>
            new Crate("MLEKO-400", 400, 300, 180, 12500L);

        [Test]
        public void TypicalRotatedLayoutGivesExactCapacity()
        {
            var result = DairyHaulLayer.Calculate(ColdPallets, Eur(), Milk());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(DairyHaulLayer.Outcome.Success, result.Status);
            Assert.IsTrue(result.Plan.HasValue);
            var plan = result.Plan.Value;
            Assert.AreEqual("EUR", plan.PalletId);
            Assert.AreEqual("MLEKO-400", plan.CrateId);
            Assert.IsTrue(plan.Rotated);
            Assert.AreEqual(4, plan.Columns);
            Assert.AreEqual(2, plan.Rows);
            Assert.AreEqual(8L, plan.PerLayer);
            Assert.AreEqual(9, plan.Layers);
            Assert.AreEqual(72L, plan.Capacity);
            Assert.AreEqual(9, plan.UsedLayers);
            Assert.AreEqual(8, plan.LastLayerCount);
            Assert.AreEqual(1764L, plan.HeightMm);
            Assert.AreEqual(925000L, plan.GrossG);
        }

        [Test]
        public void LastCrateReachesExactGrossLimitAndFits()
        {
            var pallet = new Pallet("EUR", 1200, 800, 144, 25000L, 1800, 625000L);
            var crate = new Crate("MLEKO-400", 400, 300, 180, 10000L);
            var result = DairyHaulLayer.Calculate(ColdPallets, pallet, crate);
            Assert.AreEqual(DairyHaulLayer.Outcome.Success, result.Status);
            var plan = result.Plan.Value;
            Assert.IsTrue(plan.Rotated);
            Assert.AreEqual(60L, plan.Capacity);
            Assert.AreEqual(8, plan.UsedLayers);
            Assert.AreEqual(4, plan.LastLayerCount);
            Assert.AreEqual(1584L, plan.HeightMm);
            Assert.AreEqual(625000L, plan.GrossG);

            var shortByOne = DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("EUR", 1200, 800, 144, 25000L, 1800, 624999L), crate);
            Assert.AreEqual(59L, shortByOne.Plan.Value.Capacity);
            Assert.AreEqual(615000L, shortByOne.Plan.Value.GrossG);
        }

        [Test]
        public void EqualCapacityKeepsUnrotatedLayout()
        {
            var square = new Crate("JOGURT-400", 400, 400, 180, 12500L);
            var result = DairyHaulLayer.Calculate(ColdPallets, Eur(), square);
            var plan = result.Plan.Value;
            Assert.IsFalse(plan.Rotated);
            Assert.AreEqual(3, plan.Columns);
            Assert.AreEqual(2, plan.Rows);
            Assert.AreEqual(6L, plan.PerLayer);
            Assert.AreEqual(54L, plan.Capacity);

            var massTied = DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("EUR", 1200, 800, 144, 25000L, 1800, 650000L), Milk());
            Assert.IsFalse(massTied.Plan.Value.Rotated);
            Assert.AreEqual(6L, massTied.Plan.Value.PerLayer);
            Assert.AreEqual(50L, massTied.Plan.Value.Capacity);
            Assert.AreEqual(650000L, massTied.Plan.Value.GrossG);
        }

        [Test]
        public void GateReturnsThreeCargoFitVerdictsWithoutResult()
        {
            var unknown = DairyHaulLayer.Calculate(null, Eur(), Milk());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(DairyHaulLayer.Outcome.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Plan.HasValue);

            var unknownBits = DairyHaulLayer.Calculate((CargoFit.Feature)8, Eur(), Milk());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsFalse(unknownBits.Plan.HasValue);

            var missingCold = DairyHaulLayer.Calculate(CargoFit.Feature.Pallets, Eur(), Milk());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missingCold.Fit);
            Assert.AreEqual(DairyHaulLayer.Outcome.Incompatible, missingCold.Status);
            Assert.IsFalse(missingCold.Plan.HasValue);

            var none = DairyHaulLayer.Calculate(CargoFit.Feature.None, Eur(), Milk());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Fit);
            Assert.IsFalse(none.Plan.HasValue);

            var extra = DairyHaulLayer.Calculate(
                ColdPallets | CargoFit.Feature.LooseBulk, Eur(), Milk());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Fit);
            Assert.AreEqual(72L, extra.Plan.Value.Capacity);

            var blockedInvalid = DairyHaulLayer.Calculate(null,
                new Pallet(" ", 0, 0, -1, -1L, 0, 0L), new Crate("", 0, 0, 0, 0L));
            Assert.AreEqual(DairyHaulLayer.Outcome.Unknown, blockedInvalid.Status);
            Assert.IsFalse(blockedInvalid.Plan.HasValue);
        }

        [Test]
        public void RejectsInvalidDataAndReportsInfeasibleSeparately()
        {
            Assert.AreEqual(DairyHaulLayer.Outcome.InvalidInput,
                DairyHaulLayer.Calculate(ColdPallets,
                    new Pallet(" ", 1200, 800, 144, 25000L, 1800, 1000000L), Milk()).Status);
            Assert.AreEqual(DairyHaulLayer.Outcome.InvalidInput,
                DairyHaulLayer.Calculate(ColdPallets, Eur(),
                    new Crate("", 400, 300, 180, 12500L)).Status);
            Assert.AreEqual(DairyHaulLayer.Outcome.InvalidInput,
                DairyHaulLayer.Calculate(ColdPallets,
                    new Pallet("EUR", 0, 800, 144, 25000L, 1800, 1000000L), Milk()).Status);
            Assert.AreEqual(DairyHaulLayer.Outcome.InvalidInput,
                DairyHaulLayer.Calculate(ColdPallets,
                    new Pallet("EUR", 1200, 800, -1, 25000L, 1800, 1000000L), Milk()).Status);
            Assert.AreEqual(DairyHaulLayer.Outcome.InvalidInput,
                DairyHaulLayer.Calculate(ColdPallets,
                    new Pallet("EUR", 1200, 800, 144, -1L, 1800, 1000000L), Milk()).Status);
            Assert.AreEqual(DairyHaulLayer.Outcome.InvalidInput,
                DairyHaulLayer.Calculate(ColdPallets, Eur(),
                    new Crate("MLEKO-400", 400, 300, 180, 0L)).Status);
            Assert.IsFalse(DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("EUR", 1200, 800, 144, 25000L, 1800, 1000000L),
                new Crate("MLEKO-400", 400, 300, 0, 12500L)).Plan.HasValue);

            var oversized = DairyHaulLayer.Calculate(ColdPallets, Eur(),
                new Crate("WANNA", 900, 900, 180, 12500L));
            Assert.AreEqual(CargoFit.Verdict.Compatible, oversized.Fit);
            Assert.AreEqual(DairyHaulLayer.Outcome.Infeasible, oversized.Status);
            Assert.IsFalse(oversized.Plan.HasValue);

            var heavy = DairyHaulLayer.Calculate(ColdPallets, Eur(),
                new Crate("MLEKO-400", 400, 300, 180, 980000L));
            Assert.AreEqual(DairyHaulLayer.Outcome.Infeasible, heavy.Status);

            var tallBase = DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("EUR", 1200, 800, 1800, 25000L, 1800, 1000000L), Milk());
            Assert.AreEqual(DairyHaulLayer.Outcome.Infeasible, tallBase.Status);

            var fullTare = DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("EUR", 1200, 800, 144, 1000000L, 1800, 1000000L), Milk());
            Assert.AreEqual(DairyHaulLayer.Outcome.Infeasible, fullTare.Status);
        }

        [Test]
        public void ExactHeightFitsAndHugeDeckDoesNotOverflow()
        {
            var exact = DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("EUR", 1200, 800, 144, 25000L, 1764, 1000000L), Milk());
            Assert.AreEqual(9, exact.Plan.Value.Layers);
            Assert.AreEqual(1764L, exact.Plan.Value.HeightMm);
            Assert.AreEqual(72L, exact.Plan.Value.Capacity);

            var huge = DairyHaulLayer.Calculate(ColdPallets,
                new Pallet("MAX", int.MaxValue, int.MaxValue, 0, 0L, 1, 3L),
                new Crate("ONE", 1, 1, 1, 1L));
            Assert.AreEqual(DairyHaulLayer.Outcome.Success, huge.Status);
            Assert.AreEqual(3L, huge.Plan.Value.Capacity);
            Assert.AreEqual(3L, huge.Plan.Value.GrossG);
            Assert.IsFalse(huge.Plan.Value.Rotated);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var pallet = Eur();
            var crate = Milk();
            var first = DairyHaulLayer.Calculate(ColdPallets, pallet, crate);
            var second = DairyHaulLayer.Calculate(ColdPallets, pallet, crate);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Plan.Value.Capacity, second.Plan.Value.Capacity);
            Assert.AreEqual(first.Plan.Value.Rotated, second.Plan.Value.Rotated);
            Assert.AreEqual(first.Plan.Value.GrossG, second.Plan.Value.GrossG);
            Assert.AreEqual("EUR", pallet.Id);
            Assert.AreEqual(1200, pallet.LengthMm);
            Assert.AreEqual(25000L, pallet.TareG);
            Assert.AreEqual("MLEKO-400", crate.Id);
            Assert.AreEqual(400, crate.LengthMm);
            Assert.AreEqual(12500L, crate.MassG);
        }
    }
}
