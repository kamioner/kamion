using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SeedlingRackPick;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rack capacities and tray counts.
    public class B5806Tests
    {
        [Test]
        public void LargestRackLosesOnEmptySlots()
        {
            var racks = new[] { new Rack("Z", 8), new Rack("B", 4), new Rack("A", 6),
                                new Rack("X", 10, false) };
            var pick = Pick(Feature.Pallets | Feature.Refrigeration, 10, racks);
            Assert.AreEqual(Verdict.Compatible, pick.Verdict);
            Assert.AreEqual(Outcome.Selected, pick.Operation.Status);
            CollectionAssert.AreEqual(new[] { "A", "B" }, pick.Operation.RackIds);
            Assert.AreEqual(0L, pick.Operation.EmptySlots);
        }

        [Test]
        public void FewerRacksBeatExactFill()
        {
            var result = Pick(Feature.Pallets, 5,
                new[] { new Rack("A", 3), new Rack("B", 2), new Rack("C", 7) }).Operation;
            CollectionAssert.AreEqual(new[] { "C" }, result.RackIds);
            Assert.AreEqual(2L, result.EmptySlots);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputUntouched()
        {
            var racks = new[] { new Rack("a", 4), new Rack("A", 6), new Rack("Z", 4) };
            var original = (Rack[])racks.Clone();
            for (int i = 0; i < 2; i++)
                CollectionAssert.AreEqual(new[] { "A", "Z" }, Pick(Feature.Pallets, 10, racks).Operation.RackIds);
            CollectionAssert.AreEqual(original, racks);
        }

        [Test]
        public void ZeroTraysNeedNoRacks()
        {
            var result = Pick(Feature.Pallets, 0, new Rack[0]).Operation;
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.IsEmpty(result.RackIds);
        }

        [Test]
        public void CannotReuseRackOrUseUnavailableOne()
        {
            var result = Pick(Feature.Pallets, 8, new[] { new Rack("A", 4), new Rack("B", 8, false) }).Operation;
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsEmpty(result.RackIds);
        }

        [Test]
        public void SumExceedsIntRange()
        {
            var result = Pick(Feature.Pallets, int.MaxValue,
                new[] { new Rack("A", int.MaxValue - 1), new Rack("B", 2) }).Operation;
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(1L, result.EmptySlots);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void MissingId(string id)
        {
            Assert.AreEqual(Outcome.InvalidData, Pick(Feature.Pallets, 1, new[] { new Rack(id, 1) }).Operation.Status);
        }

        [Test]
        public void InvalidDefinitionsEvenWhenNoTraysRequested()
        {
            foreach (var racks in new Rack[][] { null, new[] { new Rack("A", 0) },
                new[] { new Rack("A", -1) }, new[] { new Rack("A", 1), new Rack("A", 2, false) } })
                Assert.AreEqual(Outcome.InvalidData, Pick(Feature.Pallets, 0, racks).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Feature.Pallets, -1, new Rack[0]).Operation.Status);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase(8, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        [TestCase(2, Verdict.Incompatible)]
        public void CargoFitPrecedesValidation(int? flags, Verdict expected)
        {
            var pick = Pick((Feature?)flags, -1, null);
            Assert.AreEqual(expected, pick.Verdict);
            Assert.IsNull(pick.Operation);
        }
    }
}
