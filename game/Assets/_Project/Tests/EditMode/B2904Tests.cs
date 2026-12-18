using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // B-2904: all fixture data are WORKING_VALUE.
    public class B2904Tests
    {
        [Test]
        public void ExactGroups()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("Z", 6L), ("A", 4L), ("B", 1L), ("C", 1L), ("D", 1L) }, 10, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.Success));
            Assert.That(result.Trips.Count, Is.EqualTo(3));
            Assert.That(result.Trips[0].PalletIds, Is.EqualTo(new[] { "Z", "A" }));
            Assert.That(result.Trips[0].MassKg, Is.EqualTo(10));
            Assert.That(result.Trips[1].PalletIds, Is.EqualTo(new[] { "B", "C" }));
            Assert.That(result.Trips[1].MassKg, Is.EqualTo(2));
            Assert.That(result.Trips[2].PalletIds, Is.EqualTo(new[] { "D" }));
            Assert.That(result.Trips[2].MassKg, Is.EqualTo(1));
        }

        [Test]
        public void MassOnly()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("A", 8L), ("B", 3L), ("C", 7L) }, 10, 3);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.Success));
            Assert.That(result.Trips.Count, Is.EqualTo(2));
            Assert.That(result.Trips[0].PalletIds, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Trips[0].MassKg, Is.EqualTo(8));
            Assert.That(result.Trips[1].PalletIds, Is.EqualTo(new[] { "B", "C" }));
            Assert.That(result.Trips[1].MassKg, Is.EqualTo(10));
        }

        [Test]
        public void Overflow()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("A", long.MaxValue), ("B", 1L) }, long.MaxValue, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.Success));
            Assert.That(result.Trips.Count, Is.EqualTo(2));
            Assert.That(result.Trips[0].PalletIds, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Trips[0].MassKg, Is.EqualTo(long.MaxValue));
            Assert.That(result.Trips[1].PalletIds, Is.EqualTo(new[] { "B" }));
            Assert.That(result.Trips[1].MassKg, Is.EqualTo(1));
        }

        [Test]
        public void Overweight()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("A", 5L), ("B", 6L), ("C", 11L) }, 10, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.NoSolution));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void BlankId()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { (" ", 1L) }, 10, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.InvalidInput));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeMass()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("A", -1L) }, 10, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.InvalidInput));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void NullQueue()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, null, 10, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.InvalidInput));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void ZeroSlots()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("A", 1L) }, 10, 0);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.InvalidInput));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeLimit()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, new[] { ("A", 1L) }, -1, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.InvalidInput));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void EmptyQueue()
        {
            var result = ExhibitLift.Plan(Feature.Pallets, System.Array.Empty<(string, long)>(), 10, 2);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.Success));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = ExhibitLift.Plan(null, null, 0, 0);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.Unknown));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }

        [Test]
        public void NoFeatures()
        {
            var result = ExhibitLift.Plan(Feature.None, null, 0, 0);
            Assert.That(result.Status, Is.EqualTo(ExhibitLift.Status.Incompatible));
            Assert.That(result.Trips.Count, Is.EqualTo(0));
        }
    }
}
