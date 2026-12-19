using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DomeDelay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes in continuous simulation minutes.
    public class B6611Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void NoSchedule(Result result, Outcome status,
            CargoFit.Verdict verdict = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(null, result.Starts);
            Assert.AreEqual(null, result.FirstUnchangedId);
        }

        [Test]
        public void WaitingAbsorbsDelayInRouteOrderAcrossMidnight()
        {
            var route = new[]
            {
                new School("Z", 5, 0, 10),
                new School("B", 5, 1444, 6),
                new School("C", 4, 1460, 5, 1465),
                new School("A", 0, 0, 1)
            };
            var original = (School[])route.Clone();
            var result = Compare(Pallets | CargoFit.Feature.Refrigeration, 1420, 10, route);
            var repeat = Compare(Pallets | CargoFit.Feature.Refrigeration, 1420, 10, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual("C", result.FirstUnchangedId);
            Assert.AreEqual(4, result.Starts.Count);
            long[] planned = { 1425, 1444, 1460, 1465 };
            long[] delayed = { 1435, 1450, 1460, 1465 };
            long[] shifts = { 10, 6, 0, 0 };
            for (int i = 0; i < original.Length; i++)
            {
                var start = result.Starts[i];
                Assert.AreEqual(original[i], route[i]);
                Assert.AreEqual(original[i].Id, start.Id);
                Assert.AreEqual(planned[i], start.PlannedMinute);
                Assert.AreEqual(delayed[i], start.DelayedMinute);
                Assert.AreEqual(shifts[i], start.ShiftMinutes);
                Assert.AreEqual(start, repeat.Starts[i]);
            }
            Assert.AreEqual(result.FirstUnchangedId, repeat.FirstUnchangedId);
        }

        [TestCase(0, 0, "S")]
        [TestCase(5, 0, "S")]
        [TestCase(6, 1, null)]
        public void FirstSchoolWaitAndExactClosing(int delay, int shift, string first)
        {
            var result = Compare(Pallets, 0, delay, new[] { new School("S", 0, 5, 2, 8) });
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual((long)shift, result.Starts[0].ShiftMinutes);
            Assert.AreEqual(first, result.FirstUnchangedId);
        }

        [TestCase(7)]
        [TestCase(8)]
        public void LateFinishOrStartAtCloseIsInfeasible(int delay)
        {
            NoSchedule(Compare(Pallets, 0, delay, new[] { new School("S", 0, 5, 2, 8) }),
                Outcome.Infeasible);
        }

        [Test]
        public void CargoVerdictPrecedesRoute()
        {
            NoSchedule(Compare(null, 0, 0, null), Outcome.CargoBlocked, CargoFit.Verdict.Unknown);
            NoSchedule(Compare((CargoFit.Feature)9, 0, 0, null), Outcome.CargoBlocked, CargoFit.Verdict.Unknown);
            NoSchedule(Compare(CargoFit.Feature.None, 0, 0, new[] { new School("S", 1, 0, 1) }),
                Outcome.CargoBlocked, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidRouteAndClocks()
        {
            var route = new[] { new School("S", 0, 0, 1) };
            NoSchedule(Compare(Pallets, 0, 0, null), Outcome.InvalidData);
            NoSchedule(Compare(Pallets, 0, 0, new School[0]), Outcome.InvalidData);
            NoSchedule(Compare(Pallets, -1, 0, route), Outcome.InvalidData);
            NoSchedule(Compare(Pallets, 0, -1, route), Outcome.InvalidData);
            NoSchedule(Compare(Pallets, 0, 0, new[] { new School("S", 0, 0, 2, 1), route[0] }),
                Outcome.InvalidData);
        }

        [TestCase(null, 0, 0, 1, 10)]
        [TestCase(" ", 0, 0, 1, 10)]
        [TestCase(" S", 0, 0, 1, 10)]
        [TestCase("S", -1, 0, 1, 10)]
        [TestCase("S", 0, -1, 1, 10)]
        [TestCase("S", 0, 0, 0, 10)]
        [TestCase("S", 0, 2, 1, 2)]
        [TestCase("S", 0, 3, 1, 2)]
        public void InvalidSchool(string id, int drive, int earliest, int service, int close)
        {
            NoSchedule(Compare(Pallets, 0, 0, new[] { new School(id, drive, earliest, service, close) }),
                Outcome.InvalidData);
        }

        [Test]
        public void CheckedDepartureDriveAndFinalService()
        {
            var route = new[] { new School("S", 1, 0, 1) };
            NoSchedule(Compare(Pallets, long.MaxValue, 1, route), Outcome.InvalidData);
            NoSchedule(Compare(Pallets, long.MaxValue - 1, 1, route), Outcome.InvalidData);
            NoSchedule(Compare(Pallets, long.MaxValue - 2, 1, route), Outcome.InvalidData);
            Assert.AreEqual(Outcome.Success, Compare(Pallets, long.MaxValue - 3, 1, route).Status);
        }
    }
}
