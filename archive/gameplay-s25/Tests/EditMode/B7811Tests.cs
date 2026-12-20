using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.MiniGolfRain;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times and IDs are synthetic.
    public class B7811Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        private static void Check(long start, long work, long end, long pause, params Shower[] rain)
        {
            var result = Calculate(Load, start, work, rain);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Completed, result.State);
            Assert.AreEqual(end, result.Schedule.Value.EndMinute);
            Assert.AreEqual(pause, result.Schedule.Value.PauseMinutes);
        }

        [Test]
        public void DryAcrossMidnight() => Check(1435, 10, 1445, 0);

        [Test]
        public void KeepsProgress() => Check(10, 10, 23, 3, new Shower("a", 16, 19));

        [Test]
        public void ClipsAtArrivalAndMergesTouchingRain() =>
            Check(10, 5, 21, 6, new Shower("a", 5, 12), new Shower("b", 12, 16));

        [Test]
        public void OverlapNestedIntervalsAndRepeatability()
        {
            var rain = new[] { new Shower("b", 14, 21), new Shower("a", 12, 17),
                new Shower("A", 12, 14), new Shower("c", 15, 16) };
            var original = (Shower[])rain.Clone();
            Check(10, 10, 29, 9, rain);
            Check(10, 10, 29, 9, rain);
            for (int i = 0; i < rain.Length; i++)
                Assert.AreEqual(original[i], rain[i]);
        }

        [Test]
        public void DelayReachesNextRainButStopsAtNewBoundary() =>
            Check(10, 10, 28, 8, new Shower("c", 28, 40), new Shower("b", 22, 25),
                new Shower("a", 11, 16));

        [Test]
        public void BothOutsideBoundaries() =>
            Check(10, 10, 20, 0, new Shower("a", 0, 10), new Shower("b", 20, 30));

        [Test]
        public void NoWorkDuringRain() => Check(10, 0, 10, 0, new Shower("a", 9, 15));

        [Test]
        public void CargoCheckedBeforeInvalidInput()
        {
            var unknown = Calculate(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.BlockedByCargo, unknown.State);
            Assert.IsNull(unknown.Schedule);
            var missing = Calculate(CargoFit.Feature.None, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Status.BlockedByCargo, missing.State);
            Assert.IsNull(missing.Schedule);
            var bits = Calculate((CargoFit.Feature)8, 0, 1, new Shower[0]);
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Fit);
            Assert.IsNull(bits.Schedule);
        }

        private static void Reject(Status state, long start, long work, params Shower[] rain)
        {
            var result = Calculate(Load, start, work, rain);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(state, result.State);
            Assert.IsNull(result.Schedule);
        }

        [Test]
        public void InvalidInputEvenOutsideWork()
        {
            const Status bad = Status.InvalidData;
            Reject(bad, -1, 1);
            Reject(bad, 0, -1);
            Reject(bad, 0, 1, null);
            Reject(bad, 0, 1, new Shower(null, 2, 3));
            Reject(bad, 0, 1, new Shower(" ", 2, 3));
            Reject(bad, 0, 1, new Shower("a", -1, 3));
            Reject(bad, 0, 1, new Shower("a", 3, 3));
            Reject(bad, 0, 1, new Shower("a", 3, 2));
            Reject(bad, 0, 1, new Shower("a", 2, 3), new Shower("a", 4, 5));
        }

        [Test]
        public void LastMinuteAndOverflow()
        {
            const long max = long.MaxValue;
            Check(max - 3, 2, max, 1, new Shower("a", max - 3, max - 2));
            Reject(Status.TimeOverflow, max, 1);
            Reject(Status.TimeOverflow, max - 3, 2, new Shower("a", max - 3, max - 1));
        }
    }
}
