using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoPairs;

namespace Game.Tests.EditMode
{
    public class B8504Tests
    {
        // WORKING_VALUE: fictional dimensions in mm.
        const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void MinimizesWithinEachWidth()
        {
            var data = new[] { new Module("x", 2, 1), new Module("a", 1, 2),
                new Module("b", 1, 3), new Module("c", 1, 7), new Module("d", 1, 8) };
            var result = Pack(P | CargoFit.Feature.Refrigeration, data, 10, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(new[] { "d,a", "c,b", "x" }, result.Groups.Select(g => string.Join(",", g)).ToArray());
        }

        [Test]
        public void SpacerAtLimitAndOneMillimetreOver()
        {
            var data = new[] { new Module("A", 600, 400), new Module("B", 600, 590) };
            Assert.AreEqual(1, Pack(P, data, 1000, 10).Groups.Count);
            var split = Pack(P, data, 1000, 11);
            Assert.AreEqual(2, split.Groups.Count);
            Assert.AreEqual(new[] { "B" }, split.Groups[0]);
            Assert.AreEqual(new[] { "A" }, split.Groups[1]);
        }

        [Test]
        public void ChecksDeclarationBeforeInputs()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Pack(feature, null, 0, -1);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Verdict);
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.IsNull(result.Groups);
            }
        }

        [Test]
        public void RejectsMalformedManifestEvenAfterOversize()
        {
            var data = new[] { new Module("A", 1, 2) };
            Assert.AreEqual(Outcome.Invalid, Pack(P, null, 1, 0).Status);
            Assert.AreEqual(Outcome.Invalid, Pack(P, data, 0, 0).Status);
            Assert.AreEqual(Outcome.Invalid, Pack(P, data, 2, -1).Status);
            foreach (var bad in new[] { default(Module), new Module(" ", 1, 1),
                new Module("A", 2, 1), new Module("B", 0, 1), new Module("B", 1, -1) })
            {
                var result = Pack(P, new[] { data[0], bad }, 1, 0);
                Assert.AreEqual(Outcome.Invalid, result.Status);
                Assert.IsNull(result.Groups);
            }
        }

        [Test]
        public void OversizeHasNoPartialPlan()
        {
            var result = Pack(P, new[] { new Module("a", 1, 1), new Module("b", 1, 2) }, 1, 0);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Groups);
        }

        [Test]
        public void LargeValuesDoNotWrapOrChargeSingles()
        {
            const int max = int.MaxValue;
            var data = new[] { new Module("A", max, max), new Module("B", max, max) };
            Assert.AreEqual(2, Pack(P, data, max, max).Groups.Count);
            Assert.AreEqual(0, Pack(P, new Module[0], max, 0).Groups.Count);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutMutation()
        {
            var data = new[] { new Module("a", 1, 2), new Module("Z", 1, 2), new Module("A", 1, 2) };
            var original = data.ToArray();
            foreach (var input in new[] { data, data, data.Reverse().ToArray() })
            {
                var result = Pack(P, input, 4, 0);
                Assert.AreEqual(new[] { "A", "Z" }, result.Groups[0]);
                Assert.AreEqual(new[] { "a" }, result.Groups[1]);
            }
            Assert.AreEqual(original, data);
        }
    }
}
