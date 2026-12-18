using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakLaunch;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4707Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Window[] None = Array.Empty<Window>();

        [Test]
        public void EndsAtBreakAndClosingWithoutReordering()
        {
            var groups = new[] { new Group("Z", 5), new Group("A", 2), new Group("a", 3) };
            var result = Check(Pallets, new[] { new Window(1435, 1450) },
                new[] { new Window(1440, 1445) }, groups);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsNull(result.Schedule.FirstRefusedId);
            CollectionAssert.AreEqual(new[] { ("Z", new Window(1435, 1440)),
                ("A", new Window(1445, 1447)), ("a", new Window(1447, 1450)) },
                result.Schedule.Launches);
            Assert.AreEqual("Z", groups[0].Id);
        }

        [Test]
        public void SkipsShortGapAndStopsBeforeSmallerFollower()
        {
            var plan = Check(Pallets, new[] { new Window(0, 12) }, new[] { new Window(3, 5) },
                new[] { new Group("B", 4), new Group("C", 4), new Group("A", 1) }).Schedule;
            CollectionAssert.AreEqual(new[] { ("B", new Window(5, 9)) }, plan.Launches);
            Assert.AreEqual("C", plan.FirstRefusedId);
        }

        [Test]
        public void UnionsWindowsAndCarriesBreakAcrossClosing()
        {
            var hours = new[] { new Window(20, 25), new Window(0, 10), new Window(25, 30) };
            var pauses = new[] { new Window(9, 22), new Window(2, 11) };
            var plan = Check(Pallets, hours, pauses, new[] { new Group("X", 8) }).Schedule;
            CollectionAssert.AreEqual(new[] { ("X", new Window(22, 30)) }, plan.Launches);
            Assert.AreEqual(20L, hours[0].Start);
            Assert.AreEqual(9L, pauses[0].Start);
        }

        [Test]
        public void EmptyQueueAndClosedPier()
        {
            Assert.IsNull(Check(Pallets, None, None, Array.Empty<Group>()).Schedule.FirstRefusedId);
            var closed = Check(Pallets, None, None, new[] { new Group("X", 1) }).Schedule;
            Assert.IsEmpty(closed.Launches);
            Assert.AreEqual("X", closed.FirstRefusedId);
        }

        [Test]
        public void RemainingCapacityCannotWrap()
        {
            var plan = Check(Pallets, new[] { new Window(1, long.MaxValue) }, None,
                new[] { new Group("X", long.MaxValue) }).Schedule;
            Assert.IsEmpty(plan.Launches);
            Assert.AreEqual("X", plan.FirstRefusedId);
        }

        [Test]
        public void CargoGatePrecedesScenarioAccess()
        {
            var unknown = Check(null, null, null, null);
            var incompatible = Check(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Schedule);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Schedule);
        }

        [Test]
        public void ValidatesWholeQueueEvenWhenClosed()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, None, None, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, None, None,
                new[] { new Group(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, None, None,
                new[] { new Group("X", 1), new Group("X", 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, None, None,
                new[] { new Group("X", 0) }));
        }

        [Test]
        public void RejectsInvalidAndDuplicateWindows()
        {
            var empty = Array.Empty<Group>();
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, None, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Check(Pallets, new[] { new Window(-1, 2) }, None, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Check(Pallets, None, new[] { new Window(2, 2) }, empty));
            Assert.Throws<ArgumentException>(() =>
                Check(Pallets, None, new[] { new Window(1, 3), new Window(1, 3) }, empty));
        }
    }
}
