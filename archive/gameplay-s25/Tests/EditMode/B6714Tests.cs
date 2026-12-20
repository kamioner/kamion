using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingBackhaul;

namespace Game.Tests
{
    // WORKING_VALUE: all manifests and limits are synthetic.
    public sealed class B6714Tests
    {
        const CargoFit.Feature Fit = CargoFit.Feature.Pallets;
        static readonly string[] Empty = Array.Empty<string>();
        static readonly Pallet[] Stock = {
            new Pallet("A", 6, 2), new Pallet("B", 4, 1),
            new Pallet("a", 5, 2), new Pallet("Z", 1, 1)
        };

        [Test]
        public void FullTrailerExchangesBeforeLoadingAndReplays()
        {
            var start = new[] { "A", "B" };
            var unload = new[] { "A", "B" };
            var returns = new[] { "a", "Z" };
            var route = new[] {
                new Stop("z", unload, returns),
                new Stop("a", new[] { "a" }, new[] { "A" })
            };
            for (int run = 0; run < 2; run++)
            {
                var result = Check(Fit | CargoFit.Feature.Refrigeration, 10, 3, Stock, start, route);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.IsNull(result.Operation.FirstFailure);
                Assert.AreEqual(2, result.Operation.Completed.Count);
                Assert.AreEqual(("z", 6L, 3), result.Operation.Completed[0]);
                Assert.AreEqual(("a", 7L, 3), result.Operation.Completed[1]);
                Assert.AreEqual(new[] { "A", "B" }, start);
                Assert.AreEqual(new[] { "A", "B" }, unload);
                Assert.AreEqual(new[] { "a", "Z" }, returns);
            }
        }

        [Test]
        public void FirstAbsentDeliveryStopsBeforeReturns()
        {
            var route = new[] {
                new Stop("one", Empty, new[] { "A" }),
                new Stop("two", new[] { "A", "Z", "B" }, new[] { "Z" })
            };
            var op = Check(Fit, 10, 3, Stock, Empty, route).Operation;
            Assert.AreEqual(1, op.Completed.Count);
            Assert.AreEqual(("one", 6L, 2), op.Completed[0]);
            var f = op.FirstFailure.Value;
            Assert.AreEqual(("two", Phase.Delivery, 1, "Z", Reason.Absent),
                (f.StopId, f.Phase, f.Index, f.PalletId, f.Reason));
        }

        [Test]
        public void DuplicateReturnIsAnIllegalMove()
        {
            var stop = new Stop("s", Empty, new[] { "B", "B" });
            var op = Check(Fit, 10, 3, Stock, Empty, new[] { stop }).Operation;
            var f = op.FirstFailure.Value;
            Assert.AreEqual((Phase.Return, 1, "B", Reason.AlreadyLoaded),
                (f.Phase, f.Index, f.PalletId, f.Reason));
            Assert.AreEqual(0, op.Completed.Count);
        }

        [Test]
        public void InitialLoadCannotBorrowSpaceFromFirstDelivery()
        {
            var stop = new Stop("s", new[] { "A" }, Empty);
            var op = Check(Fit, 10, 2, Stock, new[] { "A", "B" }, new[] { stop }).Operation;
            var f = op.FirstFailure.Value;
            Assert.AreEqual((Phase.Initial, 1, "B", Reason.SlotLimit),
                (f.Phase, f.Index, f.PalletId, f.Reason));
            Assert.AreEqual(0, op.Completed.Count);
        }

        [Test]
        public void CapacityChecksCannotWrap()
        {
            foreach (bool mass in new[] { true, false })
            {
                var stock = new[] {
                    new Pallet("p", mass ? long.MaxValue : 1, mass ? 1 : int.MaxValue),
                    new Pallet("q", 1, 1)
                };
                var stop = new Stop("s", Empty, new[] { "q" });
                var op = Check(Fit, long.MaxValue, int.MaxValue, stock,
                    new[] { "p" }, new[] { stop }).Operation;
                var f = op.FirstFailure.Value;
                Assert.AreEqual(Phase.Return, f.Phase);
                Assert.AreEqual(mass ? Reason.MassLimit : Reason.SlotLimit, f.Reason);
            }
        }

        [Test]
        public void FitGatesOperationBeforeValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Check(feature, 0, 0, null, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Operation);
            }
        }

        [Test]
        public void InvalidDefinitionsLimitsAndReferences()
        {
            var stop = new Stop("s", Empty, Empty);
            var route = new[] { stop };
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Fit, 0, 1, Stock, Empty, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Fit, 1, -1, Stock, Empty, route));
            Assert.Throws<ArgumentNullException>(() => Check(Fit, 1, 1, Stock, null, route));
            Assert.Throws<ArgumentException>(() => Check(Fit, 1, 1, Stock, Empty, new[] { stop, stop }));
            Assert.Throws<ArgumentException>(() => Check(Fit, 1, 1, Stock, new[] { "?" }, route));
            foreach (var bad in new[] { Stock[0], new Pallet(" ", 1, 1),
                new Pallet("x", -1, 1), new Pallet("x", 1, 0) })
                Assert.Throws<ArgumentException>(() =>
                    Check(Fit, 1, 1, new[] { Stock[0], bad }, Empty, route));
        }
    }
}
