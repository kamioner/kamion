using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveReturnPool;

namespace Game.Tests
{
    // WORKING_VALUE: all scenario data.
    public sealed class B8312Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TakesReadyAtDepartureAndSkipsDamagedOverdue()
        {
            var crates = new[]
            {
                new Crate("a", true, false, 8, 12),
                new Crate("D", true, true, 0, 1),
                new Crate("Z", true, false, 10, 12),
                new Crate("F", false, false, 0, 2),
                new Crate("L", true, false, 11, 11),
                new Crate("B", true, false, 0, 9)
            };
            var before = (Crate[])crates.Clone();
            var first = Select(Pallets | CargoFit.Feature.Refrigeration, 10, 2, crates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            CollectionAssert.AreEqual(new[] { "B", "Z" }, first.Result.Taken);
            CollectionAssert.AreEqual(new[] { ("D", Reason.Damaged), ("F", Reason.NotEmpty),
                ("L", Reason.NotReady), ("a", Reason.NoSpace) }, first.Result.Left);
            CollectionAssert.AreEqual(before, crates);
            Array.Reverse(crates);
            var repeat = Select(Pallets, 10, 2, crates).Result;
            CollectionAssert.AreEqual(first.Result.Taken, repeat.Taken);
            CollectionAssert.AreEqual(first.Result.Left, repeat.Left);
        }

        [Test]
        public void NoSlotsStillReturnsPlan()
        {
            var plan = Select(Pallets, 0, 0, new[] { new Crate("X", true, false, 0, 0) }).Result;
            Assert.IsEmpty(plan.Taken);
            CollectionAssert.AreEqual(new[] { ("X", Reason.NoSpace) }, plan.Left);
        }

        [Test]
        public void ExtremeValuesDoNotWrap()
        {
            var plan = Select(Pallets, long.MaxValue, int.MaxValue, new[]
            {
                new Crate("A", true, false, long.MaxValue, long.MaxValue),
                new Crate("B", true, false, 0, 0)
            }).Result;
            CollectionAssert.AreEqual(new[] { "B", "A" }, plan.Taken);
            Assert.IsEmpty(plan.Left);
        }

        [Test]
        public void FitPrecedesManifestValidation()
        {
            var unknown = Select(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Select(CargoFit.Feature.None, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsInvalidDataEvenForExcludedCrates()
        {
            var damaged = new Crate("X", true, true, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Select(Pallets, 0, 0, null));
            Assert.Throws<ArgumentException>(() => Select(Pallets, 0, 0, new[] { damaged, damaged }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, 0, 0, new[] { default(Crate) }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, 0, 0, new[] { new Crate(" ", true, false, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Pallets, -1, 0, Array.Empty<Crate>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Pallets, 0, -1, Array.Empty<Crate>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Pallets, 0, 0, new[] { new Crate("X", true, true, -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Select(Pallets, 0, 0, new[] { new Crate("X", true, true, 0, -1) }));
        }
    }
}
