using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsCable;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic lengths and cutting losses in mm.
    public class B7204Tests
    {
        private static Piece P(string id, long mm, string kind = "brake") => new Piece(id, kind, mm);

        [Test]
        public void BestFitUsesCurrentStockAndChargesEveryCut()
        {
            var stock = new[] { P("a", 100), P("b", 80), P("c", 52, "shift") };
            var orders = new[] { P("z", 50), P("a", 26), P("x", 51, "shift"), P("y", 50, "shift") };
            var run = ForPallets(Pallets | Refrigeration, stock, orders, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            var plan = run.Result;
            Assert.AreEqual(3, plan.Cuts.Count);
            Assert.AreEqual("z", plan.Cuts[0].Segment.Id);
            Assert.AreEqual("b", plan.Cuts[0].SpoolId);
            Assert.AreEqual(28L, plan.Cuts[0].RemainingMm);
            Assert.AreEqual("b", plan.Cuts[1].SpoolId);
            Assert.AreEqual(2L, plan.Cuts[1].LossMm);
            Assert.AreEqual(0L, plan.Cuts[1].RemainingMm);
            Assert.AreEqual("c", plan.Cuts[2].SpoolId);
            Assert.AreEqual(1, plan.Unfulfilled.Count);
            Assert.AreEqual("x", plan.Unfulfilled[0].Id);
            Assert.AreEqual(100L, plan.Remainders[0].LengthMm);
            Assert.AreEqual(0L, plan.Remainders[1].LengthMm);
            Assert.AreEqual(0L, plan.Remainders[2].LengthMm);
            Assert.AreEqual(80L, stock[1].LengthMm);
            Assert.AreEqual("z", orders[0].Id);
        }

        [Test]
        public void NoSplicingOrLossOnRejectedOrders()
        {
            var plan = ForPallets(Pallets, new[] { P("a", 6), P("b", 6) },
                new[] { P("z", 9), P("a", 6), P("b", 5) }, 1).Result;
            Assert.AreEqual(2, plan.Unfulfilled.Count);
            Assert.AreEqual("z", plan.Unfulfilled[0].Id);
            Assert.AreEqual("a", plan.Unfulfilled[1].Id);
            Assert.AreEqual("b", plan.Cuts[0].Segment.Id);
            Assert.AreEqual(0L, plan.Remainders[0].LengthMm);
            Assert.AreEqual(6L, plan.Remainders[1].LengthMm);
        }

        [Test]
        public void OrdinalTieIsRepeatableAcrossPermutations()
        {
            var stock = new[] { P("a", 10), P("Z", 10) };
            var orders = new[] { P("1", 10) };
            foreach (var input in new[] { stock, stock, new[] { stock[1], stock[0] } })
            {
                var plan = ForPallets(Pallets, input, orders, 0).Result;
                Assert.AreEqual("Z", plan.Cuts[0].SpoolId);
                Assert.AreEqual("Z", plan.Remainders[0].Id);
                Assert.AreEqual(10L, plan.Remainders[1].LengthMm);
            }
            Assert.AreEqual("a", stock[0].Id);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = ForPallets(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = ForPallets((CargoFit.Feature)9, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var rejected = ForPallets(None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenWithoutStock()
        {
            var empty = Array.Empty<Piece>();
            var duplicate = new[] { P("x", 1), P("x", 2, "shift") };
            Assert.Throws<ArgumentNullException>(() => ForPallets(Pallets, null, empty, 0));
            Assert.Throws<ArgumentNullException>(() => ForPallets(Pallets, empty, null, 0));
            Assert.Throws<ArgumentException>(() => ForPallets(Pallets, duplicate, empty, 0));
            Assert.Throws<ArgumentException>(() => ForPallets(Pallets, empty, duplicate, 0));
            Assert.Throws<ArgumentException>(() => ForPallets(Pallets, new[] { P(null, 1) }, empty, 0));
            Assert.Throws<ArgumentException>(() => ForPallets(Pallets, empty, new[] { P(" ", 1) }, 0));
            Assert.Throws<ArgumentException>(() => ForPallets(Pallets, empty, new[] { P("x", 1, "") }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ForPallets(Pallets, empty, empty, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ForPallets(Pallets, new[] { P("x", 0) }, empty, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ForPallets(Pallets, empty, new[] { P("x", -1) }, 0));
        }

        [Test]
        public void MaximumDemandAndOverflow()
        {
            var stock = new[] { P("s", long.MaxValue) };
            var order = new[] { P("o", long.MaxValue - 1) };
            Assert.AreEqual(0L, ForPallets(Pallets, stock, order, 1).Result.Remainders[0].LengthMm);
            Assert.Throws<ArgumentOutOfRangeException>(() => ForPallets(Pallets, stock, order, 2));
            Assert.AreEqual(1, ForPallets(Pallets, Array.Empty<Piece>(), order, 1).Result.Unfulfilled.Count);
        }
    }
}
