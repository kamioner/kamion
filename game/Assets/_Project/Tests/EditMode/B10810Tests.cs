using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishHoleRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny scenariusz zawodów.
    public class B10810Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Item Rod = new Item("rod", 1);

        [Test]
        public void PartialReceiptsKeepFirstMinuteAndOrdinalDeficits()
        {
            var holes = new[] {
                new Hole("a", new Item("rod", 3), new Item("Tent", 2)),
                new Hole("Z", new Item("rod", 2), new Item("Tent", 1))
            };
            var result = Evaluate(Pallets, holes, new[] {
                new Receipt("1", "Z", 1439, Rod, new Item("Tent", 1)),
                new Receipt("2", "a", 1440, Rod),
                new Receipt("3", "Z", 1441, new Item("rod", 2)),
                new Receipt("4", "Z", 1450, Rod)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var rows = result.Releases;
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Z", rows[0].HoleId);
            Assert.AreEqual(1441L, rows[0].ReadyMinute);
            Assert.AreEqual(0, rows[0].Missing.Count);
            Assert.AreEqual("a", rows[1].HoleId);
            Assert.IsNull(rows[1].ReadyMinute);
            Assert.AreEqual(2, rows[1].Missing.Count);
            Assert.AreEqual(new Item("Tent", 2), rows[1].Missing[0]);
            Assert.AreEqual(new Item("rod", 2), rows[1].Missing[1]);
        }

        [Test]
        public void LastReceiptCompletesTwoCategoriesTogether()
        {
            var holes = new[] { new Hole("H", new Item("rod", 2), new Item("boot", 3)) };
            var first = new Receipt("z", "H", 5, Rod, new Item("boot", 1));
            var before = Evaluate(Pallets, holes, new[] { first }).Releases[0];
            Assert.IsNull(before.ReadyMinute);
            Assert.AreEqual(2, before.Missing.Count);
            Assert.AreEqual(new Item("boot", 2), before.Missing[0]);
            Assert.AreEqual(Rod, before.Missing[1]);
            var last = new Receipt("a", "H", 8, new Item("boot", 2), Rod);
            var after = Evaluate(Pallets, holes, new[] { first, last }).Releases[0];
            Assert.AreEqual(8L, after.ReadyMinute);
            Assert.AreEqual(0, after.Missing.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Releases);
            var blocked = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Releases);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Evaluate((CargoFit.Feature)8, null, null).Status);
        }

        [Test]
        public void RepeatAtMinuteZeroPreservesInputOrder()
        {
            var holes = new[] { new Hole("b", new Item("rod", 2)), new Hole("A", Rod) };
            var events = new[] { new Receipt("z", "b", 0, Rod), new Receipt("a", "b", 0, Rod) };
            for (int i = 0; i < 2; i++)
            {
                var rows = Evaluate(Pallets, holes, events).Releases;
                Assert.AreEqual(Rod, rows[0].Missing[0]);
                Assert.AreEqual(0L, rows[1].ReadyMinute);
                Assert.AreEqual("b", holes[0].Id);
                Assert.AreEqual(2L, holes[0].Required[0].Units);
                Assert.AreEqual("z", events[0].Id);
                Assert.AreEqual(Rod, events[0].Items[0]);
            }
        }

        [Test]
        public void RejectsInvalidRequirements()
        {
            var none = Array.Empty<Receipt>();
            var h = new Hole("H", Rod);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Array.Empty<Hole>(), none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { h, h }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Hole(" ", Rod) }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Hole("H") }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Hole("H", Rod, Rod) }, none));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { new Hole("H", new Item("r", 0)) }, none));
        }

        [Test]
        public void RejectsInvalidEventsEvenAfterRelease()
        {
            var holes = new[] { new Hole("H", Rod) };
            var first = new Receipt("1", "H", 3, Rod);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, holes, null));
            foreach (var bad in new[] {
                first, new Receipt("", "H", 4, Rod), new Receipt("2", "h", 4, Rod),
                new Receipt("2", "H", 2, Rod), new Receipt("2", "H", 4),
                new Receipt("2", "H", 4, Rod, Rod), new Receipt("2", "H", 4, new Item("Rod", 1)),
                new Receipt("2", "H", 4, new Item("rod", -1))
            })
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, holes, new[] { first, bad }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, holes, new[] { new Receipt("1", "H", -1, Rod) }));
            var excess = new Receipt("2", "H", long.MaxValue, new Item("rod", long.MaxValue));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, holes, new[] { first, excess }));
        }
    }
}
