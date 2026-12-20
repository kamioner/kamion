using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: example school and dome data.
    public class B6601Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FillsEarlierShowsAndRepeats()
        {
            var first = DomeSeats.Plan(Pallets, 23, 12, 2);
            var second = DomeSeats.Plan(Pallets, 23, 12, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Cargo);
            Assert.AreEqual(DomeSeats.Status.Planned, first.State);
            Assert.AreEqual(3, first.Groups.Count);
            CollectionAssert.AreEqual(new[] { 10, 10, 3 }, first.Groups);
            CollectionAssert.AreEqual(first.Groups, second.Groups);
        }

        [Test]
        public void ExactMultipleHasFullLastShow()
        {
            var plan = DomeSeats.Plan(Pallets | CargoFit.Feature.Refrigeration, 20, 12, 2);
            CollectionAssert.AreEqual(new[] { 10, 10 }, plan.Groups);
        }

        [TestCase(12, 2)]
        [TestCase(0, 0)]
        public void EmptySchool(int capacity, int crew)
        {
            var plan = DomeSeats.Plan(Pallets, 0, capacity, crew);
            Assert.AreEqual(DomeSeats.Status.Planned, plan.State);
            Assert.AreEqual(0, plan.Groups.Count);
        }

        [TestCase(2, 2)]
        [TestCase(1, 2)]
        [TestCase(0, 0)]
        public void CannotSeatStudents(int capacity, int crew)
        {
            var plan = DomeSeats.Plan(Pallets, 1, capacity, crew);
            Assert.AreEqual(DomeSeats.Status.NoSeats, plan.State);
            Assert.IsNull(plan.Groups);
        }

        [TestCase(-1, 12, 2)]
        [TestCase(0, -1, 0)]
        [TestCase(1, int.MaxValue, -1)]
        public void InvalidCounts(int students, int capacity, int crew)
        {
            var plan = DomeSeats.Plan(Pallets, students, capacity, crew);
            Assert.AreEqual(DomeSeats.Status.InvalidInput, plan.State);
            Assert.IsNull(plan.Groups);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void CargoBlocksPlan(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var plan = DomeSeats.Plan(declared, 23, 12, 2);
            Assert.AreEqual(expected, plan.Cargo);
            Assert.AreEqual(DomeSeats.Status.CargoBlocked, plan.State);
            Assert.IsNull(plan.Groups);
        }

        [Test]
        public void MaximumSchoolDoesNotOverflow()
        {
            var singles = DomeSeats.Plan(Pallets, int.MaxValue, 2, 1).Groups;
            Assert.AreEqual(int.MaxValue, singles.Count);
            Assert.AreEqual(1, singles[int.MaxValue - 1]);
            var wide = DomeSeats.Plan(Pallets, int.MaxValue, int.MaxValue, 1);
            CollectionAssert.AreEqual(new[] { int.MaxValue - 1, 1 }, wide.Groups);
        }
    }
}
