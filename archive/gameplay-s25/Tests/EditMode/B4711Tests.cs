using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakDiversion;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE scenario data.
    public class B4711Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Window All = new Window(0, 100);

        private static Landing Point(string id, long meters, long start = 0, long end = 100)
            => new Landing(id, meters, All, All, new Window(start, end));

        [Test]
        public void NearLandingClosesOneMinuteEarly()
        {
            var points = new[]
            {
                Point("near", 11, 20, 29),
                new Landing("far", 30, new Window(25, 50), new Window(30, 45), new Window(20, 40)),
                Point("middle", 20, 31)
            };
            var result = Find(Pallets, 10, 10, points);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual("far", result.Plan.Value.LandingId);
            Assert.AreEqual(30L, result.Plan.Value.StartMinute);
            Assert.AreEqual("near", points[0].Id);
            Assert.AreEqual("far", points[1].Id);
        }

        [Test]
        public void StrictlyDownstreamAndOrdinalAcrossMidnight()
        {
            var late = new Window(1439, 1450);
            var points = new[] { Point("up", 9), Point("here", 10),
                new Landing("a", 11, late, late, late), new Landing("Z", 20, late, late, late) };
            var plan = Find(Pallets, 10, 11, points).Plan.Value;
            Assert.AreEqual("Z", plan.LandingId);
            Assert.AreEqual(1439L, plan.StartMinute);
            Array.Reverse(points);
            Assert.AreEqual("Z", Find(Pallets, 10, 11, points).Plan.Value.LandingId);
        }

        [Test]
        public void TouchingOrShortWindowsAndEmptyListGiveNoPlan()
        {
            var points = new[]
            {
                new Landing("touch", 1, new Window(0, 10), new Window(10, 20), All),
                new Landing("group", 2, new Window(10, 19), All, All),
                new Landing("car", 3, All, new Window(0, 9), All)
            };
            var result = Find(Pallets, 0, 10, points);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.Plan);
            Assert.IsNull(Find(Pallets, 0, 1, Array.Empty<Landing>()).Plan);
        }

        [Test]
        public void NoWrapAtMaximumMinute()
        {
            var last = new Window(long.MaxValue - 1, long.MaxValue);
            var points = new[] { new Landing("last", long.MaxValue, last, last, last) };
            Assert.IsNull(Find(Pallets, 0, long.MaxValue, points).Plan);
            Assert.AreEqual(last.Start, Find(Pallets, 0, 1, points).Plan.Value.StartMinute);
        }

        [Test]
        public void CargoGatePrecedesScenarioAccess()
        {
            var unknown = Find(null, -1, 0, null);
            var missing = Find(CargoFit.Feature.None, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Plan);
        }

        [Test]
        public void InvalidScenarioIsRejectedEvenAfterFindingPickup()
        {
            var good = Point("ok", 1);
            Assert.Throws<ArgumentNullException>(() => Find(Pallets, 0, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Pallets, -1, 1, new[] { good }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Pallets, 0, 0, new[] { good }));
            foreach (var bad in new[] { Point("ok", 0), Point(null, 2), Point("", 2), Point(" ", 2),
                Point("x", -1), Point("x", 2, -1), Point("x", 2, 5, 5),
                new Landing("x", 2, default, All, All), new Landing("x", 2, All, new Window(3, 2), All) })
                Assert.Throws<ArgumentException>(() => Find(Pallets, 0, 1, new[] { good, bad }));
        }
    }
}
