using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B6504Tests
    {
        // WORKING_VALUE: synthetic seat counts and stack capacities.
        [TestCase(50, 5, 32, 10, 23L, 3L, 3)]
        [TestCase(50, 5, 35, 10, 20L, 2L, 10)]
        [TestCase(50, 5, 55, 10, 0L, 0L, 0)]
        [TestCase(50, 5, 60, 10, 0L, 0L, 0)]
        [TestCase(0, 1, 0, 10, 1L, 1L, 1)]
        [TestCase(int.MaxValue, int.MaxValue, 0, 1, 4294967294L, 4294967294L, 1)]
        public void CalculatesDelivery(int booked, int reserve, int local, int capacity,
            long chairs, long stacks, int last)
        {
            var result = CinemaSeats.Calculate(booked, reserve, local, capacity, CargoFit.Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Plan.HasValue, Is.True);
            Assert.That(result.Plan.Value.Chairs, Is.EqualTo(chairs));
            Assert.That(result.Plan.Value.Stacks, Is.EqualTo(stacks));
            Assert.That(result.Plan.Value.ChairsInLastStack, Is.EqualTo(last));
        }

        [TestCase(-1, 0, 0, 1, "reservations")]
        [TestCase(0, -1, 0, 1, "reserve")]
        [TestCase(0, 0, -1, 1, "usableLocalSeats")]
        [TestCase(0, 0, 0, 0, "stackCapacity")]
        [TestCase(0, 0, 0, -1, "stackCapacity")]
        public void RejectsInvalidCounts(int booked, int reserve, int local, int capacity, string parameter)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
                CinemaSeats.Calculate(booked, reserve, local, capacity, CargoFit.Feature.Pallets));
            Assert.That(error.ParamName, Is.EqualTo(parameter));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void WithholdsPlan(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = CinemaSeats.Calculate(50, 5, 32, 10, declared);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Plan, Is.Null);
        }

        [Test]
        public void RepeatsPlanAfterDifferentRequest()
        {
            const CargoFit.Feature features = CargoFit.Feature.Pallets | CargoFit.Feature.LooseBulk;
            var first = CinemaSeats.Calculate(50, 5, 32, 10, features);
            CinemaSeats.Calculate(0, 0, 0, 1, null);
            Assert.That(first.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(CinemaSeats.Calculate(50, 5, 32, 10, features), Is.EqualTo(first));
        }
    }
}
