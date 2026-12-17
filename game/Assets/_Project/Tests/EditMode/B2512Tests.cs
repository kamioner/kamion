using Game.Gameplay;
using static Game.Gameplay.QuarryShortage;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stocks, rates and travel times.
    public class B2512Tests
    {
        private static readonly Site valid = new Site("A", 52, 5, 10);
        private static readonly Site idle = new Site("I", 0, 0, 99);

        [Test]
        public void ExactMinutes()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { new Site("A", 52, 5, 10), new Site("Z", 61, 6, 10) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual("Z", result.SiteId);
            Assert.AreEqual(1, result.Numerator);
            Assert.AreEqual(6, result.Denominator);
        }

        [Test]
        public void UnknownDeclaration()
        {
            var result = Select(null, new Site[] { valid });
            Assert.AreEqual(Status.Unknown, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = Select(CargoFit.Feature.None, new Site[] { valid });
            Assert.AreEqual(Status.Incompatible, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void OrdinalTie()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { new Site("a", 3, 2, 2), new Site("Z", 6, 4, 2) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual("Z", result.SiteId);
            Assert.AreEqual(-2, result.Numerator);
            Assert.AreEqual(4, result.Denominator);
        }

        [Test]
        public void ZeroRateSkipped()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { idle, new Site("B", 0, 3, 2) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual("B", result.SiteId);
            Assert.AreEqual(-6, result.Numerator);
            Assert.AreEqual(3, result.Denominator);
        }

        [Test]
        public void IdleOnly()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { idle });
            Assert.AreEqual(Status.NoSolution, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void EmptyList()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] {  });
            Assert.AreEqual(Status.NoSolution, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void MissingList()
        {
            var result = Select(CargoFit.Feature.LooseBulk, null);
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void BadStock()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { valid, new Site("B", -1, 1, 0) });
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void BadRate()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { new Site("B", 1, -1, 0) });
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void BadTravel()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { new Site("B", 1, 1, -1) });
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void Duplicate()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { valid, valid });
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void BlankId()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { new Site(" ", 1, 1, 0) });
            Assert.AreEqual(Status.InvalidInput, result.Outcome);
            Assert.AreEqual(null, result.SiteId);
            Assert.AreEqual(0, result.Numerator);
            Assert.AreEqual(0, result.Denominator);
        }

        [Test]
        public void ExtremePrecision()
        {
            var result = Select(CargoFit.Feature.LooseBulk, new Site[] { new Site("A", 1, int.MaxValue - 1, int.MaxValue), new Site("Z", 1, int.MaxValue, int.MaxValue) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual("Z", result.SiteId);
            Assert.AreEqual(-4611686014132420608L, result.Numerator);
            Assert.AreEqual(int.MaxValue, result.Denominator);
        }
    }
}
