using System;
using Game.Gameplay;
using NUnit.Framework;
using Numbers = Game.Gameplay.TableTennisTableNumbers;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional hall and plate numbers.
    public class B9705Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GroupsGapsAndReportsEachDuplicateOnceWithoutChangingInput()
        {
            var plates = new[] { ("z", 8), ("a", 4), ("A", 4), ("c", 8), ("d", 4), ("e", 6) };
            var original = plates.Clone();
            var first = Numbers.Check(Pallets, "H", 2, 10, plates);
            var second = Numbers.Check(Pallets, "H", 2, 10, plates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual("H", first.Result.HallId);
            CollectionAssert.AreEqual(new[] { (2, 3), (5, 5), (7, 7), (9, 10) }, first.Result.Gaps);
            CollectionAssert.AreEqual(new[] { 4, 8 }, first.Result.Duplicates);
            Assert.IsFalse(first.Result.IsExact);
            CollectionAssert.AreEqual(first.Result.Gaps, second.Result.Gaps);
            CollectionAssert.AreEqual(first.Result.Duplicates, second.Result.Duplicates);
            CollectionAssert.AreEqual((Array)original, plates);
        }

        [Test]
        public void MissingLastNumber()
        {
            var result = Numbers.Check(Pallets, "H", 5, 7, new[] { ("a", 6), ("b", 5) }).Result;
            CollectionAssert.AreEqual(new[] { (7, 7) }, result.Gaps);
            CollectionAssert.IsEmpty(result.Duplicates);
        }

        [Test]
        public void EmptyAndCompleteAtIntegerLimit()
        {
            const int max = int.MaxValue;
            var empty = Numbers.Check(Pallets, "H", 1, max, Array.Empty<(string, int)>());
            CollectionAssert.AreEqual(new[] { (1, max) }, empty.Result.Gaps);
            Assert.IsTrue(Numbers.Check(Pallets, "H", max, max, new[] { ("a", max) }).Result.IsExact);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Numbers.Check(null, null, 0, 0, null);
            var blocked = Numbers.Check(CargoFit.Feature.None, null, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var one = new[] { ("a", 2) };
            Assert.Throws<ArgumentException>(() => Numbers.Check(Pallets, " ", 1, 2, one));
            Assert.Throws<ArgumentNullException>(() => Numbers.Check(Pallets, "H", 1, 2, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Numbers.Check(Pallets, "H", 0, 2, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => Numbers.Check(Pallets, "H", 3, 2, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => Numbers.Check(Pallets, "H", 1, 1, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => Numbers.Check(Pallets, "H", 3, 4, one));
            Assert.Throws<ArgumentException>(() => Numbers.Check(Pallets, "H", 1, 2, new[] { (" ", 1) }));
            Assert.Throws<ArgumentException>(() => Numbers.Check(Pallets, "H", 1, 2, new[] { ("a", 1), ("a", 2) }));
        }
    }
}
