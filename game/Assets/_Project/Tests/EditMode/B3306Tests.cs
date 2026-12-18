using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LibraryCrateTare;

namespace Game.Tests.EditMode
{
    // All sample measurements are WORKING_VALUE.
    public class B3306Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void BothLimitsAreInclusiveAndReweighIdsAreOrdinal()
        {
            var copies = new long[] { 500, 300 };
            var crates = new[] {
                new Crate("a", 989, 200, copies), new Crate("B", 990, 200, copies),
                new Crate("Z", 1011, 200, copies), new Crate("D", 1010, 200, copies)
            };
            var result = Check(Pallets, crates, 10);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(-11L, result.DeviationsGrams["a"]);
            Assert.AreEqual(-10L, result.DeviationsGrams["B"]);
            Assert.AreEqual(11L, result.DeviationsGrams["Z"]);
            Assert.AreEqual(10L, result.DeviationsGrams["D"]);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.ReweighIds);
            Assert.AreEqual("a", crates[0].Id);
            CollectionAssert.AreEqual(new long[] { 500, 300 }, copies);
        }

        [Test]
        public void ExactWeightNeedsNoControl()
        {
            var result = Check(Pallets, new[] { new Crate("A", 600, 100, new long[] { 500 }) }, 0);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(0L, result.DeviationsGrams["A"]);
            Assert.IsEmpty(result.ReweighIds);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Check(null, null, -1).Outcome);
            Assert.AreEqual(Status.Incompatible, Check(CargoFit.Feature.None, null, -1).Outcome);
        }

        [Test]
        public void EmptyBatchIsDistinctFromMissingInput()
        {
            Assert.AreEqual(Status.NoSolution, Check(Pallets, Array.Empty<Crate>(), 0).Outcome);
            Assert.AreEqual(Status.InvalidData, Check(Pallets, null, 0).Outcome);
        }

        [TestCase(" ", 0, 0, 0, 0)]
        [TestCase("A", 0, 0, 0, 0)]
        [TestCase("B", -1, 0, 0, 0)]
        [TestCase("B", 0, -1, 0, 0)]
        [TestCase("B", 0, 0, -1, 0)]
        [TestCase("B", 0, 0, 0, -1)]
        [TestCase("B", 0, long.MaxValue, 1, 0)]
        public void InvalidBatchReturnsNoPartialData(string id, long gross, long tare, long mass, long tolerance)
        {
            var result = Check(Pallets, new[] {
                new Crate("A", 10, 0, Array.Empty<long>()),
                new Crate(id, gross, tare, new[] { mass })
            }, tolerance);
            Assert.AreEqual(Status.InvalidData, result.Outcome);
            Assert.IsEmpty(result.DeviationsGrams);
            Assert.IsEmpty(result.ReweighIds);
        }
    }
}
