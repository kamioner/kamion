using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardSwapLedger;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: testowe oznaczenia i grubości płyt.
    public class B6013Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Spec Target = new Spec("M", "I", 25);
        private static readonly Claim[] Queue = { new Claim("Z", Target), new Claim("A", Target) };

        [Test]
        public void UsesOrdinalIdsOnlyWithinFreeMatchingStock()
        {
            var stock = new[]
            {
                new Plate("a", Target, true), new Plate("0", Target, false),
                new Plate("1", new Spec("m", "I", 25), true),
                new Plate("2", new Spec("M", "i", 25), true),
                new Plate("3", new Spec("M", "I", 26), true),
                new Plate("B", Target, true)
            };
            var result = Allocate(Pallets | CargoFit.Feature.Refrigeration, Queue, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            CollectionAssert.AreEqual(new[] { ("Z", "B"), ("A", "a") }, result.Assignments);
            Assert.IsEmpty(result.Waiting);
        }

        [Test]
        public void SecondClaimWaitsAndReplayPreservesInputs()
        {
            var stock = new[] { new Plate("P", Target, true) };
            var claims = (Claim[])Queue.Clone();
            var first = Allocate(Pallets, claims, stock);
            var replay = Allocate(Pallets, claims, stock);
            CollectionAssert.AreEqual(new[] { ("Z", "P") }, first.Assignments);
            CollectionAssert.AreEqual(new[] { "A" }, first.Waiting);
            CollectionAssert.AreEqual(first.Assignments, replay.Assignments);
            CollectionAssert.AreEqual(first.Waiting, replay.Waiting);
            CollectionAssert.AreEqual(Queue, claims);
            CollectionAssert.AreEqual(new[] { new Plate("P", Target, true) }, stock);
        }

        [Test]
        public void MissingStockDoesNotBlockLaterMatches()
        {
            var claims = new[] { Queue[0], new Claim("K", new Spec("X", "I", 25)), Queue[1] };
            var result = Allocate(Pallets, claims, new[] { new Plate("P", claims[1].Required, true) });
            CollectionAssert.AreEqual(new[] { "Z", "A" }, result.Waiting);
            CollectionAssert.AreEqual(new[] { ("K", "P") }, result.Assignments);
        }

        [Test]
        public void BlockedCoursesDoNotInspectInputs()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Allocate(declared, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsEmpty(result.Assignments);
            Assert.IsEmpty(result.Waiting);
        }

        [Test]
        public void InvalidDataIsNotAShortage()
        {
            var empty = Array.Empty<Plate>();
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, Queue, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { Queue[0], Queue[0] }, empty));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, Queue,
                new[] { new Plate("P", Target, true), new Plate("P", Target, false) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Claim(" ", Target) }, empty));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, Queue, new[] { default(Plate) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Claim("Q", default) }, empty));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, Queue,
                new[] { new Plate("P", new Spec("M", "", 25), false) }));
        }

        [Test]
        public void ThicknessIsComparedWithoutArithmetic()
        {
            foreach (int mm in new[] { int.MinValue, 0 })
                Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, Queue,
                    new[] { new Plate("P", new Spec("M", "I", mm), true) }));
            var max = new Spec("M", "I", int.MaxValue);
            var result = Allocate(Pallets, new[] { new Claim("Q", max) }, new[] { new Plate("P", max, true) });
            CollectionAssert.AreEqual(new[] { ("Q", "P") }, result.Assignments);
        }
    }
}
