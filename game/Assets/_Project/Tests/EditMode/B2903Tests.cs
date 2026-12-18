using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ExhibitDoor;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2903Tests
    {
        // WORKING_VALUE
        static (Status Outcome, System.Collections.Generic.IReadOnlyList<(string Id, Orientation Facing)> Matches)
            Evaluate(bool rotate, params (string, int, int)[] doors)
            => Check(Feature.Pallets, 1200, 800, 1500, 50, 50, rotate, doors);

        [Test]
        public void ExactFit()
        {
            var result = Evaluate(true, ("a", 900, 1550), ("A", 1300, 1550), ("B", 899, 1550), ("C", 1300, 1549));
            Assert.That(result.Outcome, Is.EqualTo(Status.Fits));
            Assert.That(result.Matches, Is.EqualTo(new[] { ("A", Orientation.Straight), ("A", Orientation.Rotated90), ("a", Orientation.Rotated90) }));
        }

        [Test]
        public void NoPermission()
        {
            var result = Evaluate(false, ("a", 900, 1550));
            Assert.That(result.Outcome, Is.EqualTo(Status.NoFit));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void StraightOnly()
        {
            var result = Evaluate(false, ("a", 1300, 1550));
            Assert.That(result.Outcome, Is.EqualTo(Status.Fits));
            Assert.That(result.Matches, Is.EqualTo(new[] { ("a", Orientation.Straight) }));
        }

        [Test]
        public void InvalidId()
        {
            var result = Evaluate(true, ("A", 1300, 1550), (" ", 900, 1550));
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void NegativeDoor()
        {
            var result = Evaluate(true, ("A", -1, 1550));
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void Duplicate()
        {
            var result = Evaluate(true, ("A", 900, 1550), ("A", 900, 1550));
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void Empty()
        {
            var result = Evaluate(true);
            Assert.That(result.Outcome, Is.EqualTo(Status.NoFit));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void Missing()
        {
            var result = Check(null, -1, 800, 1500, 50, 50, true, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void Unsupported()
        {
            var result = Check(Feature.None, -1, 800, 1500, 50, 50, true, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void InvalidDimensions()
        {
            var result = Check(Feature.Pallets, -1, 800, 1500, 50, 50, true, null);
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void Wide()
        {
            var result = Check(Feature.Pallets, 1200, 800, 1500, int.MaxValue, 0, true, new[] { ("A", int.MaxValue, int.MaxValue) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoFit));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void High()
        {
            var result = Check(Feature.Pallets, 1200, 800, 1500, 0, int.MaxValue, true, new[] { ("A", int.MaxValue, int.MaxValue) });
            Assert.That(result.Outcome, Is.EqualTo(Status.NoFit));
            Assert.That(result.Matches, Is.Empty);
        }

        [Test]
        public void NegativeClearance()
        {
            var result = Check(Feature.Pallets, 1200, 800, 1500, -1, 0, true, new[] { ("A", int.MaxValue, int.MaxValue) });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Matches, Is.Empty);
        }
    }
}
