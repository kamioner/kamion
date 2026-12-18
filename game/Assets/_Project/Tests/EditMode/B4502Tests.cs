using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraCases;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic instrument IDs and allowed cases.
    public class B4502Tests
    {
        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(object feature, CargoFit.Verdict expected)
        {
            var result = Match((CargoFit.Feature?)feature, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Allocation);
        }

        [Test]
        public void MovesFirstAssignmentWithoutChangingInputs()
        {
            var cases = new[] { "y", "x" };
            var instruments = new[] { new Instrument("B", new[] { "x" }), new Instrument("A", cases) };
            var result = Match(Pallets | Refrigeration, instruments, cases);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", "y"), ("B", "x") }, result.Allocation.Pairs);
            Assert.IsEmpty(result.Allocation.UnmatchedIds);
            CollectionAssert.AreEqual(new[] { "y", "x" }, cases);
            Assert.AreEqual("B", instruments[0].Id);
        }

        [Test]
        public void BreaksTiesOrdinallyAndReportsShortage()
        {
            var cases = new[] { "a", "Z" };
            var plan = Match(Pallets, new[] {
                new Instrument("b", cases), new Instrument("a", cases),
                new Instrument("Z", cases), new Instrument("C", Array.Empty<string>())
            }, cases).Allocation;
            CollectionAssert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, plan.Pairs);
            CollectionAssert.AreEqual(new[] { "C", "b" }, plan.UnmatchedIds);
        }

        [Test]
        public void EmptyScenario()
        {
            var plan = Match(Pallets, Array.Empty<Instrument>(), Array.Empty<string>()).Allocation;
            Assert.IsEmpty(plan.Pairs);
            Assert.IsEmpty(plan.UnmatchedIds);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void InvalidIds(string id)
        {
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Instrument(id, new string[0]) }, new string[0]));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new Instrument[0], new[] { id }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Instrument("A", new[] { id }) }, new string[0]));
        }

        [Test]
        public void RejectsDuplicatesAndUnknownReferences()
        {
            var cases = new[] { "x" };
            var item = new Instrument("A", cases);
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { item, item }, cases));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { item }, new[] { "x", "x" }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Instrument("A", new[] { "x", "x" }) }, cases));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { item }, new[] { "X" }));
        }

        [Test]
        public void RejectsMissingLists()
        {
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, new string[0]));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, new Instrument[0], null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Instrument("A", null) }, new string[0]));
        }
    }
}
