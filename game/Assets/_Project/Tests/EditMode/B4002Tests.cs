using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintEdition;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic zones and IDs.
    public sealed class B4002Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LongestPrefixWinsWithoutChangingRules()
        {
            var rules = new[] { new Rule("001", "local"), new Rule("0", "region"), new Rule("1", "other") };
            var original = (Rule[])rules.Clone();
            var result = Select(Pallets | CargoFit.Feature.Refrigeration, "K", "0012", rules);
            Assert.AreEqual(Decision.Assigned, result.Status);
            Assert.AreEqual("K", result.PointId);
            Assert.AreEqual("local", result.EditionId);
            CollectionAssert.AreEqual(original, rules);
            Assert.AreEqual("region", Select(Pallets, "K", "002", rules).EditionId);
            Assert.AreEqual("other", Select(Pallets, "K", "12", rules).EditionId);
        }

        [Test]
        public void ExactMatchBeatsEarlierShortPrefix()
        {
            var rules = new[] { new Rule("0", "A"), new Rule("01", "Z") };
            Assert.AreEqual("Z", Select(Pallets, "K", "01", rules).EditionId);
        }

        [Test]
        public void MissingPrefixHoldsOnlyThisDispatch()
        {
            var rules = new[] { new Rule("AB", "E") };
            var result = Select(Pallets, "K", "abAB", rules);
            Assert.AreEqual(Decision.Held, result.Status);
            Assert.IsNull(result.EditionId);
            Assert.AreEqual(Decision.Assigned, Select(Pallets, "L", "AB1", rules).Status);
            Assert.AreEqual(Decision.Held, Select(Pallets, "K", "1", new Rule[0]).Status);
        }

        [TestCase("A")]
        [TestCase("B")]
        public void DuplicateEvenOutsideZoneInvalidatesEntireTable(string second)
        {
            var rules = new[] { new Rule("01", "X"), new Rule("2", "A"), new Rule("2", second) };
            var result = Select(Pallets, "K", "01", rules);
            Assert.AreEqual(Decision.InvalidData, result.Status);
            Assert.IsNull(result.EditionId);
        }

        [TestCase(" ", "01", "0", "A")]
        [TestCase("K", null, "0", "A")]
        [TestCase("K", "01", "", "A")]
        [TestCase("K", "01", "0", " ")]
        public void RejectsMissingFields(string point, string zone, string prefix, string edition)
        {
            var result = Select(Pallets, point, zone, new[] { new Rule(prefix, edition) });
            Assert.AreEqual(Decision.InvalidData, result.Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Decision.Unknown, Select(null, null, null, null).Status);
            Assert.AreEqual(Decision.Incompatible, Select(CargoFit.Feature.None, null, null, null).Status);
            Assert.AreEqual(Decision.InvalidData, Select(Pallets, "K", "01", null).Status);
        }
    }
}
