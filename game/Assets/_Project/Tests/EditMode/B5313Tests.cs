using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomPickup;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet weights and capacities.
    public class B5313Tests
    {
        private const CargoFit.Feature Fits = CargoFit.Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();
        private static Pallet[] Catalog => new[] { new Pallet("A", 4), new Pallet("a", 6), new Pallet("Z", 8) };

        [Test]
        public void FullExchangeIsOrderedAndRepeatable()
        {
            var initial = new[] { "A", "a" };
            var returns = new[] { "Z", "A" };
            var stops = new[] {
                new Stop("z", new[] { "a", "A" }, returns),
                new Stop("b", new[] { "Z" }, Empty)
            };
            var run = Simulate(Fits | CargoFit.Feature.Refrigeration, 2, 12, Catalog, initial, stops);
            var r = run.Result;
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(Failure.None, r.Reason);
            Assert.IsNull(r.FirstOverload);
            Assert.AreEqual(2, r.PeakSlots);
            Assert.AreEqual(12, r.PeakKg);
            Assert.AreEqual(6, r.History.Count);
            int i = 0;
            foreach (var load in r.History)
            {
                Assert.AreEqual(new[] { 2, 1, 0, 1, 2, 1 }[i], load.Slots);
                Assert.AreEqual(new[] { 10, 4, 0, 8, 12, 4 }[i], load.Kg);
                Assert.AreEqual(new[] { null, "a", "A", "Z", "A", "Z" }[i++], load.PalletId);
            }
            CollectionAssert.AreEqual(new[] { "A", "a" }, initial);
            CollectionAssert.AreEqual(new[] { "Z", "A" }, returns);
            CollectionAssert.AreEqual(r.History, Simulate(Fits, 2, 12, Catalog, initial, stops).Result.History);
        }

        [TestCase(1, 12, Limit.Slots)]
        [TestCase(2, 10, Limit.Mass)]
        [TestCase(1, 10, Limit.Slots | Limit.Mass)]
        public void FirstExcessAndLaterPeaks(int slots, int kg, Limit expected)
        {
            var r = Simulate(Fits, slots, kg, Catalog, new[] { "A" },
                new[] { new Stop("s", Empty, new[] { "Z", "a" }) }).Result;
            Assert.AreEqual(Failure.Overload, r.Reason);
            Assert.AreEqual(expected, r.FirstExcess);
            Assert.AreEqual("Z", r.FirstOverload.Value.PalletId);
            Assert.AreEqual("s", r.FirstOverload.Value.StopId);
            Assert.AreEqual(3, r.PeakSlots);
            Assert.AreEqual(18, r.PeakKg);
        }

        [Test]
        public void InitialMassCannotWrap()
        {
            var pallets = new[] { new Pallet("A", int.MaxValue), new Pallet("B", 1) };
            var r = Simulate(Fits, 2, int.MaxValue, pallets, new[] { "A", "B" }, Array.Empty<Stop>()).Result;
            Assert.AreEqual(Phase.Initial, r.FirstOverload.Value.Phase);
            Assert.AreEqual(Limit.Mass, r.FirstExcess);
            Assert.AreEqual(1L + int.MaxValue, r.PeakKg);
        }

        [Test]
        public void AbsentDeliveryCannotBeSuppliedByLaterPickup()
        {
            var r = Simulate(Fits, 1, 8, Catalog, Empty,
                new[] { new Stop("s", new[] { "Z" }, new[] { "Z" }) }).Result;
            Assert.AreEqual(Failure.Absent, r.Reason);
            Assert.AreEqual("Z", r.RejectedMove.Value.PalletId);
            Assert.AreEqual(1, r.History.Count);
            Assert.AreEqual(0, r.PeakKg);
        }

        [Test]
        public void PickupCannotDuplicateCargo()
        {
            var r = Simulate(Fits, 1, 4, Catalog, new[] { "A" },
                new[] { new Stop("s", Empty, new[] { "A" }) }).Result;
            Assert.AreEqual(Failure.AlreadyLoaded, r.Reason);
            Assert.AreEqual(Limit.None, r.FirstExcess);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)128, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(object declaration, CargoFit.Verdict expected)
        {
            var run = Simulate((CargoFit.Feature?)declaration, 0, 0, null, null, null);
            Assert.AreEqual(expected, run.Status);
            Assert.IsNull(run.Result);
        }

        [Test]
        public void InvalidInputIsNotARejectedMove()
        {
            var stops = Array.Empty<Stop>();
            var s = new Stop("s", Empty, Empty);
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Fits, 0, 1, Catalog, Empty, stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Fits, 1, -1, Catalog, Empty, stops));
            Assert.Throws<ArgumentNullException>(() => Simulate(Fits, 1, 1, Catalog, null, stops));
            Assert.Throws<ArgumentException>(() => Simulate(Fits, 1, 1, new[] { Catalog[0], Catalog[0] }, Empty, stops));
            Assert.Throws<ArgumentException>(() => Simulate(Fits, 1, 1, new[] { new Pallet(" ", 1) }, Empty, stops));
            Assert.Throws<ArgumentException>(() => Simulate(Fits, 1, 1, new[] { new Pallet("A", 0) }, Empty, stops));
            Assert.Throws<ArgumentException>(() => Simulate(Fits, 1, 1, Catalog, new[] { "A", "A" }, stops));
            Assert.Throws<ArgumentException>(() => Simulate(Fits, 1, 1, Catalog, Empty, new[] { s, s }));
            Assert.Throws<ArgumentException>(() => Simulate(Fits, 1, 1, Catalog, Empty,
                new[] { new Stop("s", new[] { "A" }, new[] { "?" }) }));
        }
    }
}
