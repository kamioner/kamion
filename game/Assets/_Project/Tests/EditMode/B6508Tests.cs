using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CinemaRamp;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm and gross masses in g.
    public class B6508Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Platform Lift = new Platform(1100, 900, 30, 70, 40, 60, 50000);

        private static Entry Evaluate(int width, int depth, long gross, bool turn)
        {
            return Check(Pallets, Lift, new[] { new Crate("A", width, depth, gross, turn) })
                .Entries[0].Outcome;
        }

        [Test]
        public void ExactContactAndOneMillimetreOver()
        {
            Assert.AreEqual(Entry.Straight, Evaluate(1000, 800, 50000, false));
            Assert.AreEqual(Entry.TooLarge, Evaluate(1001, 800, 50000, false));
            Assert.AreEqual(Entry.TooLarge, Evaluate(1000, 801, 50000, false));
            Assert.AreEqual(Entry.TooLarge, Evaluate(801, 1000, 50000, true));
        }

        [Test]
        public void TurnRequiresPermissionAndNeed()
        {
            Assert.AreEqual(Entry.Straight, Evaluate(700, 600, 1, true));
            Assert.AreEqual(Entry.QuarterTurn, Evaluate(800, 1000, 50000, true));
            Assert.AreEqual(Entry.TooLarge, Evaluate(800, 1000, 50000, false));
        }

        [Test]
        public void TurningDoesNotChangeGrossLimit()
        {
            Assert.AreEqual(Entry.Overweight, Evaluate(800, 1000, 50001, true));
            Assert.AreEqual(Entry.Overweight, Evaluate(1000, 800, 50001, false));
            Assert.AreEqual(Entry.Overweight, Evaluate(1, 1, long.MaxValue, true));
        }

        [Test]
        public void IndependentTripsKeepOrderAndInput()
        {
            var crates = new[] {
                new Crate("z", 800, 1000, 50000, true),
                new Crate("A", 1100, 900, 1, true),
                new Crate("a", 900, 800, 50000, false)
            };
            var original = (Crate[])crates.Clone();
            var first = Check(Pallets | CargoFit.Feature.Refrigeration, Lift, crates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(3, first.Entries.Count);
            Assert.AreEqual(("z", Entry.QuarterTurn), first.Entries[0]);
            Assert.AreEqual(("A", Entry.TooLarge), first.Entries[1]);
            Assert.AreEqual(("a", Entry.Straight), first.Entries[2]);
            var second = Check(Pallets | CargoFit.Feature.Refrigeration, Lift, crates);
            CollectionAssert.AreEqual(first.Entries, second.Entries);
            CollectionAssert.AreEqual(original, crates);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var unknown = Check(null, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Entries);
            var bits = Check((CargoFit.Feature)9, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Status);
            Assert.IsNull(bits.Entries);
            var missing = Check(CargoFit.Feature.None, default, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Entries);
        }

        [Test]
        public void InvalidManifestHasNoPartialResult()
        {
            var valid = new Crate("a", 1, 1, 1, false);
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Lift, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Lift, Array.Empty<Crate>()));
            foreach (string id in new[] { null, "", " ", " a", "a" })
                Assert.Throws<ArgumentException>(() => Check(Pallets, Lift,
                    new[] { valid, new Crate(id, 2, 1, 1, true) }));
            Assert.Throws<ArgumentException>(() => Evaluate(0, 1, 1, false));
            Assert.Throws<ArgumentException>(() => Evaluate(1, -1, 1, false));
            Assert.Throws<ArgumentException>(() => Evaluate(1, 1, 0, false));
        }

        [Test]
        public void InvalidPlatformAndOverflowingMargins()
        {
            var crates = new[] { new Crate("a", 1, 1, 1, false) };
            foreach (var platform in new[] {
                new Platform(1, 1, -1, 0, 0, 0, 1),
                new Platform(1, 1, 0, 0, 0, 0, 0),
                new Platform(2, 3, 1, 1, 0, 0, 1),
                new Platform(3, 2, 0, 0, 1, 1, 1),
                new Platform(1, 1, int.MaxValue, int.MaxValue, 0, 0, 1),
                new Platform(1, int.MinValue, 0, 0, 1, 0, 1)
            })
                Assert.Throws<ArgumentException>(() => Check(Pallets, platform, crates));
        }
    }
}
