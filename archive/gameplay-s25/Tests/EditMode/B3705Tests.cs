using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenPalletBuild;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic laundry packages and pallet dimensions.
    public class B3705Tests
    {
        const CargoFit.Feature Ready = CargoFit.Feature.Pallets;

        [Test]
        public void ExactLimitsAndRepeatedEventsPreserveOrder()
        {
            var definitions = new[] { new Package("a", 30, 20), new Package("A", 60, 25) };
            var order = new[] { "a", "A", "A" };
            var result = Build(Ready | CargoFit.Feature.Refrigeration, 100, 50, 10, 5, definitions, order);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(2, result.Pallets.Count);
            CollectionAssert.AreEqual(new[] { "a", "A" }, result.Pallets[0].PackageIds);
            Assert.AreEqual(100, result.Pallets[0].GrossG);
            Assert.AreEqual(50, result.Pallets[0].HeightMm);
            CollectionAssert.AreEqual(new[] { "A" }, result.Pallets[1].PackageIds);
            Assert.AreEqual(70, result.Pallets[1].GrossG);
            Assert.AreEqual(30, result.Pallets[1].HeightMm);
            CollectionAssert.AreEqual(new[] { "a", "A", "A" }, order);
            Assert.AreEqual("a", definitions[0].Id);
        }

        [TestCase(46, 1)]
        [TestCase(1, 23)]
        public void EitherLimitClosesCurrentPallet(int mass, int height)
        {
            var result = Build(Ready, 100, 50, 10, 5,
                new[] { new Package("x", mass, height), new Package("y", 1, 1) },
                new[] { "x", "x", "y" });
            Assert.AreEqual(2, result.Pallets.Count);
            CollectionAssert.AreEqual(new[] { "x" }, result.Pallets[0].PackageIds);
            CollectionAssert.AreEqual(new[] { "x", "y" }, result.Pallets[1].PackageIds);
        }

        [TestCase(91, 1)]
        [TestCase(1, 46)]
        public void OversizeRejectsWholePlan(int mass, int height)
        {
            var result = Build(Ready, 100, 50, 10, 5,
                new[] { new Package("x", mass, height), new Package("y", 1, 1) },
                new[] { "y", "x" });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual("x", result.OversizedId);
            Assert.AreEqual(0, result.Pallets.Count);
        }

        [Test]
        public void MaximumValuesNeverWrap()
        {
            var result = Build(Ready, int.MaxValue, int.MaxValue, 1, 1,
                new[] { new Package("x", int.MaxValue - 1, int.MaxValue - 1) }, new[] { "x", "x" });
            Assert.AreEqual(2, result.Pallets.Count);
            Assert.AreEqual(int.MaxValue, result.Pallets[1].GrossG);
            Assert.AreEqual(int.MaxValue, result.Pallets[1].HeightMm);
        }

        [Test]
        public void EmptyOrderCreatesNoPallet()
        {
            var result = Build(Ready, 1, 1, 0, 0, new Package[0], new string[0]);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(0, result.Pallets.Count);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)128, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Build(declared, 0, 0, -1, -1, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(0, result.Pallets.Count);
        }

        [TestCase(null, 1, 1)]
        [TestCase(" ", 1, 1)]
        [TestCase("x", 0, 1)]
        [TestCase("x", 1, -1)]
        public void InvalidDefinition(string id, int mass, int height)
        {
            var result = Build(Ready, 1, 1, 0, 0, new[] { new Package(id, mass, height) }, new string[0]);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
        }

        [Test]
        public void InvalidCatalogOrOrder()
        {
            var x = new Package("x", 2, 1);
            var items = new[] { x };
            var order = new[] { "x" };
            Assert.AreEqual(Outcome.InvalidData, Build(Ready, 1, 1, 0, 0, null, order).Status);
            Assert.AreEqual(Outcome.InvalidData, Build(Ready, 1, 1, 0, 0, items, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Build(Ready, 1, 1, 0, 0, new[] { x, x }, order).Status);
            Assert.AreEqual(Outcome.InvalidData, Build(Ready, 1, 1, 0, 0, items, new[] { "x", "?" }).Status);
            Assert.AreEqual(Outcome.InvalidData, Build(Ready, 1, 1, 0, 0, items, new string[] { null }).Status);
        }

        [TestCase(0, 1, 0, 0)]
        [TestCase(1, 0, 0, 0)]
        [TestCase(1, 1, -1, 0)]
        [TestCase(1, 1, 0, -1)]
        [TestCase(1, 1, 2, 0)]
        [TestCase(1, 1, 0, 2)]
        public void InvalidLimits(int gross, int height, int tare, int basis)
        {
            var result = Build(Ready, gross, height, tare, basis, new Package[0], new string[0]);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
        }
    }
}
