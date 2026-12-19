using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaWetReturn;

namespace Game.Tests.EditMode
{
    public class B9312Tests
    {
        // WORKING_VALUE — fictional pickup measurements in grams.
        private const CargoFit.Feature Truck = CargoFit.Feature.Pallets;

        private static Stop Pickup(string id, long dry, long gain, long tare = 1000)
        {
            return new Stop(id, new[] { new Pallet("p" + id, tare,
                new[] { new Item("i" + id, dry, gain) }) });
        }

        [Test]
        public void FirstExcessIncludesWholeStopButNoLaterPickup()
        {
            var route = new[]
            {
                Pickup("Z", 8000, 1000),
                new Stop("B", new[]
                {
                    new Pallet("pB", 500, new[] { new Item("x", 2000, 300), new Item("X", 1000, 200) }),
                    new Pallet("pb", 600, new[] { new Item("y", 400, 100) })
                }),
                Pickup("A", 5000, 500)
            };
            var result = Evaluate(Truck, 13000, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var load = result.Load.Value;
            Assert.AreEqual(19500L, load.DryTotalG);
            Assert.AreEqual(21600L, load.WetTotalG);
            Assert.AreEqual("B", load.FirstOverloadStopId);
            Assert.AreEqual(2100L, load.ExcessG);
            Assert.IsFalse(load.Feasible);
        }

        [Test]
        public void OneGramOfWaterChangesFeasibility()
        {
            var dry = Evaluate(Truck, 10000, new[] { Pickup("Z", 9000, 0) }).Load.Value;
            var wet = Evaluate(Truck, 10000, new[] { Pickup("Z", 9000, 1) }).Load.Value;
            Assert.IsTrue(dry.Feasible);
            Assert.IsNull(dry.FirstOverloadStopId);
            Assert.AreEqual(0L, dry.ExcessG);
            Assert.AreEqual(10000L, dry.WetTotalG);
            Assert.AreEqual(dry.WetTotalG, wet.DryTotalG);
            Assert.AreEqual(10001L, wet.WetTotalG);
            Assert.AreEqual("Z", wet.FirstOverloadStopId);
            Assert.AreEqual(1L, wet.ExcessG);
            Assert.IsFalse(wet.Feasible);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Evaluate(null, -1, null);
            var incompatible = Evaluate(CargoFit.Feature.None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Load);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Load);
        }

        [Test]
        public void RejectsMissingEntriesAndInvalidMass()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Truck, 1, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, 1, Array.Empty<Stop>()));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Truck, 1, new[] { new Stop("Z", null) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, 1, new[] {
                new Stop("Z", new[] { new Pallet("p", 1, Array.Empty<Item>()) }) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Truck, 0, new[] { Pickup("Z", 1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Truck, 1, new[] { Pickup("Z", 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Truck, 1, new[] { Pickup("Z", 1, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Truck, 1, new[] { Pickup("Z", 1, 0, -1) }));
        }

        [Test]
        public void RejectsBadIdsEvenAfterOverload()
        {
            var z = Pickup("Z", 10, 0);
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, 1, new[] { z, z }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, 1, new[] { z, Pickup(" ", 1, 0) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, 1, new[] { z, new Stop("A", z.Pallets) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Truck, 1, new[] { z,
                new Stop("A", new[] { new Pallet("pA", 1, z.Pallets[0].Items) }) }));
        }

        [Test]
        public void RejectsItemAndRouteOverflow()
        {
            Assert.Throws<OverflowException>(() => Evaluate(Truck, 1, new[] { Pickup("Z", long.MaxValue, 1, 0) }));
            Assert.Throws<OverflowException>(() => Evaluate(Truck, 1, new[] {
                Pickup("Z", long.MaxValue - 1, 1, 0), Pickup("A", 1, 0, 0) }));
        }

        [Test]
        public void RepeatsWithoutReordering()
        {
            var route = new[] { Pickup("Z", 2000, 100), Pickup("A", 3000, 0) };
            var first = Evaluate(Truck, 3000, route);
            Assert.AreEqual(first, Evaluate(Truck, 3000, route));
            Assert.AreEqual("Z", first.Load.Value.FirstOverloadStopId);
            Assert.AreEqual("Z", route[0].Id);
            Assert.AreEqual(100L, route[0].Pallets[0].Items[0].GainG);
            Assert.AreEqual("A", route[1].Id);
        }
    }
}
