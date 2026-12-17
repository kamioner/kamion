using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ExhibitPairs;

namespace Game.Tests.EditMode
{
    // B-2902: wszystkie dane prób to WORKING_VALUE.
    public class B2902Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersByOrdinalIdsAndKeepsSides()
        {
            var a = new Part("A", "2", Side.Left);
            var b = new Part("A", "2", Side.Right);
            var c = new Part("A", "10", Side.Left);
            var d = new Part("A", "10", Side.Right);
            var e = new Part("a", "2", Side.Left);
            var result = Match(new[] { e, b, d, a, c }, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual(2, result.Pairs.Count);
            Assert.AreEqual((c, d), result.Pairs[0]);
            Assert.AreEqual((a, b), result.Pairs[1]);
            Assert.AreEqual(1, result.Orphans.Count);
            Assert.AreEqual(e, result.Orphans[0]);
        }

        [Test]
        public void NeverMixesEditionsOrWorks()
        {
            var left = new Part("A", "1", Side.Left);
            var right = new Part("A", "2", Side.Right);
            var other = new Part("B", "1", Side.Right);
            var result = Match(new[] { other, right, left }, Pallets);
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual(0, result.Pairs.Count);
            Assert.AreEqual(3, result.Orphans.Count);
            Assert.AreEqual(left, result.Orphans[0]);
            Assert.AreEqual(right, result.Orphans[1]);
            Assert.AreEqual(other, result.Orphans[2]);
            Assert.AreEqual(Outcome.NoSolution, Match(new Part[0], Pallets).Status);
        }

        [Test]
        public void RejectsInvalidPartsWithoutPartialResults()
        {
            var left = new Part("A", "1", Side.Left);
            var right = new Part("A", "1", Side.Right);
            foreach (var bad in new[] { left, right, new Part(" ", "1", Side.Left),
                new Part("B", "", Side.Right), new Part("B", "1", (Side)9), default(Part) })
            {
                var result = Match(new[] { left, right, bad }, Pallets);
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.AreEqual(0, result.Pairs.Count);
                Assert.AreEqual(0, result.Orphans.Count);
            }
            Assert.AreEqual(Outcome.InvalidInput, Match(null, Pallets).Status);
        }

        [Test]
        public void ChecksDeclarationBeforeInput()
        {
            var unknown = Match(null, null);
            var incompatible = Match(null, CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            foreach (var result in new[] { unknown, incompatible })
            {
                Assert.AreEqual(Outcome.Skipped, result.Status);
                Assert.AreEqual(0, result.Pairs.Count);
                Assert.AreEqual(0, result.Orphans.Count);
            }
        }
    }
}
