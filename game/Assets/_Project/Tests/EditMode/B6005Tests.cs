using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BilliardBallTray;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tray and physical ball IDs.
    public class B6005Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Slot[] Layout() => new[] { new Slot("Z", "B"), new Slot("A", "b") };

        [Test]
        public void CompleteInReverseScanOrder()
        {
            var result = Inspect(Pallets | CargoFit.Feature.LooseBulk, Layout(),
                new[] { new Slot("A", "b"), new Slot("Z", "B") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.Findings.Count);
        }

        [Test]
        public void SwapIsTwoMistakesWithoutEmptySlots()
        {
            var map = Layout();
            var scans = new[] { new Slot("A", "B"), new Slot("Z", "b") };
            var first = Inspect(Pallets, map, scans).Findings;
            Assert.AreEqual(2, first.Count);
            Assert.AreEqual(Issue.Misplaced, first[0].Kind);
            Assert.AreEqual(Issue.Misplaced, first[1].Kind);
            Assert.AreEqual("Z", first[0].Expected.Id);
            Assert.AreEqual("b", first[0].ActualBallId);
            Assert.AreEqual("A", first[1].Expected.Id);
            Assert.AreEqual("B", first[1].ActualBallId);
            Assert.AreEqual(first, Inspect(Pallets, map, scans).Findings);
            Assert.AreEqual(Layout(), map);
            Assert.AreEqual(new[] { new Slot("A", "B"), new Slot("Z", "b") }, scans);
        }

        [Test]
        public void ForeignAndEmptyAreDistinct()
        {
            var issues = Inspect(Pallets, Layout(), new[] { new Slot("Z", "X") }).Findings;
            Assert.AreEqual(2, issues.Count);
            Assert.AreEqual(Issue.Foreign, issues[0].Kind);
            Assert.AreEqual("X", issues[0].ActualBallId);
            Assert.AreEqual(Issue.Empty, issues[1].Kind);
            Assert.IsNull(issues[1].ActualBallId);
            Assert.AreEqual(2, Inspect(Pallets, Layout(), new[] { new Slot("A", null) }).Findings.Count);
        }

        [Test]
        public void BlockedBeforeReadingTray()
        {
            var unknown = Inspect(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(0, unknown.Findings.Count);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Inspect((CargoFit.Feature)128, null, null).Verdict);
            var blocked = Inspect(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.AreEqual(0, blocked.Findings.Count);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var empty = Array.Empty<Slot>();
            Assert.Throws<ArgumentNullException>(() => Inspect(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Inspect(Pallets, Layout(), null));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, empty, empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { default(Slot) }, empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { new Slot("Z", " ") }, empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, new[] { new Slot("Z", "B"), new Slot("A", "B") }, empty));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("z", "B") }));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("Z", " B") }));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("Z", "B"), new Slot("Z", "b") }));
            Assert.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("Z", "B"), new Slot("A", "B") }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Inspect(Pallets, Layout(), new Slot[3]));
        }
    }
}
