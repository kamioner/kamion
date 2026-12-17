using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Trailer = Game.Gameplay.RailUnload.Trailer;
using Status = Game.Gameplay.RailUnload.Status;

namespace Game.Tests.EditMode
{
    public class B2410Tests
    {
        // WORKING_VALUE: fictional manifest and simulation minutes for all cases.
        private static readonly Trailer[] Train =
        {
            new Trailer("a", 2, 9),
            new Trailer("Z", 1, 5),
            new Trailer("A", 2, 7)
        };

        [Test]
        public void First()
        {
            var result = RailUnload.Calculate(100, 10, Train, "Z", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.Ready));
            Assert.That(result.ReadyMinute, Is.EqualTo(115));
        }

        [Test]
        public void Tie()
        {
            var result = RailUnload.Calculate(100, 10, Train, "A", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.Ready));
            Assert.That(result.ReadyMinute, Is.EqualTo(122));
        }

        [Test]
        public void Last()
        {
            var result = RailUnload.Calculate(100, 10, Train, "a", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.Ready));
            Assert.That(result.ReadyMinute, Is.EqualTo(131));
        }

        [Test]
        public void Missing()
        {
            var result = RailUnload.Calculate(100, 10, Train, "X", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.NotInTrain));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void Undeclared()
        {
            var result = RailUnload.Calculate(100, 10, Train, "Z", null);
            Assert.That(result.Status, Is.EqualTo(Status.Unknown));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = RailUnload.Calculate(100, 10, Train, "Z", Feature.None);
            Assert.That(result.Status, Is.EqualTo(Status.Incompatible));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void UnknownBits()
        {
            var result = RailUnload.Calculate(100, 10, Train, "Z", (Feature)8);
            Assert.That(result.Status, Is.EqualTo(Status.Unknown));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void Duplicate()
        {
            var result = RailUnload.Calculate(100, 10, new[] { Train[0], Train[0] }, "Z", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void BadDuration()
        {
            var result = RailUnload.Calculate(100, 10, new[] { new Trailer("Z", 0, 0) }, "Z", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void NegativePreparation()
        {
            var result = RailUnload.Calculate(100, -1, Train, "Z", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void PreparationOverflow()
        {
            var result = RailUnload.Calculate(long.MaxValue, 1, Train, "Z", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void UnloadOverflow()
        {
            var result = RailUnload.Calculate(long.MaxValue - 5, 0, Train, "A", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.ReadyMinute, Is.Null);
        }

        [Test]
        public void ExactLimit()
        {
            var result = RailUnload.Calculate(long.MaxValue - 5, 0, Train, "Z", Feature.Pallets);
            Assert.That(result.Status, Is.EqualTo(Status.Ready));
            Assert.That(result.ReadyMinute, Is.EqualTo(long.MaxValue));
        }
    }
}
