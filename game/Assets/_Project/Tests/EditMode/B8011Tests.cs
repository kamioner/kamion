using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerReturnLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loads and limits in grams.
    public class B8011Tests
    {
        const CargoFit.Feature Vehicle = CargoFit.Feature.Pallets;
        static readonly Pallet A = new Pallet("A", 60);
        static readonly Pallet B = new Pallet("B", 40);
        static readonly Pallet[] Empty = new Pallet[0];
        static readonly string[] None = new string[0];

        [Test]
        public void DeliveryFreesBothLimitsBeforePickup()
        {
            var initial = new[] { B, A };
            var returns = new[] { new Pallet("C", 60) };
            var stops = new[] { new Stop("Z", new[] { "A" }, returns) };
            for (int run = 0; run < 2; run++)
            {
                var r = Check(Vehicle, 2, 100, initial, stops);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Verdict);
                Assert.AreEqual(Outcome.Completed, r.Operation.Status);
                Assert.AreEqual(Limit.None, r.Operation.Exceeded);
                Assert.AreEqual(100L, r.Operation.LastGrams);
                Assert.AreEqual(2, r.Operation.LastSlots);
                Assert.AreEqual("B,C", string.Join(",", r.Operation.LastPalletIds));
            }
            Assert.AreEqual("B", initial[0].Id);
            Assert.AreEqual("A", stops[0].Deliver[0]);
            Assert.AreEqual("C", returns[0].Id);
        }

        [Test]
        public void FirstFailureKeepsPostDeliverySnapshot()
        {
            var stops = new[] {
                new Stop("Z", new[] { "B" }, new[] { new Pallet("D", 10), new Pallet("C", 31) }),
                new Stop("A", new[] { "A" }, new[] { new Pallet("E", 200) })
            };
            var r = Check(Vehicle, 2, 100, new[] { A, B }, stops).Operation;
            Assert.AreEqual(Outcome.OverCapacity, r.Status);
            Assert.AreEqual("Z", r.FailedStopId);
            Assert.AreEqual(Limit.Slots | Limit.Mass, r.Exceeded);
            Assert.AreEqual(1, r.ExcessSlots);
            Assert.AreEqual(1L, r.ExcessGrams);
            Assert.AreEqual(60L, r.LastGrams);
            Assert.AreEqual("A", string.Join(",", r.LastPalletIds));
        }

        [Test]
        public void SingleLimitsAndInitialFailure()
        {
            var r = Check(Vehicle, 1, 100, new[] { A, B }, new Stop[0]).Operation;
            Assert.AreEqual(Limit.Slots, r.Exceeded);
            Assert.AreEqual(0L, r.ExcessGrams);
            Assert.AreEqual(0, r.LastSlots);
            Assert.AreEqual(null, r.FailedStopId);
            r = Check(Vehicle, 2, 99, new[] { A },
                new[] { new Stop("S", None, new[] { B }) }).Operation;
            Assert.AreEqual(Limit.Mass, r.Exceeded);
            Assert.AreEqual(0, r.ExcessSlots);
            Assert.AreEqual(1L, r.ExcessGrams);
        }

        [Test]
        public void LaterDeliveryUsesEarlierReturnAndOrdinalIds()
        {
            var stops = new[] {
                new Stop("Z", None, new[] { B, new Pallet("a", 1) }),
                new Stop("A", new[] { "B" }, Empty)
            };
            var r = Check(Vehicle, 3, 101, new[] { A }, stops).Operation;
            Assert.AreEqual(Outcome.Completed, r.Status);
            Assert.AreEqual("A,a", string.Join(",", r.LastPalletIds));
            Assert.AreEqual(61L, r.LastGrams);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var r = Check(null, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Verdict);
            Assert.AreEqual(null, r.Operation);
            r = Check((CargoFit.Feature)128, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Verdict);
            Assert.AreEqual(null, r.Operation);
            r = Check(CargoFit.Feature.Refrigeration, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Verdict);
            Assert.AreEqual(null, r.Operation);
        }

        [Test]
        public void InvalidDefinitionsAndDeliveries()
        {
            var s = new Stop("S", None, Empty);
            void Reject(params Stop[] stops) =>
                Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 1, 60, new[] { A }, stops).Operation.Status);
            Reject(s, s);
            Reject(default(Stop));
            Reject(new Stop(" ", None, Empty));
            Reject(new Stop("S", null, Empty));
            Reject(new Stop("S", None, null));
            Reject(new Stop("S", new[] { "B" }, Empty));
            Reject(new Stop("S", new[] { "A", "A" }, Empty));
            Reject(new Stop("S", new[] { "A" }, new[] { A }));
            Reject(new Stop("S", None, new[] { B, B }));
            Reject(new Stop("S", None, new[] { new Pallet(null, 1) }));
            Reject(new Stop("S", None, new[] { B }), new Stop("T", None, new[] { A }));
        }

        [Test]
        public void InvalidRangesAndOverflow()
        {
            var stops = new Stop[0];
            var heavy = new[] { new Pallet("H", long.MaxValue) };
            Assert.AreEqual(Outcome.Completed, Check(Vehicle, 1, long.MaxValue, heavy, stops).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 2, long.MaxValue, heavy,
                new[] { new Stop("S", None, new[] { A }) }).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 0, 1, Empty, stops).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 1, -1, Empty, stops).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 1, 1, null, stops).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 1, 1, Empty, null).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Vehicle, 1, 1, new[] { new Pallet("X", 0) }, stops).Operation.Status);
        }
    }
}
