using System;
using Game.Gameplay;
using NUnit.Framework;
using E = Game.Gameplay.DomeRamp.Envelope;
using O = Game.Gameplay.DomeRamp.Orientation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions in mm.
    public class B6604Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static E[] Load() => new[] { new E("box", 1200, 800, 900) };

        [Test]
        public void OppositeGatesRejectBothInTravelOrder()
        {
            var gates = new[] { new E("z", 1200, 800, 900), new E("a", 800, 1200, 900),
                                new E("0", 1, 1, 1) };
            var result = DomeRamp.Check(Pallets, Load(), gates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var box = result.Passages[0];
            Assert.AreEqual(O.None, box.Allowed);
            Assert.AreEqual("a", box.StraightBlockedAt);
            Assert.AreEqual("z", box.QuarterTurnBlockedAt);
        }

        [TestCase(1200, 1200, 900, O.Straight | O.QuarterTurn)]
        [TestCase(1199, 1200, 900, O.QuarterTurn)]
        [TestCase(1200, 1199, 900, O.Straight)]
        [TestCase(1200, 1200, 899, O.None)]
        [TestCase(799, 1200, 900, O.None)]
        [TestCase(1200, 799, 900, O.None)]
        public void InclusiveLimits(int length, int width, int height, O expected)
        {
            var gates = new[] { new E("g", length, width, height) };
            var box = DomeRamp.Check(Pallets, Load(), gates).Passages[0];
            Assert.AreEqual(expected, box.Allowed);
            Assert.AreEqual((expected & O.Straight) == 0 ? "g" : null, box.StraightBlockedAt);
            Assert.AreEqual((expected & O.QuarterTurn) == 0 ? "g" : null, box.QuarterTurnBlockedAt);
        }

        [Test]
        public void RepeatableIndependentCratesAtRangeLimits()
        {
            var crates = new[] { new E("a", 1, long.MaxValue, 1), new E("Z", 1, 1, 1) };
            var gates = new[] { new E("z", long.MaxValue, 1, 1), new E("a", long.MaxValue, 1, 1) };
            for (int i = 0; i < 2; i++)
            {
                var rows = DomeRamp.Check(Pallets | CargoFit.Feature.LooseBulk, crates, gates).Passages;
                Assert.AreEqual(2, rows.Count);
                Assert.AreEqual("Z", rows[0].CrateId);
                Assert.AreEqual(O.Straight | O.QuarterTurn, rows[0].Allowed);
                Assert.AreEqual("a", rows[1].CrateId);
                Assert.AreEqual(O.QuarterTurn, rows[1].Allowed);
                Assert.AreEqual("z", rows[1].StraightBlockedAt);
                Assert.AreEqual("a", crates[0].Id);
                Assert.AreEqual("z", gates[0].Id);
            }
        }

        [Test]
        public void CargoVerdictPrecedesGeometry()
        {
            CargoFit.Feature?[] declarations = { null, (CargoFit.Feature)9, CargoFit.Feature.None,
                                                 CargoFit.Feature.Refrigeration };
            foreach (var declared in declarations)
            {
                var result = DomeRamp.Check(declared, null, null);
                Assert.AreEqual(CargoFit.Check(Pallets, declared).Status, result.Status);
                Assert.IsNull(result.Passages);
            }
        }

        [Test]
        public void InvalidDefinitionsOnEitherSide()
        {
            E[][] invalid = { null, Array.Empty<E>(), new[] { default(E) },
                new[] { new E(" ", 1, 1, 1) }, new[] { new E(" g", 1, 1, 1) },
                new[] { new E("g", 1, 1, 1), new E("g", 2, 2, 2) },
                new[] { new E("g", 0, 1, 1) }, new[] { new E("g", 1, -1, 1) },
                new[] { new E("g", 1, 1, long.MinValue) } };
            foreach (var items in invalid)
            {
                Assert.Catch<ArgumentException>(() => DomeRamp.Check(Pallets, items, Load()));
                Assert.Catch<ArgumentException>(() => DomeRamp.Check(Pallets, Load(), items));
            }
        }
    }
}
