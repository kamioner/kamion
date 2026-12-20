using System;
using Game.Gameplay;
using NUnit.Framework;
using Order = Game.Gameplay.PuppetProgramLotOrder;
using Entry = Game.Gameplay.PuppetProgramLotOrder.Entry;

namespace Game.Tests.EditMode
{
    // Fikcyjny scenariusz WORKING_VALUE.
    public class B11004Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Entry Row(string id, int copies, string title = "Las", string language = "pl")
            => new Entry(id, title, language, copies);

        [Test]
        public void UsesSmallestRemainingMatchingLotInRequestOrder()
        {
            var lots = new[] { Row("B", 8), Row("A", 8), Row("C", 6),
                Row("D", 5, "Most"), Row("E", 5, "Las", "en") };
            var queue = new[] { Row("Z", 7), Row("Y", 1), Row("X", 5), Row("W", 8),
                Row("V", 2), Row("U", 1, "Sad") };
            var result = Order.Allocate(Pallets, lots, queue);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Outcome.Issued, Is.EqualTo(new[] { ("Z", "A"), ("Y", "A"), ("X", "C"), ("W", "B") }));
            Assert.That(result.Outcome.Unfulfilled, Is.EqualTo(new[] { "V", "U" }));
        }

        [Test]
        public void FailedRequestConsumesNothingEvenWhenCombinedStockWouldSuffice()
        {
            var result = Order.Allocate(Pallets, new[] { Row("A", 4), Row("B", 3) },
                new[] { Row("Z", 5), Row("A", 4), Row("B", 3) }).Outcome;
            Assert.That(result.Unfulfilled, Is.EqualTo(new[] { "Z" }));
            Assert.That(result.Issued, Is.EqualTo(new[] { ("A", "A"), ("B", "B") }));
        }

        [Test]
        public void RejectsInvalidRowsAndDuplicateIdentifiers()
        {
            var valid = new[] { Row("A", 1) };
            var duplicate = new[] { valid[0], valid[0] };
            Assert.Throws<ArgumentNullException>(() => Order.Allocate(Pallets, null, valid));
            Assert.Throws<ArgumentNullException>(() => Order.Allocate(Pallets, valid, null));
            Assert.Throws<ArgumentException>(() => Order.Allocate(Pallets, duplicate, valid));
            Assert.Throws<ArgumentException>(() => Order.Allocate(Pallets, valid, duplicate));
            Assert.Throws<ArgumentException>(() => Order.Allocate(Pallets, new[] { Row(" ", 1) }, valid));
            Assert.Throws<ArgumentException>(() => Order.Allocate(Pallets, valid, new[] { Row("S", 1, null) }));
            Assert.Throws<ArgumentException>(() => Order.Allocate(Pallets, new[] { Row("A", 1, "Las", "") }, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Order.Allocate(Pallets, valid, new[] { Row("S", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Order.Allocate(Pallets, new[] { Row("A", -1) }, valid));
        }

        [Test]
        public void UnknownDeclarationStopsBeforeValidation()
        {
            var result = Order.Allocate(null, null, null);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(result.Outcome, Is.Null);
        }

        [Test]
        public void IncompatibleDeclarationStopsBeforeValidation()
        {
            var result = Order.Allocate(CargoFit.Feature.None, null, null);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(result.Outcome, Is.Null);
        }

        [Test]
        public void RepeatsWithoutMutatingOrSummingLargeStocks()
        {
            var lots = new[] { Row("a", int.MaxValue), Row("Z", int.MaxValue) };
            var queue = new[] { Row("S", int.MaxValue) };
            var first = Order.Allocate(Pallets, lots, queue).Outcome;
            var second = Order.Allocate(Pallets, lots, queue).Outcome;
            Assert.That(first.Issued, Is.EqualTo(new[] { ("S", "Z") }));
            Assert.That(second.Issued, Is.EqualTo(first.Issued));
            Assert.That(second.Unfulfilled, Is.Empty);
            Assert.That(lots, Is.EqualTo(new[] { Row("a", int.MaxValue), Row("Z", int.MaxValue) }));
            Assert.That(queue, Is.EqualTo(new[] { Row("S", int.MaxValue) }));
        }
    }
}
