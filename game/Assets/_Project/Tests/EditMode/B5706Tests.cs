using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LanePairDrive;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: sample inventory and assignments.
    public sealed class B5706Tests
    {
        static Drive Left => new Drive("L", "K", "A", Side.Left);
        static Drive Right => new Drive("R", "K", "A", Side.Right);
        static Pair Order => new Pair("Z", "K", "A", "R", "L");

        [Test]
        public void MixedDeliveryPreservesOrderAndInputs()
        {
            var pairs = new[] { Order, new Pair("B", "K", "A", null, null),
                new Pair("A", "k", "A", "l", "r") };
            var drives = new[] { Right, Left, new Drive("r", "k", "A", Side.Right),
                new Drive("l", "k", "A", Side.Left) };
            var originalPairs = pairs.Clone();
            var originalDrives = drives.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Check(F.Pallets | F.Refrigeration, pairs, drives);
                Assert.That(result.Status, Is.EqualTo(V.Compatible));
                Assert.That(result.Report.Ready, Is.EqualTo(new[] { "Z", "A" }));
                Assert.That(result.Report.Blocked, Is.EqualTo(new[] { ("B", Block.MissingLeft | Block.MissingRight) }));
                Assert.That(pairs, Is.EqualTo(originalPairs));
                Assert.That(drives, Is.EqualTo(originalDrives));
            }
        }

        [TestCase(Side.Left, Side.Left, "K", "A", Block.DuplicateLeft | Block.MissingRight)]
        [TestCase(Side.Right, Side.Right, "K", "A", Block.DuplicateRight | Block.MissingLeft)]
        [TestCase(Side.Left, Side.Right, "K", "a", Block.WrongRevision)]
        [TestCase(Side.Left, Side.Right, "k", "A", Block.WrongCode)]
        [TestCase(Side.Left, Side.Left, "X", "B", Block.WrongRevision | Block.WrongCode | Block.DuplicateLeft | Block.MissingRight)]
        public void ChecksBothSides(Side first, Side second, string code, string rev, Block expected)
        {
            var report = Check(F.Pallets, new[] { Order }, new[] {
                new Drive("L", "K", "A", first), new Drive("R", code, rev, second) }).Report;
            Assert.That(report.Ready, Is.Empty);
            Assert.That(report.Blocked, Is.EqualTo(new[] { ("Z", expected) }));
        }

        [Test]
        public void SharedDriveBlocksBothClaimants()
        {
            var pairs = new[] { Order, new Pair("A", "K", "A", "L", "S") };
            var report = Check(F.Pallets, pairs, new[] { Left, Right,
                new Drive("S", "K", "A", Side.Right) }).Report;
            Assert.That(report.Ready, Is.Empty);
            Assert.That(report.Blocked, Is.EqualTo(new[] { ("Z", Block.SharedDrive), ("A", Block.SharedDrive) }));
        }

        [Test]
        public void UnassignedSlotIsFeasibleInput()
        {
            var pair = new Pair("Z", "K", "A", null, "R");
            var report = Check(F.Pallets, new[] { pair }, new[] { Right }).Report;
            Assert.That(report.Blocked[0].Reasons, Is.EqualTo(Block.MissingLeft));
        }

        [TestCase(null, V.Unknown)]
        [TestCase((F)8, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        [TestCase(F.LooseBulk, V.Incompatible)]
        public void RejectsBeforeValidation(object declared, V expected)
        {
            var result = Check((F?)declared, null, null);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Report, Is.Null);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var pairs = new[] { Order };
            var drives = new[] { Left, Right };
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, null, drives));
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, pairs, null));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, pairs, new[] { Left }));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, pairs, new[] { Left, Right, Left }));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { Order, Order }, drives));
            foreach (var invalid in new[] { new Pair("", "K", "A", null, null),
                new Pair("Z", " ", "A", null, null), new Pair("Z", "K", null, null, null),
                new Pair("Z", "K", "A", "L", "L"), new Pair("Z", "K", "A", "", "R") })
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, new[] { invalid }, drives));
            Assert.Throws<ArgumentException>(() => Check(F.Pallets, pairs,
                new[] { new Drive(null, "K", "A", Side.Left), Right }));
            foreach (var side in new[] { 0, int.MinValue, int.MaxValue })
                Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, pairs,
                    new[] { new Drive("L", "K", "A", (Side)side), Right }));
        }
    }
}
