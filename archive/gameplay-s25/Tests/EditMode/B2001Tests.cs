using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using Trail = Game.Gameplay.ReceiptSealTrail;
using Change = Game.Gameplay.ReceiptSealTrail.Change;
using Status = Game.Gameplay.ReceiptSealTrail.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public sealed class B2001Tests
    {
        [TestCase("B", Status.Match)]
        [TestCase("X", Status.Mismatch)]
        [TestCase("b", Status.Mismatch)]
        [TestCase(null, Status.MissingReading)]
        [TestCase(" ", Status.MissingReading)]
        public void ComparesReadingAfterReplacement(string reading, Status expected)
        {
            var result = Trail.Check(F.Pallets, "A", new[] { new Change(10, "A", "B", true) }, reading, 1);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual("B", result.ExpectedId);
            Assert.IsNull(result.EventIndex);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Trail.Check(null, null, null, null, -1).Outcome);
            Assert.AreEqual(Status.Unknown, Trail.Check((F)128, null, null, null, -1).Outcome);
            Assert.AreEqual(Status.Incompatible, Trail.Check(F.None, null, null, null, -1).Outcome);
            Assert.AreEqual(Status.Match, Trail.Check(F.Pallets, "A", new Change[0], "A", 0).Outcome);
        }

        [Test]
        public void OrdersByTimeThenInputIndexWithoutMutation()
        {
            var changes = new[] {
                new Change(long.MaxValue, "C", "D", true),
                new Change(0, "A", "B", true),
                new Change(0, "B", "C", true)
            };
            var copy = (Change[])changes.Clone();
            Assert.AreEqual(Status.Match, Trail.Check(F.Pallets, "A", changes, "D", 3).Outcome);
            CollectionAssert.AreEqual(copy, changes);
        }

        [TestCase("X", true)]
        [TestCase("b", true)]
        [TestCase("B", false)]
        public void FirstBreakKeepsLastVerifiedSeal(string oldId, bool authorized)
        {
            var changes = new[] {
                new Change(3, "X", "Y", true),
                new Change(1, "A", "B", true),
                new Change(2, oldId, "C", authorized)
            };
            var result = Trail.Check(F.Pallets, "A", changes, "B", 3);
            Assert.AreEqual(Status.BrokenTrail, result.Outcome);
            Assert.AreEqual(2, result.EventIndex);
            Assert.AreEqual("B", result.ExpectedId);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var changes = new[] { new Change(0, "A", "B", true) };
            Assert.AreEqual(Status.InvalidInput, Trail.Check(F.Pallets, "A", changes, "B", 0).Outcome);
            Assert.AreEqual(Status.InvalidInput, Trail.Check(F.Pallets, "A", changes, "B", -1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Trail.Check(F.Pallets, " ", changes, "B", 1).Outcome);
            Assert.AreEqual(Status.InvalidInput, Trail.Check(F.Pallets, "A", null, "B", 1).Outcome);
            foreach (var bad in new[] { new Change(-1, "A", "B", true), new Change(0, "A", null, true),
                                        new Change(0, "A", "A", true), default(Change) })
                Assert.AreEqual(Status.InvalidInput, Trail.Check(F.Pallets, "A", new[] { bad }, "B", 1).Outcome);
        }
    }
}
