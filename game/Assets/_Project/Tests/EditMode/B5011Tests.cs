using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RinkBuffer;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet counts and simulation minutes.
    public class B5011Tests
    {
        const CargoFit.Feature Truck = CargoFit.Feature.Pallets;

        static Movement In(string id, long at, long count) => new Movement(id, at, Kind.Delivery, count);
        static Movement Out(string id, long at, long count) => new Movement(id, at, Kind.Withdrawal, count);

        static void Check(Status status, long? peak, Movement? first, long capacity, long initial,
            params Movement[] moves)
        {
            var result = Evaluate(Truck, capacity, initial, moves);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(peak, result.Peak);
            Assert.AreEqual(first, result.FirstViolation);
        }

        [Test]
        public void ContinuousMinutesAndRepeatability()
        {
            var moves = new[] { Out("b", 1441, 3), In("B", 1439, 2) };
            var copy = (Movement[])moves.Clone();
            Check(Status.Feasible, 3, null, 4, 1, moves);
            Check(Status.Feasible, 3, null, 4, 1, moves);
            Assert.AreEqual(copy[0], moves[0]);
            Assert.AreEqual(copy[1], moves[1]);
        }

        [Test]
        public void LastSpaceFreedBeforeDelivery()
        {
            Check(Status.Feasible, 1, null, 1, 1, In("d", 0, 1), Out("w", 0, 1));
        }

        [Test]
        public void EmptyYardCannotUseSimultaneousDelivery()
        {
            var take = Out("w", 8, 1);
            Check(Status.Shortage, 3, take, 2, 0, In("d", 8, 4), take);
        }

        [Test]
        public void FirstExcessSurvivesHigherPeakAndLaterShortage()
        {
            var excess = In("z", 2, 2);
            Check(Status.OverCapacity, 5, excess, 1, 0, excess, In("a", 2, 3), Out("w", 3, 6));
        }

        [Test]
        public void WithdrawalsKeepInputOrder()
        {
            var second = Out("a", 1, 1);
            Check(Status.Shortage, 1, second, 1, 1, Out("z", 1, 1), second);
        }

        [Test]
        public void OpeningStockCountsBeforeMinuteZero()
        {
            Check(Status.OverCapacity, 2, null, 1, 2, Out("w", 0, 2));
            Check(Status.Feasible, 0, null, 0, 0);
            Check(Status.Feasible, 2, null, 2, 2);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Evaluate(feature, -1, -1, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? Status.Incompatible : Status.Unknown,
                    result.Status);
                Assert.AreEqual(null, result.Peak);
                Assert.AreEqual(null, result.FirstViolation);
            }
            Assert.AreEqual(Status.Feasible,
                Evaluate(Truck | CargoFit.Feature.Refrigeration, 1, 0, Array.Empty<Movement>()).Status);
        }

        [Test]
        public void InvalidDefinitionsInvalidateWholeSchedule()
        {
            Check(Status.InvalidData, null, null, -1, 0);
            Check(Status.InvalidData, null, null, 1, -1);
            Check(Status.InvalidData, null, null, 1, 0, null);
            Check(Status.InvalidData, null, null, 1, 0, Out("x", 0, 1), In("x", 1, 1));
            foreach (var bad in new[] { In(null, 0, 1), In(" ", 0, 1), In("x", -1, 1),
                Out("x", 0, 0), In("x", 0, -1), new Movement("x", 0, (Kind)2, 1) })
                Check(Status.InvalidData, null, null, 1, 0, bad);
        }

        [Test]
        public void CheckedBalanceAtBothLimits()
        {
            Check(Status.Feasible, long.MaxValue, null, long.MaxValue, 0, In("d", long.MaxValue, long.MaxValue));
            Check(Status.InvalidData, null, null, long.MaxValue, long.MaxValue, In("d", 0, 1));
            Check(Status.InvalidData, null, null, 1, 0, Out("w", 0, long.MaxValue), Out("v", 1, 2));
        }
    }
}
