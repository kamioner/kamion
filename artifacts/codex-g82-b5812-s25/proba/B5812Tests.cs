using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SeedlingHandover;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample loads and quantities.
    public class B5812Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Tray[] Load() => new[] { new Tray("a", 5), new Tray("A", 10) };

        [Test]
        public void PartialReceiptsAreRepeatable()
        {
            var trays = Load();
            var entries = new[] {
                new Entry("z", "A", 2, 1, "dry"), new Entry("a", "a", 1, 2, "dry"),
                new Entry("b", "A", 0, 2, "broken"), new Entry("c", "A", 3, 2, "dry")
            };
            for (int run = 0; run < 2; run++)
            {
                var (fit, result) = Settle(Pallets | CargoFit.Feature.Refrigeration, trays, entries);
                Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
                Assert.AreEqual(Outcome.Completed, result.Status);
                Assert.AreEqual(null, result.FailedEntryIndex);
                Assert.AreEqual("A,a", string.Join(",", result.Trays.Keys));
                var first = result.Trays["A"];
                Assert.AreEqual(5, first.Accepted);
                Assert.AreEqual(5, first.Rejected);
                Assert.AreEqual(0, first.Remaining);
                Assert.AreEqual("broken,dry", string.Join(",", first.Returns.Keys));
                Assert.AreEqual(3, first.Returns["dry"]);
                Assert.AreEqual(2, first.Returns["broken"]);
                var other = result.Trays["a"];
                Assert.AreEqual(1, other.Accepted);
                Assert.AreEqual(2, other.Returns["dry"]);
                Assert.AreEqual(2, other.Remaining);
                Assert.AreEqual("a", trays[0].Id);
                Assert.AreEqual("z", entries[0].Id);
            }
        }

        [Test]
        public void StopsBeforeFirstExcess()
        {
            var result = Settle(Pallets, Load(), new[] {
                new Entry("z", "a", 1, 1, "dry"), new Entry("y", "a", 2, 2, "dry"),
                new Entry("b", "A", 1), new Entry("a", "A", 11)
            }).Operation;
            Assert.AreEqual(Outcome.InsufficientStock, result.Status);
            Assert.AreEqual(1, result.FailedEntryIndex);
            Assert.AreEqual("y", result.FailedEntryId);
            Assert.AreEqual(1, result.Trays["a"].Accepted);
            Assert.AreEqual(1, result.Trays["a"].Returns["dry"]);
            Assert.AreEqual(3, result.Trays["a"].Remaining);
            Assert.AreEqual(10, result.Trays["A"].Remaining);
        }

        [Test]
        public void LargeCountsDoNotWrap()
        {
            var trays = new[] { new Tray("A", int.MaxValue) };
            var result = Settle(Pallets, trays, new[] {
                new Entry("x", "A", int.MaxValue, int.MaxValue, "dry")
            }).Operation;
            Assert.AreEqual(Outcome.InsufficientStock, result.Status);
            Assert.AreEqual(0, result.FailedEntryIndex);
            Assert.AreEqual(int.MaxValue, result.Trays["A"].Remaining);
            Assert.AreEqual(0, result.Trays["A"].Returns.Count);
            var full = Settle(Pallets, trays, new[] { new Entry("x", "A", int.MaxValue) }).Operation;
            Assert.AreEqual(0, full.Trays["A"].Remaining);
            Assert.AreEqual(int.MaxValue, full.Trays["A"].Accepted);
        }

        [Test]
        public void EmptyLogAndEmptyTray()
        {
            var trays = new[] { new Tray("A", 0) };
            var empty = Settle(Pallets, trays, new Entry[0]).Operation;
            Assert.AreEqual(Outcome.Completed, empty.Status);
            Assert.AreEqual(0, empty.Trays["A"].Remaining);
            Assert.AreEqual(Outcome.InsufficientStock,
                Settle(Pallets, trays, new[] { new Entry("x", "A", 1) }).Operation.Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = Settle(declared, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
                Assert.AreEqual(null, unknown.Operation);
            }
            var missing = Settle(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(null, missing.Operation);
        }

        [Test]
        public void InvalidDefinitions()
        {
            foreach (var trays in new Tray[][] { null, new Tray[0], new[] { new Tray(" ", 1) },
                new[] { new Tray("A", -1) }, new[] { new Tray("A", 1), new Tray("A", 2) } })
                Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, trays, new Entry[0]).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, Load(), null).Operation.Status);
        }

        [Test]
        public void InvalidEntriesHaveNoBalances()
        {
            foreach (var bad in new[] {
                new Entry(null, "A", 1), new Entry("x", null, 1), new Entry("x", "Z", 1),
                new Entry("same", "a", 1), new Entry("x", "A", -1), new Entry("x", "A", 1, -1),
                new Entry("x", "A", 0), new Entry("x", "A", 0, 1, " "), new Entry("x", "A", 1, 0, "dry")
            })
            {
                var result = Settle(Pallets, Load(), new[] { new Entry("same", "A", 1), bad }).Operation;
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.FailedEntryIndex);
                Assert.AreEqual(null, result.Trays);
            }
        }
    }
}
