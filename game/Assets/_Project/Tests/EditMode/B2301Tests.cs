using System;
using Game.Gameplay;
using static Game.Gameplay.PickupStock;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario data below.
    public class B2301Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;
        static readonly Reservation[] Empty = Array.Empty<Reservation>();

        static Stock Row(string id, long? meters, long? count) =>
            new Stock(id, "p", meters, count, Empty);

        [Test]
        public void SelectsWholeBatch()
        {
            var holds = new[] { new Reservation(10, 20, 2), new Reservation(9, 20, 1) };
            var rows = new[] { new Stock("near", "p", 100, 7, holds), Row("far", 200, 5), new Stock("other", "q", 1, 50, Empty) };
            var result = Plan(P, "p", 5, 10, rows);
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.WarehouseId, Is.EqualTo("far"));
            Assert.That(result.Available, Is.EqualTo(5L));
            Assert.That(result.DriveMeters, Is.EqualTo(200L));
            Assert.That(Plan(P, "p", 5, 9, rows).Available, Is.EqualTo(6L));
            Assert.That(Plan(P, "p", 5, 20, rows).WarehouseId, Is.EqualTo("near"));
            Assert.That(rows[0].OnHand, Is.EqualTo(7L));
            Assert.That(holds[0].Pallets, Is.EqualTo(2L));
        }

        [Test]
        public void ChecksFitFirst()
        {
            Assert.That(CargoFit.Check(P, null).Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(Plan(null, "p", 5, 10, null).Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(CargoFit.Check(P, CargoFit.Feature.None).Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(Plan(CargoFit.Feature.None, "p", 5, 10, null).Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(CargoFit.Check(P, P).Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(Plan(P, "p", 5, 10, null).Outcome, Is.EqualTo(Status.MissingData));
        }

        [Test]
        public void OrdersByDistanceThenOrdinal()
        {
            var a = Row("a", 0, 9);
            var z = Row("Z", 0, 5);
            var b = Row("B", 1, 6);
            Assert.That(Plan(P, "p", 5, 10, new[] { a, z, b }).WarehouseId, Is.EqualTo("Z"));
            Assert.That(Plan(P, "p", 5, 10, new[] { b, z, a }).WarehouseId, Is.EqualTo("Z"));
        }

        [Test]
        public void ValidatesScenario()
        {
            var ok = Row("ok", 1, 5);
            var overflow = new[] { new Reservation(0, 11, long.MaxValue), new Reservation(0, 11, 1) };
            Assert.That(Plan(P, "p", 5, 10, new[] { Row("x", 1, 0) }).Outcome, Is.EqualTo(Status.Insufficient));
            Assert.That(Plan(P, "p", 5, 10, new[] { Row("x", 1, null) }).Outcome, Is.EqualTo(Status.MissingData));
            Assert.That(Plan(P, "p", 5, 10, new[] { Row("x", null, 5) }).Outcome, Is.EqualTo(Status.MissingData));
            Assert.That(Plan(P, "p", 5, 10, new[] { new Stock("x", "p", 1, 5, null) }).Outcome, Is.EqualTo(Status.MissingData));
            Assert.That(Plan(P, "p", 5, 10, new[] { Row("x", -1, 5) }).Outcome, Is.EqualTo(Status.Invalid));
            Assert.That(Plan(P, "p", 5, 10, new[] { Row("x", 1, -1) }).Outcome, Is.EqualTo(Status.Invalid));
            Assert.That(Plan(P, "p", 5, 10, new[] { ok, ok }).Outcome, Is.EqualTo(Status.Invalid));
            Assert.That(Plan(P, "p", 5, 10, new[] { new Stock("x", "p", 1, 5, new[] { new Reservation(2, 2, 1) }) }).Outcome, Is.EqualTo(Status.Invalid));
            Assert.That(Plan(P, "p", 5, 10, new[] { new Stock("x", "p", 1, 5, overflow) }).Outcome, Is.EqualTo(Status.Overflow));
            Assert.That(Plan(P, "q", 5, 10, new[] { ok }).Outcome, Is.EqualTo(Status.MissingData));
            Assert.That(Plan(P, "p", 0, 10, new[] { ok }).Outcome, Is.EqualTo(Status.Invalid));
            Assert.That(Plan(P, "p", 5, -1, new[] { ok }).Outcome, Is.EqualTo(Status.Invalid));
        }

    }
}
