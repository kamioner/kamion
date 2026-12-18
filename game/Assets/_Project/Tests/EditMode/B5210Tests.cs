using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessDraw;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic room assignments.
    public class B5210Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Assignment[] Empty = Array.Empty<Assignment>();

        [Test]
        public void SwapSurvivesZeroRoomBalance()
        {
            var result = Compare(Pallets,
                new[] { new Assignment(1, "a"), new Assignment(2, "Z") },
                new[] { new Assignment(1, "Z"), new Assignment(2, "a") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Groups.Count);
            Check(result.Groups[0], Change.Move, "Z", "a", 2);
            Check(result.Groups[1], Change.Move, "a", "Z", 1);
        }

        private static void Check(Group group, Change kind, string from, string to, params int[] numbers)
        {
            Assert.AreEqual(kind, group.Kind);
            Assert.AreEqual(from, group.From);
            Assert.AreEqual(to, group.To);
            CollectionAssert.AreEqual(numbers, group.Stations);
        }

        [Test]
        public void MixedRoutesAreRepeatableAndKeepInputOrder()
        {
            var before = new[] { new Assignment(9, "A"), new Assignment(1, "A"),
                new Assignment(4, "A"), new Assignment(5, "A"), new Assignment(6, "B") };
            var after = new[] { new Assignment(5, "C"), new Assignment(1, "B"),
                new Assignment(int.MaxValue, "A"), new Assignment(6, "B"),
                new Assignment(9, "B"), new Assignment(7, "A") };
            var originalBefore = (Assignment[])before.Clone();
            var originalAfter = (Assignment[])after.Clone();
            for (int i = 0; i < 2; i++)
            {
                var groups = Compare(Pallets | CargoFit.Feature.Refrigeration, before, after).Groups;
                Assert.AreEqual(4, groups.Count);
                Check(groups[0], Change.Issue, null, "A", int.MaxValue, 7);
                Check(groups[1], Change.Return, "A", null, 4);
                Check(groups[2], Change.Move, "A", "B", 9, 1);
                Check(groups[3], Change.Move, "A", "C", 5);
                CollectionAssert.AreEqual(originalBefore, before);
                CollectionAssert.AreEqual(originalAfter, after);
            }
        }

        [Test]
        public void EmptyAndUnchangedAreSuccessful()
        {
            var row = new[] { new Assignment(1, "A") };
            Assert.IsEmpty(Compare(Pallets, Empty, Empty).Groups);
            Assert.IsEmpty(Compare(Pallets, row, row).Groups);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void BlockedBeforeValidation(int? flags, CargoFit.Verdict expected)
        {
            var result = Compare((CargoFit.Feature?)flags, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Groups);
        }

        [TestCase(0)]
        [TestCase(int.MinValue)]
        public void InvalidNumber(int number)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Compare(Pallets, Empty, new[] { new Assignment(number, "A") }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void MissingRoom(string room)
        {
            Assert.Throws<ArgumentException>(() =>
                Compare(Pallets, new[] { new Assignment(1, room) }, Empty));
        }

        [Test]
        public void MissingOrDuplicateSnapshotEntries()
        {
            var duplicate = new[] { new Assignment(1, "A"), new Assignment(1, "B") };
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, Empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, duplicate, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, duplicate));
        }
    }
}
