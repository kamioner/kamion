using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RinkCrew;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic staffing schedules in simulation minutes.
    public class B5010Tests
    {
        static void NoPlan(Status expected, (Status Status, Plan? Plan) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [TestCase(15, 10)]
        [TestCase(16, 16)]
        public void HandoverOrOneMinuteShortage(int replacement, int expected)
        {
            var shifts = new[] {
                new Shift("first", "A", 5, 15),
                new Shift("next", "B", replacement, 30),
                new Shift("fixed", "C", 0, 30)
            };
            var result = Find(Pallets, 10, 10, 2, shifts);
            Assert.AreEqual(Status.Planned, result.Status);
            Assert.AreEqual(expected, result.Plan.Value.Start);
            Assert.AreEqual(expected + 10, result.Plan.Value.End);
            Assert.AreEqual(expected - 10, result.Plan.Value.WaitMinutes);
        }

        [Test]
        public void OverlapCountsOnceAndSurvivesFirstEnd()
        {
            var shifts = new[] {
                new Shift("later", "a", 1440, 1450),
                new Shift("long", "A", 1432, 1450),
                new Shift("early", "A", 1430, 1441)
            };
            var original = (Shift[])shifts.Clone();
            var first = Find(Pallets | Refrigeration, 1435, 10, 2, shifts);
            Assert.AreEqual(Status.Planned, first.Status);
            Assert.AreEqual(5, first.Plan.Value.WaitMinutes);
            Assert.AreEqual(1450, first.Plan.Value.End);
            Assert.AreEqual(first, Find(Pallets | Refrigeration, 1435, 10, 2, shifts));
            CollectionAssert.AreEqual(original, shifts);
        }

        [Test]
        public void InsufficientCoverage()
        {
            NoPlan(Status.Infeasible, Find(Pallets, 0, 1, 1, Array.Empty<Shift>()));
            NoPlan(Status.Infeasible, Find(Pallets, 5, 1, 2, new[] {
                new Shift("1", "A", 0, 8), new Shift("2", "A", 3, 10),
                new Shift("3", "B", 0, 5) }));
        }

        [Test]
        public void CargoBeforeValidation()
        {
            NoPlan(Status.Unknown, Find(null, 0, 0, 0, null));
            NoPlan(Status.Unknown, Find((CargoFit.Feature)8, 0, 0, 0, null));
            NoPlan(Status.Incompatible, Find(None, 0, 0, 0, null));
            NoPlan(Status.InvalidData, Find(Pallets, 0, 1, 1, null));
        }

        [TestCase(null, "A", 0, 1)]
        [TestCase("x", " ", 0, 1)]
        [TestCase("x", "B", -1, 1)]
        [TestCase("x", "B", 1, 1)]
        [TestCase("x", "B", 2, 1)]
        [TestCase("same", "B", 0, 1)]
        public void InvalidEvenAfterUsableShift(string id, string person, int from, int to)
        {
            NoPlan(Status.InvalidData, Find(Pallets, 0, 1, 1, new[] {
                new Shift("same", "A", 0, 2), new Shift(id, person, from, to) }));
        }

        [Test]
        public void ParameterBounds()
        {
            var shifts = new[] { new Shift("x", "A", long.MaxValue - 1, long.MaxValue) };
            NoPlan(Status.InvalidData, Find(Pallets, -1, 1, 1, shifts));
            NoPlan(Status.InvalidData, Find(Pallets, 0, 0, 1, shifts));
            NoPlan(Status.InvalidData, Find(Pallets, 0, 1, 0, shifts));
            NoPlan(Status.InvalidData, Find(Pallets, long.MaxValue, 1, 1, shifts));
            NoPlan(Status.Infeasible, Find(Pallets, 0, 2, 1, shifts));
            Assert.AreEqual(long.MaxValue, Find(Pallets, 0, 1, 1, shifts).Plan.Value.End);
        }
    }
}
