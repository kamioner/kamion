using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Batch = Game.Gameplay.PickupReady.Batch;
using Status = Game.Gameplay.PickupReady.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B2302Tests
    {
        // WORKING_VALUE: synthetic orders, confirmations and simulation bounds.
        const Feature P = Feature.Pallets;
        static readonly string[] Order = { "A", "B" };
        static readonly Batch[] Rows = { new Batch("B", 90), new Batch("X", 110), new Batch("A", 30) };

        [Test]
        public void UnknownDeclaration()
        {
            var result = PickupReady.Check(null, Order, Rows, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Unknown, (long?)null, (string)null)));
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = PickupReady.Check(Feature.None, Order, Rows, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Incompatible, (long?)null, (string)null)));
        }

        [Test]
        public void IgnoresLaterForeignBatch()
        {
            var result = PickupReady.Check(P, Order, Rows, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Ready, (long?)90, (string)"B")));
        }

        [Test]
        public void MissingRow()
        {
            var result = PickupReady.Check(P, Order, new[] { new Batch("A", 30) }, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Unconfirmed, (long?)null, (string)null)));
        }

        [Test]
        public void MissingConfirmation()
        {
            var result = PickupReady.Check(P, Order, new[] { new Batch("A", 30), new Batch("B", null) }, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Unconfirmed, (long?)null, (string)null)));
        }

        [Test]
        public void OrdinalTie()
        {
            var result = PickupReady.Check(P, Order, new[] { new Batch("B", 0), new Batch("A", 0) }, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Ready, (long?)0, (string)"A")));
        }

        [Test]
        public void ExclusiveEnd()
        {
            var result = PickupReady.Check(P, Order, Rows, 0, 90);
            Assert.That(result, Is.EqualTo((Status.Invalid, (long?)null, (string)null)));
        }

        [Test]
        public void BeforeStart()
        {
            var result = PickupReady.Check(P, Order, Rows, 31, 120);
            Assert.That(result, Is.EqualTo((Status.Invalid, (long?)null, (string)null)));
        }

        [Test]
        public void EmptyRange()
        {
            var result = PickupReady.Check(P, Order, Rows, 30, 30);
            Assert.That(result, Is.EqualTo((Status.Invalid, (long?)null, (string)null)));
        }

        [Test]
        public void DuplicateRow()
        {
            var result = PickupReady.Check(P, Order, new[] { new Batch("A", 30), new Batch("A", 30) }, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Invalid, (long?)null, (string)null)));
        }

        [Test]
        public void DuplicateOrder()
        {
            var result = PickupReady.Check(P, new[] { "A", "A" }, Rows, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Invalid, (long?)null, (string)null)));
        }

        [Test]
        public void MaxBoundary()
        {
            var result = PickupReady.Check(P, Order, new[] { new Batch("A", 30), new Batch("B", long.MaxValue - 1) }, 30, long.MaxValue);
            Assert.That(result, Is.EqualTo((Status.Ready, (long?)long.MaxValue - 1, (string)"B")));
        }

        [Test]
        public void NegativeTime()
        {
            var result = PickupReady.Check(P, Order, new[] { new Batch("A", -1), new Batch("B", 30) }, 0, 120);
            Assert.That(result, Is.EqualTo((Status.Invalid, (long?)null, (string)null)));
        }
    }
}
