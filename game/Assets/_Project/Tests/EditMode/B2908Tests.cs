using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ExhibitOpening;

namespace Game.Tests.EditMode
{
    public class B2908Tests
    {
        // WORKING_VALUE
        const Feature Pallets = Feature.Pallets;
        static readonly (string, long)[] Sections = { ("a", 50), ("B", 25), ("A", 50) };

        [Test]
        public void Late()
        {
            var result = Calculate(Pallets, 600, 540, 20, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.LatestArrivalMinute, Is.EqualTo(530));
            Assert.That(result.LateMinutes, Is.EqualTo(10));
            Assert.That(result.CriticalSectionId, Is.EqualTo("A"));
        }

        [Test]
        public void Exact()
        {
            var result = Calculate(Pallets, 600, 530, 20, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.LatestArrivalMinute, Is.EqualTo(530));
            Assert.That(result.LateMinutes, Is.EqualTo(0));
            Assert.That(result.CriticalSectionId, Is.EqualTo("A"));
        }

        [Test]
        public void Early()
        {
            var result = Calculate(Pallets, 600, 529, 20, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.LatestArrivalMinute, Is.EqualTo(530));
            Assert.That(result.LateMinutes, Is.EqualTo(0));
            Assert.That(result.CriticalSectionId, Is.EqualTo("A"));
        }

        [Test]
        public void Epoch()
        {
            var result = Calculate(Pallets, 70, long.MaxValue, 20, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.LatestArrivalMinute, Is.EqualTo(0));
            Assert.That(result.LateMinutes, Is.EqualTo(long.MaxValue));
            Assert.That(result.CriticalSectionId, Is.EqualTo("A"));
        }

        [Test]
        public void Impossible()
        {
            var result = Calculate(Pallets, 69, 0, 20, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void OverflowGuard()
        {
            var result = Calculate(Pallets, long.MaxValue, 0, long.MaxValue, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void Missing()
        {
            var result = Calculate(null, -1, 0, 0, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Unknown));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = Calculate(Feature.None, -1, 0, 0, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Incompatible));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void Blank()
        {
            var result = Calculate(Pallets, 600, 0, 0, new[] { (" ", 1L) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void Negative()
        {
            var result = Calculate(Pallets, 600, 0, 0, new[] { ("A", -1L) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void Empty()
        {
            var result = Calculate(Pallets, 600, 0, 0, System.Array.Empty<(string, long)>());
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void Unload()
        {
            var result = Calculate(Pallets, 600, 0, -1, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }

        [Test]
        public void Forecast()
        {
            var result = Calculate(Pallets, 600, -1, 0, Sections);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.LatestArrivalMinute, Is.Null);
            Assert.That(result.LateMinutes, Is.Null);
            Assert.That(result.CriticalSectionId, Is.Null);
        }
    }
}
