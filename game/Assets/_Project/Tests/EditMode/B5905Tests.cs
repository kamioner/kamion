using System;
using Game.Gameplay;
using NUnit.Framework;
using G = Game.Gameplay.GlazePalletLayers;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic series and pallet limits.
    public class B5905Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static G.Series Sample(int cartons = 17, int height = 450, int gross = 100000)
            => new G.Series("A", cartons, 4, 100, 10000, 150, 20000, height, gross);

        [Test]
        public void HeightLimitsFullLayersAndLeavesOneCarton()
        {
            var result = G.Pack(Pallets | CargoFit.Feature.Refrigeration, Sample(gross: 200000));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(G.Outcome.Loaded, result.Status);
            Assert.AreEqual("A", result.Load.SeriesId);
            Assert.AreEqual(12, result.Load.Capacity);
            Assert.AreEqual(2, result.Load.Count);
            Assert.AreEqual((12, 3, 4, 450, 140000), result.Load[0]);
            Assert.AreEqual((5, 2, 1, 350, 70000), result.Load[1]);
        }

        [Test]
        public void GrossLimitStopsHalfwayThroughSecondLayer()
        {
            var input = Sample(gross: 80000);
            var plan = G.Pack(Pallets, input).Load;
            Assert.AreEqual(6, plan.Capacity);
            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual((6, 2, 2, 350, 80000), plan[0]);
            Assert.AreEqual(plan[0], plan[1]);
            Assert.AreEqual((5, 2, 1, 350, 70000), plan[2]);
            var repeat = G.Pack(Pallets, input).Load;
            Assert.AreEqual(plan.Count, repeat.Count);
            for (int i = 0; i < plan.Count; i++)
                Assert.AreEqual(plan[i], repeat[i]);
            Assert.AreEqual(Sample(gross: 80000), input);
        }

        [Test]
        public void ExactLimitsAndNoExtraPallet()
        {
            var plan = G.Pack(Pallets, Sample(2, 250, 30000)).Load;
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual((1, 1, 1, 250, 30000), plan[1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = plan[-1]; });
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = plan[2]; });
        }

        [TestCase(349, 200000, 4)]
        [TestCase(450, 79999, 5)]
        [TestCase(350, 100000, 8)]
        public void RoundsDownBeforeStartingAnotherPallet(int height, int gross, int capacity)
        {
            var plan = G.Pack(Pallets, Sample(capacity + 1, height, gross)).Load;
            Assert.AreEqual(capacity, plan.Capacity);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual((1, 1, 1, 250, 30000), plan[1]);
            Assert.AreEqual(capacity, plan[0].Cartons);
        }

        [TestCase(150, 30000)]
        [TestCase(250, 20000)]
        [TestCase(249, 30000)]
        [TestCase(250, 29999)]
        [TestCase(100, 10000)]
        public void NoRoom(int height, int gross)
        {
            var result = G.Pack(Pallets, Sample(1, height, gross));
            Assert.AreEqual(G.Outcome.NoCartonFits, result.Status);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void DeclarationPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = G.Pack(feature, default);
                Assert.AreEqual(feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
                Assert.AreEqual(G.Outcome.Blocked, result.Status);
                Assert.IsNull(result.Load);
            }
        }

        [Test]
        public void RejectsMissingIdAndInvalidRanges()
        {
            foreach (var input in new[]
            {
                new G.Series(null, 1, 1, 1, 1, 1, 1, 2, 2),
                new G.Series(" ", 1, 1, 1, 1, 1, 1, 2, 2),
                Sample(0), Sample(-1), Sample(height: 0), Sample(gross: -1),
                new G.Series("A", 1, 0, 1, 1, 1, 1, 2, 2),
                new G.Series("A", 1, 1, 0, 1, 1, 1, 2, 2),
                new G.Series("A", 1, 1, 1, 0, 1, 1, 2, 2),
                new G.Series("A", 1, 1, 1, 1, -1, 1, 2, 2),
                new G.Series("A", 1, 1, 1, 1, 1, -1, 2, 2)
            })
            {
                var result = G.Pack(Pallets, input);
                Assert.AreEqual(G.Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Load);
            }
        }

        [Test]
        public void LargeProductsAndCeilingDivisionStayInRange()
        {
            const int max = int.MaxValue;
            var plan = G.Pack(Pallets, new G.Series("A", max, max, 1, 1, 1, 1, max, max)).Load;
            Assert.AreEqual(max - 1, plan.Capacity);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual((max - 1, 1, max - 1, 2, max), plan[0]);
            Assert.AreEqual((1, 1, 1, 2, 2), plan[1]);
        }
    }
}
