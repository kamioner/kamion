using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomStack;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic packages, masses and limits in grams.
    public sealed class B5307Tests
    {
        [Test]
        public void ExactLimitExcludesOwnMassAndPallet()
        {
            var check = Check(Pallets | Refrigeration, 20,
                new[] { new Package("a", 6, 0), new Package("A", 50, 6) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.IsTrue(check.Result.Feasible);
            Assert.AreEqual(76L, check.Result.TotalGrams);
            Assert.IsEmpty(check.Result.Overloads);
        }

        [Test]
        public void OnlyCombinedLoadOverloadsBottom()
        {
            var report = Check(Pallets, 20, new[] {
                new Package("x", 6, 0), new Package("y", 5, 7), new Package("z", 8, 10)
            }).Result;
            Assert.IsFalse(report.Feasible);
            Assert.AreEqual(39L, report.TotalGrams);
            Assert.AreEqual(1, report.Overloads.Count);
            Assert.AreEqual(("z", 11L, 1L), report.Overloads[0]);
        }

        [Test]
        public void RepeatedChecksPreserveStackAndAllOverloadsInOrder()
        {
            var stack = new[] { new Package("b", 9, 0), new Package("z", 3, 5), new Package("a", 4, 2) };
            var original = (Package[])stack.Clone();
            var first = Check(Pallets, 0, stack).Result;
            var second = Check(Pallets, 0, stack).Result;
            CollectionAssert.AreEqual(original, stack);
            CollectionAssert.AreEqual(new[] { ("z", 9L, 4L), ("a", 12L, 10L) }, first.Overloads);
            CollectionAssert.AreEqual(first.Overloads, second.Overloads);
            Assert.AreEqual(first.TotalGrams, second.TotalGrams);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, -1, null);
            var unrecognized = Check((CargoFit.Feature)128, -1, null);
            var incompatible = Check(None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unrecognized.Status);
            Assert.IsNull(unrecognized.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsMissingStackAndBadIds()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 0, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, Array.Empty<Package>()));
            foreach (var id in new[] { null, "", " ", " x", "x" })
                Assert.Throws<ArgumentException>(() => Check(Pallets, 0,
                    new[] { new Package("x", 1, 0), new Package(id, 1, 0) }));
        }

        [Test]
        public void RejectsInvalidMassOrLimit()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, -1, new[] { new Package("x", 1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, new[] { new Package("x", 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, new[] { new Package("x", -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, new[] { new Package("x", 1, -1) }));
        }

        [Test]
        public void ChecksOverflowInBothSums()
        {
            var heavy = new Package("x", long.MaxValue, 0);
            Assert.AreEqual(long.MaxValue, Check(Pallets, 0, new[] { heavy }).Result.TotalGrams);
            Assert.Throws<OverflowException>(() => Check(Pallets, 1, new[] { heavy }));
            Assert.Throws<OverflowException>(() => Check(Pallets, 0, new[] { heavy, new Package("y", 1, 0) }));
        }
    }
}
