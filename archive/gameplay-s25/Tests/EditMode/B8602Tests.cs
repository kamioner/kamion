using System;
using Game.Gameplay;
using NUnit.Framework;
using Copy = Game.Gameplay.LibraryRunSeries.Copy;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional series and copy IDs.
    public class B8602Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void CompleteWithExtras()
        {
            var a = new Copy("a", "S", 1);
            var z = new Copy("Z", "S", 1);
            var second = new Copy("B", "S", 2);
            var other = new Copy("C", "s", 1);
            var extra = new Copy("D", "S", 3);
            var result = LibraryRunSeries.Select(Pallets, "S", new[] { 2, 1 },
                new[] { a, extra, other, second, z });
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.IsTrue(result.Allocation.Complete);
            CollectionAssert.AreEqual(new[] { z, second }, result.Allocation.Selected);
            CollectionAssert.AreEqual(Array.Empty<int>(), result.Allocation.Missing);
            CollectionAssert.AreEqual(new[] { other, extra, a }, result.Allocation.Surplus);
        }

        [Test]
        public void DuplicateCannotFillGap()
        {
            var a = new Copy("A", "S", 1);
            var b = new Copy("B", "S", 1);
            var result = LibraryRunSeries.Select(Pallets, "S", new[] { 1, 2 }, new[] { b, a }).Allocation;
            Assert.IsFalse(result.Complete);
            CollectionAssert.AreEqual(new[] { a }, result.Selected);
            CollectionAssert.AreEqual(new[] { 2 }, result.Missing);
            CollectionAssert.AreEqual(new[] { b }, result.Surplus);
        }

        [Test]
        public void EmptyManifestAndSparseVolumes()
        {
            var result = LibraryRunSeries.Select(Pallets, "S", new[] { int.MaxValue, 1 },
                Array.Empty<Copy>()).Allocation;
            CollectionAssert.AreEqual(new[] { 1, int.MaxValue }, result.Missing);
            Assert.AreEqual(0, result.Selected.Count);
            Assert.AreEqual(0, result.Surplus.Count);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = LibraryRunSeries.Select(null, null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Allocation);
            var blocked = LibraryRunSeries.Select(Feature.None, null, null, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Allocation);
        }

        [Test]
        public void InvalidInput()
        {
            var empty = Array.Empty<Copy>();
            var one = new[] { 1 };
            Assert.Throws<ArgumentNullException>(() => LibraryRunSeries.Select(Pallets, "S", null, empty));
            Assert.Throws<ArgumentNullException>(() => LibraryRunSeries.Select(Pallets, "S", one, null));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, " ", one, empty));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", Array.Empty<int>(), empty));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", new[] { 0 }, empty));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", new[] { 1, 1 }, empty));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", one,
                new[] { new Copy("A", "S", 1), new Copy("A", "T", 2) }));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", one,
                new[] { new Copy(null, "S", 1) }));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", one,
                new[] { new Copy("A", "", 1) }));
            Assert.Throws<ArgumentException>(() => LibraryRunSeries.Select(Pallets, "S", one,
                new[] { new Copy("A", "S", -1) }));
        }

        [Test]
        public void RepeatableWithoutMutation()
        {
            var a = new Copy("A", "S", 1);
            var b = new Copy("B", "S", 1);
            var manifest = new[] { b, a };
            var volumes = new[] { 2, 1 };
            var first = LibraryRunSeries.Select(Pallets, "S", volumes, manifest).Allocation;
            var again = LibraryRunSeries.Select(Pallets, "S", volumes, manifest).Allocation;
            var reversed = LibraryRunSeries.Select(Pallets, "S", volumes, new[] { a, b }).Allocation;
            CollectionAssert.AreEqual(new[] { b, a }, manifest);
            CollectionAssert.AreEqual(new[] { 2, 1 }, volumes);
            CollectionAssert.AreEqual(first.Selected, again.Selected);
            CollectionAssert.AreEqual(first.Missing, again.Missing);
            CollectionAssert.AreEqual(first.Surplus, again.Surplus);
            CollectionAssert.AreEqual(first.Selected, reversed.Selected);
            CollectionAssert.AreEqual(first.Missing, reversed.Missing);
            CollectionAssert.AreEqual(first.Surplus, reversed.Surplus);
        }
    }
}
