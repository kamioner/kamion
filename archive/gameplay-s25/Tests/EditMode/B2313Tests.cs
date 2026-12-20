using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PickupDetour;

namespace Game.Tests.EditMode
{
    public class B2313Tests
    {
        // WORKING_VALUE: synthetic routes and simulation minutes.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static (Status State, Comparison? Result) Plan(CargoFit.Feature? declared,
            long? ready = 110, long? metres = 4000, long deadline = 150,
            long loading = 5, long travel = 10) =>
            Compare(declared, 100, ready, deadline, new Leg(10000, 20),
                new Leg(metres, travel), new Leg(11000, 25), loading);

        [Test]
        public void WaitingChangesPunctuality()
        {
            var early = Plan(Pallets);
            Assert.AreEqual(Status.Compatible, early.State);
            var first = early.Result.Value;
            Assert.AreEqual(120L, first.DirectArrival);
            Assert.AreEqual(140L, first.DetourArrival);
            Assert.AreEqual(5000L, first.DeltaMetres);
            Assert.AreEqual(0L, first.WaitMinutes);
            Assert.AreEqual(20L, first.DeltaMinutes);
            Assert.AreEqual(10L, first.SlackMinutes);
            Assert.AreEqual(true, first.OnTime);

            var late = Plan(Pallets, 130).Result.Value;
            Assert.AreEqual(120L, late.DirectArrival);
            Assert.AreEqual(160L, late.DetourArrival);
            Assert.AreEqual(5000L, late.DeltaMetres);
            Assert.AreEqual(20L, late.WaitMinutes);
            Assert.AreEqual(40L, late.DeltaMinutes);
            Assert.AreEqual(-10L, late.SlackMinutes);
            Assert.AreEqual(false, late.OnTime);

            var boundary = Plan(Pallets, 120).Result.Value;
            Assert.AreEqual(0L, boundary.SlackMinutes);
            Assert.AreEqual(false, boundary.OnTime);
        }

        [Test]
        public void DeclarationGatesCalculation()
        {
            Assert.AreEqual(Status.Unknown, Plan(null).State);
            Assert.AreEqual(false, Plan(null).Result.HasValue);
            Assert.AreEqual(Status.Incompatible, Plan(CargoFit.Feature.None).State);
            Assert.AreEqual(false, Plan(CargoFit.Feature.None).Result.HasValue);
        }

        [Test]
        public void ValidatesMissingZeroRangesAndOverflow()
        {
            Assert.AreEqual(Status.Unknown, Plan(Pallets, null).State);
            Assert.AreEqual(Status.Unknown, Plan(Pallets, metres: null).State);
            Assert.AreEqual(1000L, Plan(Pallets, 0, 0).Result.Value.DeltaMetres);
            Assert.AreEqual(Status.Invalid, Plan(Pallets, deadline: 100).State);
            Assert.AreEqual(Status.Invalid, Plan(Pallets, loading: -1).State);
            Assert.AreEqual(Status.Invalid, Plan(Pallets, metres: -1).State);
            Assert.AreEqual(Status.Overflow, Plan(Pallets, metres: long.MaxValue).State);
            Assert.AreEqual(Status.Overflow, Plan(Pallets, travel: long.MaxValue).State);
            Assert.AreEqual(Status.Overflow, Plan(Pallets, long.MaxValue).State);
        }
    }
}
