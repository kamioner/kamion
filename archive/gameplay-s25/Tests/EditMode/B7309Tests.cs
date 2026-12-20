using System;
using Game.Gameplay;
using NUnit.Framework;
using W = Game.Gameplay.BalloonMeetWindows.Window;
using static Game.Gameplay.BalloonMeetWindows;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample windows and durations.
    public class B7309Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShowAfterMidnightAllowsExactArrivalAndWindowEnd()
        {
            var result = Schedule(Pallets, 1435, 1460, 10, 15, new[] { new W("A", 1435, 1450) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(1435L, result.Unloading.Value.StartMinute);
            Assert.AreEqual(1450L, result.Unloading.Value.EndMinute);
        }

        [Test]
        public void OneMinuteLateMissesShowEvenWithOpenWindow()
        {
            var result = Schedule(Pallets, 1436, 1460, 10, 15, new[] { new W("A", 1400, 1500) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.Unloading);
        }

        [Test]
        public void LatestWindowWinsEvenWhenItClosesBeforeDeadline()
        {
            var windows = new[] { new W("B", 50, 80), new W("A", 0, 60), new W("C", 85, 100) };
            var plan = Schedule(Pallets, 5, 100, 10, 10, windows).Unloading.Value;
            Assert.AreEqual("B", plan.WindowId);
            Assert.AreEqual(70L, plan.StartMinute);
            Assert.AreEqual(80L, plan.EndMinute);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndPreservesInput()
        {
            var windows = new[] { new W("a", 0, 60), new W("Z", 5, 70) };
            for (int i = 0; i < 2; i++)
            {
                var plan = Schedule(Pallets, 0, 50, 10, 5, windows).Unloading.Value;
                Assert.AreEqual("Z", plan.WindowId);
                Assert.AreEqual(35L, plan.StartMinute);
                Assert.AreEqual("a", windows[0].Id);
                Assert.AreEqual("Z", windows[1].Id);
            }
        }

        [Test]
        public void CargoRejectionPrecedesScheduling()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var unknown = Schedule(declared, 0, 10, 0, 1, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
                Assert.IsNull(unknown.Unloading);
            }
            var rejected = Schedule(CargoFit.Feature.None, 0, 10, 0, 1, new[] { new W("A", 0, 10) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.IsNull(rejected.Unloading);
        }

        [Test]
        public void EmptyOrSplitAvailabilityIsInfeasible()
        {
            Assert.IsNull(Schedule(Pallets, 0, 10, 0, 10, Array.Empty<W>()).Unloading);
            Assert.IsNull(Schedule(Pallets, 0, 10, 0, 10,
                new[] { new W("A", 0, 5), new W("B", 5, 10) }).Unloading);
        }

        [Test]
        public void ExtremeDurationsDoNotWrap()
        {
            const long max = long.MaxValue;
            var windows = new[] { new W("A", 0, max) };
            Assert.IsNull(Schedule(Pallets, 0, 0, max, max, windows).Unloading);
            Assert.AreEqual(0L, Schedule(Pallets, 0, max, 0, max, windows).Unloading.Value.StartMinute);
        }

        [Test]
        public void RejectsBadWindowsEvenAfterFeasibleCandidate()
        {
            var valid = new W("A", 0, 10);
            Assert.Throws<ArgumentNullException>(() => Schedule(Pallets, 0, 10, 0, 1, null));
            foreach (var bad in new[] { new W(null, 0, 1), new W(" ", 0, 1), new W(" B", 0, 1),
                new W("A", 1, 2), new W("B", -1, 2), new W("B", 1, 1), new W("B", 2, 1) })
                Assert.Throws<ArgumentException>(() => Schedule(Pallets, 0, 10, 0, 1, new[] { valid, bad }));
        }

        [Test]
        public void RejectsInvalidTimes()
        {
            var empty = Array.Empty<W>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, -1, 1, 0, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, 0, -1, 0, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, 0, 1, -1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, 0, 1, 0, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Schedule(Pallets, 0, 1, 0, -1, empty));
        }
    }
}
