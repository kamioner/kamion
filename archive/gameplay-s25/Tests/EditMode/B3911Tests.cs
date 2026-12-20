using NUnit.Framework;
using Game.Gameplay;
using Chamber = Game.Gameplay.PotatoColdStore.Chamber;
using Status = Game.Gameplay.PotatoColdStore.Status;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet counts and IDs.
    public class B3911Tests
    {
        private static void Check(Status expected, params Chamber[] chambers)
        {
            var result = PotatoColdStore.Reserve(Feature.Pallets, "v", 4, chambers);
            Assert.AreEqual(expected, result.Outcome);
            Assert.IsNull(result.ChamberId);
            Assert.IsNull(result.FreeAfter);
        }

        [Test]
        public void CompatibleSelectsSmallestRemainderWithoutMutatingInput()
        {
            var rooms = new[] { new Chamber("B", "v", 12, 3, 4), new Chamber("A", null, 6, 0, 0),
                new Chamber("C", "V", 5, 0, 1) };
            var before = (Chamber[])rooms.Clone();
            var result = PotatoColdStore.Reserve(Feature.Pallets | Feature.Refrigeration, "v", 4, rooms);
            Assert.AreEqual(Status.Reserved, result.Outcome);
            Assert.AreEqual("B", result.ChamberId);
            Assert.AreEqual(1, result.FreeAfter);
            CollectionAssert.AreEqual(before, rooms);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExactFitUsesOrdinalTieBreak(bool reverse)
        {
            var rooms = new[] { new Chamber("a", "v", 7, 0, 3), new Chamber("Z", null, 4, 0, 0) };
            if (reverse) System.Array.Reverse(rooms);
            var result = PotatoColdStore.Reserve(Feature.Pallets, "v", 4, rooms);
            Assert.AreEqual("Z", result.ChamberId);
            Assert.AreEqual(0, result.FreeAfter);
        }

        [Test]
        public void FullyReserved() => Check(Status.NoSpace, new Chamber("A", "v", 8, 0, 8));

        [Test]
        public void CannotSplit() => Check(Status.NoSpace,
            new Chamber("A", null, 3, 0, 0), new Chamber("B", "v", 5, 2, 1));

        [Test]
        public void NoChambers() => Check(Status.NoSpace);

        [Test]
        public void DuplicateAfterExactFit() => Check(Status.InvalidData,
            new Chamber("A", null, 4, 0, 0), new Chamber("A", "x", 5, 1, 0));

        [TestCase(" ", null, 4, 0, 0)]
        [TestCase("", null, 4, 0, 0)]
        [TestCase("A", null, 0, 0, 0)]
        [TestCase("A", "v", 4, -1, 1)]
        [TestCase("A", "v", 4, 1, -1)]
        [TestCase("A", "x", int.MaxValue, int.MaxValue, 1)]
        [TestCase("A", null, 4, 0, 1)]
        [TestCase("A", " ", 4, 1, 0)]
        [TestCase("A", "v", 4, 0, 0)]
        public void InvalidChamber(string id, string variety, int capacity, int used, int reserved)
            => Check(Status.InvalidData, new Chamber(id, variety, capacity, used, reserved));

        [TestCase(" ", 1)]
        [TestCase(null, 1)]
        [TestCase("v", 0)]
        [TestCase("v", int.MinValue)]
        public void InvalidDelivery(string variety, int count)
            => Assert.AreEqual(Status.InvalidData,
                PotatoColdStore.Reserve(Feature.Pallets, variety, count, new Chamber[0]).Outcome);

        [Test]
        public void MissingList()
            => Assert.AreEqual(Status.InvalidData, PotatoColdStore.Reserve(Feature.Pallets, "v", 1, null).Outcome);

        [Test]
        public void MaximumDelivery()
            => Assert.AreEqual(0, PotatoColdStore.Reserve(Feature.Pallets, "v", int.MaxValue,
                new[] { new Chamber("A", null, int.MaxValue, 0, 0) }).FreeAfter);

        [TestCase(null, Status.Unknown)]
        [TestCase((Feature)8, Status.Unknown)]
        [TestCase(Feature.Refrigeration, Status.Incompatible)]
        public void CargoFitFirst(Feature? declared, Status expected)
            => Assert.AreEqual(expected, PotatoColdStore.Reserve(declared, null, 0, null).Outcome);
    }
}
