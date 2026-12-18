using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyFlight;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic bucket manifests.
    public class B4102Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsByOrdinalVarietyThenYearWithoutChangingInput()
        {
            var input = new[]
            {
                new Bucket("b", "lipa", 2026, 12),
                new Bucket("z", "lipa", null, 99),
                new Bucket("a", "lipa", 2025, 5),
                new Bucket("B", "Lipa", 2026, 9),
                new Bucket("c", "lipa", 2026, 8),
                new Bucket("Z", "gryka", null, 7)
            };
            var before = (Bucket[])input.Clone();
            var result = Split(Pallets | CargoFit.Feature.Refrigeration, input);
            Assert.AreEqual(Status.Grouped, result.Status);
            Assert.AreEqual(3, result.Groups.Count);
            var first = result.Groups[0];
            var second = result.Groups[1];
            var third = result.Groups[2];
            Assert.AreEqual(("Lipa", 2026, 9L), (first.VarietyId, first.HarvestYear, first.NetGrams));
            Assert.AreEqual(("lipa", 2025, 5L), (second.VarietyId, second.HarvestYear, second.NetGrams));
            Assert.AreEqual(("lipa", 2026, 20L), (third.VarietyId, third.HarvestYear, third.NetGrams));
            Assert.AreEqual(2, result.MissingYear.Count);
            Assert.AreEqual(before[5], result.MissingYear[0]);
            Assert.AreEqual(before[1], result.MissingYear[1]);
            CollectionAssert.AreEqual(before, input);
        }

        [Test]
        public void ChecksFitBeforeManifest()
        {
            Assert.AreEqual(Status.Unknown, Split(null, null).Status);
            Assert.AreEqual(Status.Unknown, Split((CargoFit.Feature)128, null).Status);
            Assert.AreEqual(Status.Incompatible, Split(CargoFit.Feature.None, null).Status);
            Assert.AreEqual(Status.InvalidData, Split(Pallets, null).Status);
        }

        [Test]
        public void NoDatedBucketsIsNotInvalid()
        {
            Assert.AreEqual(Status.NoGroups, Split(Pallets, new Bucket[0]).Status);
            var bucket = new Bucket("b", "lipa", null, 4);
            var result = Split(Pallets, new[] { bucket });
            Assert.AreEqual(Status.NoGroups, result.Status);
            Assert.AreEqual(0, result.Groups.Count);
            Assert.AreEqual(bucket, result.MissingYear[0]);
        }

        [TestCase(" ", "a", 2025, 1)]
        [TestCase(null, "a", 2025, 1)]
        [TestCase("b", "", 2025, 1)]
        [TestCase("b", "a", 0, 1)]
        [TestCase("b", "a", 10000, 1)]
        [TestCase("b", "a", 2025, 0)]
        [TestCase("b", "a", 2025, -1)]
        public void RejectsInvalidBucket(string id, string variety, int year, int grams)
        {
            var bucket = new Bucket(id, variety, year, grams);
            Assert.AreEqual(Status.InvalidData, Split(Pallets, new[] { bucket }).Status);
        }

        [Test]
        public void DuplicateAcrossDatedAndUndatedDiscardsPartialResults()
        {
            var result = Split(Pallets, new[]
            {
                new Bucket("a", "x", 2026, 1),
                new Bucket("b", "x", null, 2),
                new Bucket("b", "y", 2025, 3)
            });
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.AreEqual(0, result.Groups.Count);
            Assert.AreEqual(0, result.MissingYear.Count);
        }

        [Test]
        public void ChecksOverflowPerGroup()
        {
            var full = new Bucket("a", "x", 2026, long.MaxValue);
            var other = new Bucket("b", "x", 2025, 1);
            var result = Split(Pallets, new[] { full, other });
            Assert.AreEqual(Status.Grouped, result.Status);
            Assert.AreEqual(long.MaxValue, result.Groups[1].NetGrams);
            var extra = new Bucket("c", "x", 2026, 1);
            Assert.AreEqual(Status.InvalidData, Split(Pallets, new[] { full, extra }).Status);
        }
    }
}
