using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SeedlingDoorOrder;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stop and pallet IDs.
    public class B5807Tests
    {
        [Test]
        public void FirstObstructionAfterDeliveryPreservesDoorOrder()
        {
            var row = new[] { new Pallet("0", "Z"), new Pallet("z", "C"),
                new Pallet("1", "B"), new Pallet("2", "B"), new Pallet("a", "C"),
                new Pallet("3", "B"), new Pallet("4", "C") };
            var stops = new[] { "Z", "B", "C" };
            var original = (Pallet[])row.Clone();
            for (int repeat = 0; repeat < 2; repeat++)
            {
                var result = Check(Pallets | Refrigeration, row, stops);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual("B", result.Operation.FirstBlockedStopId);
                CollectionAssert.AreEqual(new[] { "z", "a" }, result.Operation.BlockingPalletIds);
                CollectionAssert.AreEqual(original, row);
                CollectionAssert.AreEqual(new[] { "Z", "B", "C" }, stops);
            }
        }

        [Test]
        public void SameRecipientAndEmptyStopsAreClear()
        {
            var row = new[] { new Pallet("p", "a"), new Pallet("P", "a"), new Pallet("q", "A") };
            var result = Check(Pallets, row, new[] { "a", "X", "A" }).Operation;
            Assert.IsNull(result.FirstBlockedStopId);
            Assert.IsEmpty(result.BlockingPalletIds);
        }

        [Test]
        public void EmptyRouteIsClear()
        {
            var result = Check(Pallets, Array.Empty<Pallet>(), Array.Empty<string>()).Operation;
            Assert.IsNull(result.FirstBlockedStopId);
            Assert.IsEmpty(result.BlockingPalletIds);
        }

        [Test]
        public void FirstStopWinsEvenWhenLaterStopsWouldAlsoBeBlocked()
        {
            var row = new[] { new Pallet("c", "C"), new Pallet("a", "A"), new Pallet("b", "B") };
            var result = Check(Pallets, row, new[] { "A", "B", "C" }).Operation;
            Assert.AreEqual("A", result.FirstBlockedStopId);
            CollectionAssert.AreEqual(new[] { "c" }, result.BlockingPalletIds);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(None, CargoFit.Verdict.Incompatible)]
        [TestCase(LooseBulk, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Check(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Operation);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenBeyondFirstBlocker()
        {
            var stops = new[] { "A", "B" };
            var empty = Array.Empty<Pallet>();
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, stops));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, empty, new[] { "A", "A" }));
            foreach (string id in new[] { null, "", " " })
            {
                Assert.Throws<ArgumentException>(() => Check(Pallets, empty, new[] { id }));
                Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Pallet(id, "A") }, stops));
                Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Pallet("p", id) }, stops));
            }
            var row = new[] { new Pallet("p", "B"), new Pallet("q", "A"), new Pallet("p", "A") };
            Assert.Throws<ArgumentException>(() => Check(Pallets, row, stops));
            row[2] = new Pallet("r", "C");
            Assert.Throws<ArgumentException>(() => Check(Pallets, row, stops));
        }
    }
}
