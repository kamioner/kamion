using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.BikeDockExchange;

namespace Game.Tests.EditMode
{
    public class B3008Tests
    {
        // WORKING_VALUE
        [Test]
        public void CargoFitPrecedesValidation()
        {
            Check(null, -1, 5, 4, 5, 1, 1, Outcome.Unknown);
            Check(Feature.None, -1, 5, 4, 5, 1, 1, Outcome.Incompatible);
            Check(Feature.Pallets, -1, 5, 4, 5, 1, 1, Outcome.InvalidInput);
        }

        [Test]
        public void RejectsInvalidCounts()
        {
            Check(Feature.Pallets, 6, 5, 4, 5, 1, 1, Outcome.InvalidInput);
            Check(Feature.Pallets, 4, 5, 4, 5, -1, 1, Outcome.InvalidInput);
        }

        [Test]
        public void RequiresSpaceAndOriginalStock()
        {
            Check(Feature.Pallets, 5, 5, 5, 5, 1, 1, Outcome.NoSolution);
            Check(Feature.Pallets, 1, 5, 3, 5, 2, 1, Outcome.NoSolution);
            Check(Feature.Pallets, 3, 5, 1, 5, 1, 2, Outcome.NoSolution);
        }

        [Test]
        public void PrefersPickupAndFallsBackToDelivery()
        {
            Check(Feature.Pallets, 4, 6, 2, 5, 3, 1, Outcome.Success, Order.PickupFirst, 2, 4);
            Check(Feature.Pallets, 2, 5, 5, 5, 1, 3, Outcome.Success, Order.DeliveryFirst, 4, 3);
        }

        [Test]
        public void ChecksFinalCapacityWithoutOverflow()
        {
            Check(Feature.Pallets, 5, 5, 3, 5, 1, 2, Outcome.NoSolution);
            Check(Feature.Pallets, 2, 5, int.MaxValue, int.MaxValue, 2, 1, Outcome.NoSolution);
            Check(Feature.Pallets, int.MaxValue, int.MaxValue, 1, 2, 1, 1, Outcome.Success, Order.PickupFirst, int.MaxValue, 1);
        }

        private static void Check(Feature? declared, int station, int stationCapacity,
            int truck, int truckCapacity, int pickup, int delivery, Outcome status,
            Order? sequence = null, int? stationAfter = null, int? truckAfter = null)
        {
            var result = Plan(declared, station, stationCapacity, truck, truckCapacity, pickup, delivery);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.Sequence, Is.EqualTo(sequence));
            Assert.That(result.StationAfter, Is.EqualTo(stationAfter));
            Assert.That(result.TruckAfter, Is.EqualTo(truckAfter));
        }
    }
}
