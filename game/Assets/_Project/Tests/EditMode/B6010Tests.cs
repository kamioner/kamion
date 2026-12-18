using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BilliardCrewSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and absolute simulation minutes.
    public class B6010Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TouchingWindowsAcrossMidnightEndExactlyAtClosing()
        {
            var crew = new[] { new Window("b", 1440, 1460), new Window("a", 1400, 1440) };
            var ramp = new[] { new Window("x", 1420, 1445), new Window("y", 1445, 1450) };
            var result = Find(Pallets, 1430, 20, crew, ramp);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(1430L, result.Start);
            Assert.AreEqual(1450L, result.End);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 1430, 21, crew, ramp).Status);
        }

        [Test]
        public void SkipsShortOverlapAndKeepsInputOrder()
        {
            var crew = new[] { new Window("z", 20, 40), new Window("a", 20, 25),
                new Window("c", 0, 9), new Window("d", 30, 50) };
            var ramp = new[] { new Window("r", 5, 12), new Window("s", 23, 60) };
            var original = (Window[])crew.Clone();
            var other = (Window[])ramp.Clone();
            var result = Find(Pallets | CargoFit.Feature.Refrigeration, 1, 21, crew, ramp);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(23L, result.Start);
            Assert.AreEqual(44L, result.End);
            Assert.AreEqual(result, Find(Pallets, 1, 21, crew, ramp));
            CollectionAssert.AreEqual(original, crew);
            CollectionAssert.AreEqual(other, ramp);
        }

        [Test]
        public void GapsAndEmptyCalendarsAreInfeasible()
        {
            var gap = new[] { new Window("a", 0, 5), new Window("b", 6, 11) };
            var full = new[] { new Window("a", 0, 11) };
            var result = Find(Pallets, 0, 6, gap, full);
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Start);
            Assert.IsNull(result.End);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 6, full, gap).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, new Window[0], full).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 11, 1, full, full).Status);
        }

        [Test]
        public void InvalidInputIsDistinctFromNoSlot()
        {
            var valid = new[] { new Window("a", 0, 10) };
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, -1, 1, valid, valid).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 0, valid, valid).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, null, valid).Status);
            foreach (var bad in new[] { default(Window), new Window(" ", 1, 2),
                new Window("a", 10, 11), new Window("b", -1, 2),
                new Window("b", 3, 3), new Window("b", 4, 3) })
            {
                var result = Find(Pallets, 0, 1, valid, new[] { valid[0], bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Start);
                Assert.IsNull(result.End);
            }
        }

        [Test]
        public void ChecksArithmeticAtLastMinute()
        {
            const long end = long.MaxValue;
            var late = new[] { new Window("L", end - 1, end) };
            Assert.AreEqual(end, Find(Pallets, end - 1, 1, late, late).End);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, end - 1, 2, late, late).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 2, late, late).Status);
        }

        [Test]
        public void CargoVerdictPrecedesCalendarAccess()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Find(declared, 0, 1, null, null);
                Assert.AreEqual(declared == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.IsNull(result.Start);
                Assert.IsNull(result.End);
            }
        }
    }
}
