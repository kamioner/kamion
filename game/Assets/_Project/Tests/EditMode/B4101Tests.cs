using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyCollection;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic bucket counts and packing norms.
    public class B4101Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PacksEachApiaryInOrdinalOrderWithoutMutatingInputs()
        {
            var sites = new[] { new Apiary("a", 19, 5), new Apiary("Z", 19, 4) };
            var events = new[] { new Pickup("a", 3), new Pickup("Z", 3), new Pickup("a", 3) };
            var originalSites = (Apiary[])sites.Clone();
            var originalEvents = (Pickup[])events.Clone();
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, sites, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Rows.Count);
            CheckRow(result.Rows[0], "Z", 4, 0, 0);
            CheckRow(result.Rows[1], "a", 2, 3, 0);
            CollectionAssert.AreEqual(originalSites, sites);
            CollectionAssert.AreEqual(originalEvents, events);
        }

        [Test]
        public void KeepsExcessLocalAndIncludesUntouchedAndSettledSites()
        {
            var rows = Calculate(Pallets,
                new[] { new Apiary("A", 5, 2), new Apiary("B", 7, 3), new Apiary("C", 4, 2) },
                new[] { new Pickup("A", 4), new Pickup("C", 4), new Pickup("A", 4) }).Rows;
            CheckRow(rows[0], "A", 0, 0, 3);
            CheckRow(rows[1], "B", 2, 1, 0);
            CheckRow(rows[2], "C", 0, 0, 0);
        }

        private static void CheckRow(Packing row, string id, long full, long loose, long excess)
        {
            Assert.AreEqual((id, full, loose, excess),
                (row.ApiaryId, row.FullPallets, row.LooseBuckets, row.ExcessBuckets));
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void SkipsDataWhenBlocked(int mask, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = mask == -1 ? (CargoFit.Feature?)null : (CargoFit.Feature)mask;
            var result = Calculate(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsEmpty(result.Rows);
        }

        [TestCase(null, 1, 1)]
        [TestCase(" ", 1, 1)]
        [TestCase("A", -1, 1)]
        [TestCase("A", 1, 0)]
        [TestCase("A", 1, -1)]
        public void RejectsInvalidDefinition(string id, int count, int norm)
        {
            Assert.Throws<ArgumentException>(() =>
                Calculate(Pallets, new[] { new Apiary(id, count, norm) }, Array.Empty<Pickup>()));
        }

        [TestCase("", 1)]
        [TestCase("a", 1)]
        [TestCase("A", -1)]
        public void RejectsInvalidPickup(string id, int count)
        {
            Assert.Throws<ArgumentException>(() =>
                Calculate(Pallets, new[] { new Apiary("A", 1, 1) }, new[] { new Pickup(id, count) }));
        }

        [Test]
        public void RejectsDuplicatesAndMissingCollections()
        {
            var a = new Apiary("A", 0, 1);
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { a, a }, Array.Empty<Pickup>()));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, Array.Empty<Pickup>()));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, new[] { a }, null));
        }

        [Test]
        public void ChecksPickupSumAtInt64Boundary()
        {
            var sites = new[] { new Apiary("A", 0, 1) };
            var max = new Pickup("A", long.MaxValue);
            CheckRow(Calculate(Pallets, sites, new[] { max }).Rows[0], "A", 0, 0, long.MaxValue);
            Assert.Throws<OverflowException>(() =>
                Calculate(Pallets, sites, new[] { max, new Pickup("A", 1) }));
        }
    }
}
