using System;
using System.Collections;
using Game.Gameplay;
using static Game.Gameplay.BilliardBallTray;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tray and physical ball IDs.
    public class Offline
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Slot[] Layout() => new[] { new Slot("Z", "B"), new Slot("A", "b") };


        public void CompleteInReverseScanOrder()
        {
            var result = Inspect(Pallets | CargoFit.Feature.LooseBulk, Layout(),
                new[] { new Slot("A", "b"), new Slot("Z", "B") });
            Check.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Check.AreEqual(0, result.Findings.Count);
        }


        public void SwapIsTwoMistakesWithoutEmptySlots()
        {
            var map = Layout();
            var scans = new[] { new Slot("A", "B"), new Slot("Z", "b") };
            var first = Inspect(Pallets, map, scans).Findings;
            Check.AreEqual(2, first.Count);
            Check.AreEqual(Issue.Misplaced, first[0].Kind);
            Check.AreEqual(Issue.Misplaced, first[1].Kind);
            Check.AreEqual("Z", first[0].Expected.Id);
            Check.AreEqual("b", first[0].ActualBallId);
            Check.AreEqual("A", first[1].Expected.Id);
            Check.AreEqual("B", first[1].ActualBallId);
            Check.AreEqual(first, Inspect(Pallets, map, scans).Findings);
            Check.AreEqual(Layout(), map);
            Check.AreEqual(new[] { new Slot("A", "B"), new Slot("Z", "b") }, scans);
        }


        public void ForeignAndEmptyAreDistinct()
        {
            var issues = Inspect(Pallets, Layout(), new[] { new Slot("Z", "X") }).Findings;
            Check.AreEqual(2, issues.Count);
            Check.AreEqual(Issue.Foreign, issues[0].Kind);
            Check.AreEqual("X", issues[0].ActualBallId);
            Check.AreEqual(Issue.Empty, issues[1].Kind);
            Check.IsNull(issues[1].ActualBallId);
            Check.AreEqual(2, Inspect(Pallets, Layout(), new[] { new Slot("A", null) }).Findings.Count);
        }


        public void BlockedBeforeReadingTray()
        {
            var unknown = Inspect(null, null, null);
            Check.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Check.AreEqual(0, unknown.Findings.Count);
            Check.AreEqual(CargoFit.Verdict.Unknown, Inspect((CargoFit.Feature)128, null, null).Verdict);
            var blocked = Inspect(CargoFit.Feature.None, null, null);
            Check.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Check.AreEqual(0, blocked.Findings.Count);
        }


        public void RejectsMalformedData()
        {
            var empty = Array.Empty<Slot>();
            Check.Throws<ArgumentNullException>(() => Inspect(Pallets, null, empty));
            Check.Throws<ArgumentNullException>(() => Inspect(Pallets, Layout(), null));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, empty, empty));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, new[] { default(Slot) }, empty));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, new[] { new Slot("Z", " ") }, empty));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, new[] { new Slot("Z", "B"), new Slot("A", "B") }, empty));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("z", "B") }));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("Z", " B") }));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("Z", "B"), new Slot("Z", "b") }));
            Check.Throws<ArgumentException>(() => Inspect(Pallets, Layout(), new[] { new Slot("Z", "B"), new Slot("A", "B") }));
            Check.Throws<ArgumentOutOfRangeException>(() => Inspect(Pallets, Layout(), new Slot[3]));
        }
    }
}

