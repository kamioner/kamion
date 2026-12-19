using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaJudgeRelay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional shifts in continuous simulation minutes.
    public class B9307Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ReturnExtendsOccupancyAndFirstPeakWins()
        {
            var shifts = new[] { new Shift("C", 32, 40, 0), new Shift("A", 10, 20, 5),
                                 new Shift("B", 22, 35, 1) };
            var original = (Shift[])shifts.Clone();
            var result = Calculate(Pallets, shifts, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(2, result.MinimumPool);
            Assert.AreEqual(22L, result.FirstPeakMinute);
            Assert.AreEqual(result, Calculate(Pallets, shifts, 2));
            CollectionAssert.AreEqual(original, shifts);
        }

        [Test]
        public void ReleaseAtNextStartAllowsReuse()
        {
            var result = Calculate(Pallets, new[] { new Shift("A", 1430, 1440, 5),
                                                    new Shift("B", 1445, 1450, 0) });
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(1, result.MinimumPool);
            Assert.AreEqual(1430L, result.FirstPeakMinute);
        }

        [Test]
        public void SimultaneousStartsExceedStock()
        {
            var result = Calculate(Pallets, new[] { new Shift("a", 0, 1, 0),
                                                    new Shift("A", 0, 2, 0) }, 1);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.AreEqual(2, result.MinimumPool);
            Assert.AreEqual(0L, result.FirstPeakMinute);
        }

        [Test]
        public void EmptyScheduleHasNoPeak()
        {
            var result = Calculate(Pallets, new Shift[0]);
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(0, result.MinimumPool);
            Assert.IsNull(result.FirstPeakMinute);
        }

        [Test]
        public void CargoCheckedBeforeSchedule()
        {
            var unknown = Calculate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.CargoBlocked, unknown.State);
            Assert.IsNull(unknown.MinimumPool);
            Assert.IsNull(unknown.FirstPeakMinute);
            var blocked = Calculate(CargoFit.Feature.None, new Shift[0]);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Status.CargoBlocked, blocked.State);
            Assert.IsNull(blocked.MinimumPool);
            Assert.IsNull(blocked.FirstPeakMinute);
        }

        [Test]
        public void RejectsInvalidInputsWithoutPartialResult()
        {
            var valid = new Shift("A", 0, 1, 0);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, null).State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new[] { valid }, -1).State);
            foreach (var bad in new[] { valid, default(Shift), new Shift(" ", 1, 2, 0),
                new Shift("B", -1, 2, 0), new Shift("B", 1, 1, 0), new Shift("B", 2, 1, 0),
                new Shift("B", 1, 2, -1), new Shift("B", 1, long.MaxValue, 1) })
            {
                var result = Calculate(Pallets, new[] { valid, bad });
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.MinimumPool);
                Assert.IsNull(result.FirstPeakMinute);
            }
        }
    }
}
