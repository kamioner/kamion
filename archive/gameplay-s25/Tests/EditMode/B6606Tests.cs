using System;
using Game.Gameplay;
using NUnit.Framework;
using Pallet = Game.Gameplay.DomeStops.Pallet;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic route and pallet IDs.
    public class B6606Tests
    {
        private const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        [Test]
        public void AccessibleInRouteOrder()
        {
            var row = new[] { new Pallet("p", "a"), new Pallet("P", "A") };
            var result = DomeStops.Check(row, new[] { "a", "empty", "A" },
                Fit | CargoFit.Feature.Refrigeration);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Delivery.SchoolId, Is.Null);
            Assert.That(result.Delivery.BlockingPalletIds, Is.Empty);
        }

        [Test]
        public void EmptyDelivery()
        {
            var result = DomeStops.Check(Array.Empty<Pallet>(), new[] { "A" }, Fit);
            Assert.That(result.Delivery.SchoolId, Is.Null);
            Assert.That(result.Delivery.BlockingPalletIds, Is.Empty);
        }

        [Test]
        public void FirstInterleavingAfterEarlierDeliveryIsRepeatable()
        {
            var row = new[]
            {
                new Pallet("0", "A"), new Pallet("z", "D"), new Pallet("1", "B"),
                new Pallet("a", "C"), new Pallet("2", "B"), new Pallet("3", "D")
            };
            var schools = new[] { "A", "B", "C", "D" };
            var original = (Pallet[])row.Clone();
            var first = DomeStops.Check(row, schools, Fit).Delivery;
            var again = DomeStops.Check(row, schools, Fit).Delivery;
            Assert.That(first.SchoolId, Is.EqualTo("B"));
            Assert.That(first.BlockingPalletIds, Is.EqualTo(new[] { "z", "a" }));
            Assert.That(again.SchoolId, Is.EqualTo(first.SchoolId));
            Assert.That(again.BlockingPalletIds, Is.EqualTo(first.BlockingPalletIds));
            Assert.That(row, Is.EqualTo(original));
            Assert.That(schools, Is.EqualTo(new[] { "A", "B", "C", "D" }));
        }

        [Test]
        public void UnknownSchoolEvenBehindObstruction()
        {
            var row = new[] { new Pallet("1", "B"), new Pallet("2", "A"), new Pallet("3", "X") };
            Assert.Throws<ArgumentException>(() => DomeStops.Check(row, new[] { "A", "B" }, Fit));
        }

        [Test]
        public void RejectInvalidDefinitions()
        {
            var route = new[] { "A" };
            var p = new Pallet("1", "A");
            Assert.Throws<ArgumentNullException>(() => DomeStops.Check(null, route, Fit));
            Assert.Throws<ArgumentNullException>(() => DomeStops.Check(new[] { p }, null, Fit));
            Assert.Throws<ArgumentException>(() => DomeStops.Check(new[] { p, p }, route, Fit));
            Assert.Throws<ArgumentException>(() => DomeStops.Check(new[] { p }, new[] { "A", "A" }, Fit));
            Assert.Throws<ArgumentException>(() => DomeStops.Check(new[] { p }, new[] { " " }, Fit));
            Assert.Throws<ArgumentException>(() => DomeStops.Check(new[] { new Pallet("", "A") }, route, Fit));
            Assert.Throws<ArgumentException>(() => DomeStops.Check(new[] { new Pallet("1", null) }, route, Fit));
        }

        [Test]
        public void UnknownAndIncompatibleSkipOperation()
        {
            var unknown = DomeStops.Check(null, null, null);
            var invalid = DomeStops.Check(null, null, (CargoFit.Feature)8);
            var missing = DomeStops.Check(null, null, CargoFit.Feature.None);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Delivery, Is.Null);
            Assert.That(invalid.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(invalid.Delivery, Is.Null);
            Assert.That(missing.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(missing.Delivery, Is.Null);
        }
    }
}
