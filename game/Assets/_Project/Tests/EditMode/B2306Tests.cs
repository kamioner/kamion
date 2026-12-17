using Game.Gameplay;
using static Game.Gameplay.PickupLegMass;
using Feature = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2306Tests
    {
        [Test]
        public void LowerLimit()
        {
            Leg[] legs = new[] { new Leg("C", 30, 500, 9000), new Leg("B", 20, 0, 11500), new Leg("A", 10, 2000, 12000) };
            var result = PickupLegMass.Check(Feature.Pallets, 10000, legs);
            Assert.That(result.State, Is.EqualTo(Status.Exceeded));
            Assert.That(result.LegId, Is.EqualTo("B"));
            Assert.That(result.ExcessKg, Is.EqualTo(500L));
            Assert.That(legs[0].Id, Is.EqualTo("C"));
        }

        [Test]
        public void Exact()
        {
            Leg[] legs = new[] { new Leg("A", 10, 2000, 12000), new Leg("B", 20, 300, 12300) };
            var result = PickupLegMass.Check(Feature.Pallets, 10000, legs);
            Assert.That(result.State, Is.EqualTo(Status.WithinLimit));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.EqualTo(0L));
        }

        [Test]
        public void Ordinal()
        {
            Leg[] legs = new[] { new Leg("a", 0, 2, 0), new Leg("Z", 0, 1, 0) };
            var result = PickupLegMass.Check(Feature.Pallets, 0, legs);
            Assert.That(result.State, Is.EqualTo(Status.Exceeded));
            Assert.That(result.LegId, Is.EqualTo("Z"));
            Assert.That(result.ExcessKg, Is.EqualTo(1L));
        }

        [Test]
        public void Zero()
        {
            Leg[] legs = new[] { new Leg("A", 0, 0, 0) };
            var result = PickupLegMass.Check(Feature.Pallets, 0, legs);
            Assert.That(result.State, Is.EqualTo(Status.WithinLimit));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.EqualTo(0L));
        }

        [Test]
        public void Unknown()
        {
            Leg[] legs = null;
            var result = PickupLegMass.Check(null, null, legs);
            Assert.That(result.State, Is.EqualTo(Status.Unknown));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void None()
        {
            Leg[] legs = null;
            var result = PickupLegMass.Check(Feature.None, null, legs);
            Assert.That(result.State, Is.EqualTo(Status.Incompatible));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void Overflow()
        {
            Leg[] legs = new[] { new Leg("A", 0, 1, 0) };
            var result = PickupLegMass.Check(Feature.Pallets, long.MaxValue, legs);
            Assert.That(result.State, Is.EqualTo(Status.Overflow));
            Assert.That(result.LegId, Is.EqualTo("A"));
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void Missing()
        {
            Leg[] legs = new[] { new Leg("A", 0, null, 0) };
            var result = PickupLegMass.Check(Feature.Pallets, 1, legs);
            Assert.That(result.State, Is.EqualTo(Status.MissingData));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void MissingLimit()
        {
            Leg[] legs = new[] { new Leg("A", 0, 0, null) };
            var result = PickupLegMass.Check(Feature.Pallets, 1, legs);
            Assert.That(result.State, Is.EqualTo(Status.MissingData));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void Negative()
        {
            Leg[] legs = new[] { new Leg("A", 0, -1, 0) };
            var result = PickupLegMass.Check(Feature.Pallets, 1, legs);
            Assert.That(result.State, Is.EqualTo(Status.Invalid));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void BadTime()
        {
            Leg[] legs = new[] { new Leg("A", -1, 0, 0) };
            var result = PickupLegMass.Check(Feature.Pallets, 1, legs);
            Assert.That(result.State, Is.EqualTo(Status.Invalid));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }

        [Test]
        public void Duplicate()
        {
            Leg[] legs = new[] { new Leg("A", 0, 0, 1), new Leg("A", 1, 0, 1) };
            var result = PickupLegMass.Check(Feature.Pallets, 1, legs);
            Assert.That(result.State, Is.EqualTo(Status.Invalid));
            Assert.That(result.LegId, Is.Null);
            Assert.That(result.ExcessKg, Is.Null);
        }
    }
}
