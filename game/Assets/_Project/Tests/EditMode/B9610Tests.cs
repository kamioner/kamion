using System;
using Game.Gameplay;
using NUnit.Framework;
using Relay = Game.Gameplay.ShuttleHallRelay;
using Trip = Game.Gameplay.ShuttleHallRelay.Trip;

namespace Game.Tests.EditMode
{
    // Fictional hall-relay scenario (WORKING_VALUE). Minutes are continuous simulation time.
    public sealed class B9610Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private const long Release = 1500, Load = 25, Setup = 20, Final = 1680;

        private static Trip[] Sample() => new[]
        {
            new Trip("wczesny", 1510, 1540),
            new Trip("B", 1525, 1580),
            new Trip("A", 1530, 1570),
            new Trip("C", 1525, 1570),
            new Trip("pozny", 1600, 1665)
        };

        [Test]
        public void SelectsEarliestArrivalAfterLoadWithSpareMinutes()
        {
            var result = Relay.Choose(Pallets, Release, Load, Setup, Final, Sample());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(Relay.Outcome.Selected, result.Result);
            Assert.AreEqual("A", result.Selected.Value.TripId);
            Assert.AreEqual(1530L, result.Selected.Value.DepartMinute);
            Assert.AreEqual(1570L, result.Selected.Value.ArriveMinute);
            Assert.AreEqual(1525L, result.Selected.Value.LoadedAt);
            Assert.AreEqual(1590L, result.Selected.Value.ReadyAt);
            Assert.AreEqual(90L, result.Selected.Value.SpareMinutes);
        }

        [Test]
        public void SetupEndingAtFinalStartLeavesZeroSpare()
        {
            var trips = new[] { new Trip("granica", 1525, 1660) };
            var result = Relay.Choose(Pallets, Release, Load, Setup, Final, trips);
            Assert.AreEqual(Relay.Outcome.Selected, result.Result);
            Assert.AreEqual("granica", result.Selected.Value.TripId);
            Assert.AreEqual(1680L, result.Selected.Value.ReadyAt);
            Assert.AreEqual(0L, result.Selected.Value.SpareMinutes);

            var late = Relay.Choose(Pallets, Release, Load, Setup + 1, Final, trips);
            Assert.AreEqual(Relay.Outcome.Infeasible, late.Result);
            Assert.IsNull(late.Selected);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Relay.Choose(null, -1, -1, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.IsNull(unknown.Selected);

            var rejected = Relay.Choose(CargoFit.Feature.None, -1, -1, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
            Assert.IsNull(rejected.Selected);

            var compatible = Relay.Choose(Pallets | CargoFit.Feature.Refrigeration,
                Release, Load, Setup, Final, Sample());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Status);
            Assert.AreEqual("A", compatible.Selected.Value.TripId);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var trip = new Trip("A", 1525, 1570);
            Assert.Throws<ArgumentNullException>(() =>
                Relay.Choose(Pallets, Release, Load, Setup, Final, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Relay.Choose(Pallets, -1, Load, Setup, Final, new[] { trip }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Relay.Choose(Pallets, Release, -1, Setup, Final, new[] { trip }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Relay.Choose(Pallets, Release, Load, -1, Final, new[] { trip }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Relay.Choose(Pallets, Release, Load, Setup, -1, new[] { trip }));
            Assert.Throws<ArgumentException>(() =>
                Relay.Choose(Pallets, Release, Load, Setup, Final, new[] { trip, trip }));
            Assert.Throws<ArgumentException>(() =>
                Relay.Choose(Pallets, Release, Load, Setup, Final, new[] { new Trip(" ", 1525, 1570) }));
            Assert.Throws<ArgumentException>(() =>
                Relay.Choose(Pallets, Release, Load, Setup, Final, new[] { new Trip("A", -1, 1570) }));
            Assert.Throws<ArgumentException>(() =>
                Relay.Choose(Pallets, Release, Load, Setup, Final, new[] { new Trip("A", 1570, 1570) }));
        }

        [Test]
        public void RejectsOverflowOfLoadOrSetup()
        {
            Assert.Throws<OverflowException>(() =>
                Relay.Choose(Pallets, long.MaxValue, 1, Setup, Final, Array.Empty<Trip>()));
            Assert.Throws<OverflowException>(() =>
                Relay.Choose(Pallets, Release, Load, 1, Final, new[] { new Trip("A", 1525, long.MaxValue) }));
        }

        [Test]
        public void EmptyOrMissedTripsAreInfeasibleNotInvalid()
        {
            var empty = Relay.Choose(Pallets, Release, Load, Setup, Final, Array.Empty<Trip>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Status);
            Assert.AreEqual(Relay.Outcome.Infeasible, empty.Result);
            Assert.IsNull(empty.Selected);

            var missed = Relay.Choose(Pallets, Release, Load, Setup, Final,
                new[] { new Trip("wczesny", 1510, 1540), new Trip("pozny", 1600, 1665) });
            Assert.AreEqual(Relay.Outcome.Infeasible, missed.Result);
            Assert.IsNull(missed.Selected);
        }

        [Test]
        public void RepeatDoesNotMutateInputsAndBreaksTiesByOrdinalId()
        {
            var trips = Sample();
            var original = (Trip[])trips.Clone();
            var first = Relay.Choose(Pallets, Release, Load, Setup, Final, trips);
            var reversed = new[] { trips[4], trips[3], trips[2], trips[1], trips[0] };
            var second = Relay.Choose(Pallets, Release, Load, Setup, Final, reversed);
            Assert.AreEqual("A", first.Selected.Value.TripId);
            Assert.AreEqual(first.Selected.Value.TripId, second.Selected.Value.TripId);
            Assert.AreEqual(first.Selected.Value.SpareMinutes, second.Selected.Value.SpareMinutes);
            Assert.AreEqual(original[0].Id, trips[0].Id);
            Assert.AreEqual(original[2].ArriveMinute, trips[2].ArriveMinute);
            Assert.AreEqual(original.Length, trips.Length);

            var tie = Relay.Choose(Pallets, Release, Load, Setup, Final,
                new[] { new Trip("a", 1525, 1570), new Trip("Z", 1530, 1570) });
            Assert.AreEqual("Z", tie.Selected.Value.TripId);
        }
    }
}
