using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillReserveStops;
using static Game.Gameplay.ChillReserveStops.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE, ml
    public class B1705Tests
    {
        const F Cold = F.Refrigeration;

        [Test]
        public void DeclarationPrecedesFuelValidation()
        {
            foreach (var route in new[]
            {
                new[] { new Leg(400, 0) },
                new[] { new Leg(400, 0), new Leg(1, 801) },
                new[] { new Leg(400, 801) }
            })
            {
                Assert.AreEqual((Unknown, (int?)null, 0L), Check(null, 1000, 600, 200, route));
                Assert.AreEqual((Incompatible, (int?)null, 0L), Check(F.None, 1000, 600, 200, route));
            }
            Assert.AreEqual(Unknown, Check((F)8, 1000, 600, 200, null).Status);
        }

        [Test]
        public void EqualityIsSafeAndRefuelOnlyHelpsTheNextLeg()
        {
            var equal = new[] { new Leg(400, 0) };
            Assert.AreEqual((WithinReserveLimit, (int?)null, 0L), Check(Cold, 1000, 600, 200, equal));
            var late = new[] { equal[0], new Leg(1, 801) };
            Assert.AreEqual((BelowReserve, (int?)2, 1L), Check(Cold, 1000, 600, 200, late));
            var full = new[] { new Leg(400, 800), new Leg(800, 0) };
            Assert.AreEqual(WithinReserveLimit, Check(Cold, 1000, 600, 200, full).Status);
            Assert.AreEqual(WithinReserveLimit, Check(Cold, 1000, 600, 200, Array.Empty<Leg>()).Status);
        }

        [Test]
        public void FirstDeficitSurvivesLargerDeficitAndInputIsUnchanged()
        {
            var legs = new[] { new Leg(401, 801), new Leg(999, 0) };
            var original = (Leg[])legs.Clone();
            Assert.AreEqual((BelowReserve, (int?)1, 1L), Check(Cold | F.Pallets, 1000, 600, 200, legs));
            CollectionAssert.AreEqual(original, legs);
        }

        [Test]
        public void RejectsInvalidPlanIncludingOverfill()
        {
            var empty = Array.Empty<Leg>();
            Assert.AreEqual(InvalidInput, Check(Cold, 1000, 600, 200, null).Status);
            Assert.AreEqual(InvalidInput, Check(Cold, 1000, 1001, 200, empty).Status);
            Assert.AreEqual(InvalidInput, Check(Cold, 1000, 600, -1, empty).Status);
            Assert.AreEqual(InvalidInput, Check(Cold, 0, 0, 0, empty).Status);
            Assert.AreEqual(InvalidInput, Check(Cold, 1000, 600, 200, new[] { new Leg(-1, 0) }).Status);
            Assert.AreEqual(InvalidInput, Check(Cold, 1000, 600, 200, new[] { new Leg(400, 801) }).Status);
            var invalidTail = new[] { new Leg(401, 0), new Leg(0, -1) };
            Assert.AreEqual(InvalidInput, Check(Cold, 1000, 600, 200, invalidTail).Status);
        }

        [Test]
        public void ExtremeAmountsDoNotWrap()
        {
            const int max = int.MaxValue;
            Assert.AreEqual((BelowReserve, (int?)1, 4294967294L),
                Check(Cold, max, 0, max, new[] { new Leg(max, 0) }));
            Assert.AreEqual(InvalidInput, Check(Cold, max, max, 200, new[] { new Leg(0, 1) }).Status);
        }
    }
}
