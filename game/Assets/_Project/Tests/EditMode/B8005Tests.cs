using System;
using Game.Gameplay;
using NUnit.Framework;
using Station = Game.Gameplay.OrienteerBattery.Station;

namespace Game.Tests.EditMode
{
    // All example data are WORKING_VALUE.
    public sealed class B8005Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersDeficitsThenOrdinalIdsAndKeepsInputOrder()
        {
            var data = new[]
            {
                new Station("a", 10, 40, 30, 2),
                new Station("C", 10, 40, 50, 5),
                new Station("Z", 10, 40, 28, 0),
                new Station("D", 10, 40, 0, 5)
            };
            var check = OrienteerBattery.Check(Pallets | CargoFit.Feature.LooseBulk, data);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Verdict);
            Assert.AreEqual(false, check.Result.FeasibleWithoutReplacement);
            Assert.AreEqual(new[] { ("a", -2L), ("C", 15L), ("Z", -2L), ("D", -35L) }, check.Result.Margins);
            Assert.AreEqual(new[] { "D", "Z", "a" }, check.Result.Replacements);
        }

        [Test]
        public void ExactReserveAfterMidnightAndFinishAtBoundary()
        {
            var data = new[] { new Station("N", 1430, 1460, 35, 5), new Station("B", 1460, 1460, 0, 0) };
            var result = OrienteerBattery.Check(Pallets, data).Result;
            Assert.AreEqual(new[] { ("N", 0L), ("B", 0L) }, result.Margins);
            Assert.AreEqual(true, result.FeasibleWithoutReplacement);
            Assert.AreEqual(0, result.Replacements.Count);
        }

        [Test]
        public void ExtremeDeficitStaysNegative()
        {
            var data = new[] { new Station("X", 0, int.MaxValue, 0, int.MaxValue) };
            var result = OrienteerBattery.Check(Pallets, data).Result;
            Assert.AreEqual(-2L * int.MaxValue, result.Margins[0].Minutes);
            Assert.AreEqual("X", result.Replacements[0]);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = OrienteerBattery.Check(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var bits = OrienteerBattery.Check((CargoFit.Feature)9, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Verdict);
            Assert.IsNull(bits.Result);
            var missing = OrienteerBattery.Check(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var s = new Station("A", 0, 1, 2, 0);
            Assert.Throws<ArgumentNullException>(() => OrienteerBattery.Check(Pallets, null));
            Assert.Throws<ArgumentException>(() => OrienteerBattery.Check(Pallets, Array.Empty<Station>()));
            Assert.Throws<ArgumentException>(() => OrienteerBattery.Check(Pallets, new[] { default(Station) }));
            Assert.Throws<ArgumentException>(() => OrienteerBattery.Check(Pallets, new[] { new Station(" ", 0, 1, 2, 0) }));
            Assert.Throws<ArgumentException>(() => OrienteerBattery.Check(Pallets, new[] { s, s }));
        }

        [Test]
        public void RejectsInvalidTimes()
        {
            foreach (var s in new[]
            {
                new Station("A", -1, 1, 0, 0), new Station("A", 1430, 20, 0, 0),
                new Station("A", 0, 1, -1, 0), new Station("A", 0, 1, 0, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => OrienteerBattery.Check(Pallets, new[] { s }));
        }

        [Test]
        public void RepeatableAndIndependentOfInputStorage()
        {
            var data = new[] { new Station("B", 0, 1, 0, 0), new Station("A", 0, 3, 0, 0) };
            var original = (Station[])data.Clone();
            var first = OrienteerBattery.Check(Pallets, data).Result;
            var second = OrienteerBattery.Check(Pallets, data).Result;
            Assert.AreEqual(original, data);
            Assert.AreEqual(first.Margins, second.Margins);
            Assert.AreEqual(first.Replacements, second.Replacements);
            data[0] = default;
            Assert.AreEqual(("B", -1L), first.Margins[0]);
        }
    }
}
