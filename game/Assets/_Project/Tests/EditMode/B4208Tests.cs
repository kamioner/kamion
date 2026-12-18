using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryDecant;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic deliveries and capacities in grams.
    public class B4208Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchingFirstThenEmptyOrdinalAndMassPerDrum()
        {
            var drums = new[] { new Drum("z", "L", 3), new Drum("a", "L", 17) };
            var tanks = new[] { new Tank("b", 4), new Tank("z", 8, "L", 6),
                new Tank("A", 3), new Tank("Z", 9, "L", 4), new Tank("0", 8, "R", 2),
                new Tank("1", 1, "L", 1) };
            var result = Run(Pallets | CargoFit.Feature.Refrigeration, drums, tanks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(5, result.Flows.Count);
            var expected = new[] { ("z", "Z", 3L), ("a", "Z", 2L), ("a", "z", 2L),
                ("a", "A", 3L), ("a", "b", 4L) };
            for (int i = 0; i < expected.Length; i++)
            {
                var flow = result.Flows[i];
                Assert.AreEqual(expected[i], (flow.DrumId, flow.TankId, flow.Grams));
            }
            Assert.AreEqual(0L, result.Remaining["z"]);
            Assert.AreEqual(6L, result.Remaining["a"]);
            foreach (var drum in drums)
            {
                long mass = result.Remaining[drum.Id];
                foreach (var flow in result.Flows)
                    if (flow.DrumId == drum.Id) mass = checked(mass + flow.Grams);
                Assert.AreEqual(drum.Grams, mass);
            }
            Assert.AreEqual("b", tanks[0].Id);
            Assert.AreEqual(null, tanks[0].Variety);
            Assert.AreEqual(4L, tanks[3].Grams);
            Assert.AreEqual(3L, drums[0].Grams);
        }

        [Test]
        public void FirstDeliveryClaimsLastTank()
        {
            var result = Run(Pallets, new[] { new Drum("z", "L", 2), new Drum("a", "R", 1),
                new Drum("b", "L", 4) }, new[] { new Tank("T", 5) });
            Assert.AreEqual(2, result.Flows.Count);
            Assert.AreEqual("z", result.Flows[0].DrumId);
            Assert.AreEqual("b", result.Flows[1].DrumId);
            Assert.AreEqual(1L, result.Remaining["a"]);
            Assert.AreEqual(1L, result.Remaining["b"]);
        }

        [Test]
        public void NoTankLeavesFullDrum()
        {
            var result = Run(Pallets, new[] { new Drum("D", "L", 9) }, Array.Empty<Tank>());
            Assert.AreEqual(0, result.Flows.Count);
            Assert.AreEqual(9L, result.Remaining["D"]);
        }

        [Test]
        public void NoAggregateOverflow()
        {
            const long max = long.MaxValue;
            var result = Run(Pallets, new[] { new Drum("1", "L", max), new Drum("2", "L", max) },
                new[] { new Tank("A", max, "L", max - 1), new Tank("B", max) });
            Assert.AreEqual(1L, result.Flows[0].Grams);
            Assert.AreEqual(max - 1, result.Flows[1].Grams);
            Assert.AreEqual(1L, result.Flows[2].Grams);
            Assert.AreEqual(max - 1, result.Remaining["2"]);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Run(null, null, null);
            var incompatible = Run(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.AreEqual(0, unknown.Flows.Count);
            Assert.AreEqual(0, incompatible.Remaining.Count);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var d = new Drum("D", "L", 1);
            var t = new Tank("T", 1);
            Assert.Throws<ArgumentNullException>(() => Run(Pallets, null, new[] { t }));
            Assert.Throws<ArgumentNullException>(() => Run(Pallets, new[] { d }, null));
            foreach (var bad in new[] { d, new Drum(" ", "L", 1), new Drum("X", "", 1),
                new Drum("X", "L", 0), new Drum("X", "L", -1) })
                Assert.Throws<ArgumentException>(() => Run(Pallets, new[] { d, bad }, new[] { t }));
            foreach (var bad in new[] { t, new Tank("", 1), new Tank("X", 0), new Tank("X", 1, "L", -1),
                new Tank("X", 1, "L", 2), new Tank("X", 1, null, 1), new Tank("X", 1, "L") })
                Assert.Throws<ArgumentException>(() => Run(Pallets, new[] { d }, new[] { t, bad }));
        }
    }
}
