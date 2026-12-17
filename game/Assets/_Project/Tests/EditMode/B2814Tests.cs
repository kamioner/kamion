using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.NurseryRedirect;
using Feature = Game.Gameplay.CargoFit.Feature;

// WORKING_VALUE: synthetic offers and refusals.
namespace Game.Tests.EditMode
{
    public class B2814Tests
    {
        static readonly Offer Short = new Offer("S", "sosna", 3, 59, 60, 10);
        static readonly Offer Closed = new Offer("C", "sosna", 4, 60, 60, 20);
        static readonly Offer Other = new Offer("O", "buk", 4, 59, 60, 30);
        static readonly Offer Far = new Offer("A", "sosna", 5, 59, 60, 500);
        static readonly Offer Exact = new Offer("B", "sosna", 4, 59, 60, 320);

        [Test]
        public void MissingDeclaration()
        {
            var result = Select(null, "sosna", 0, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Unknown));
            Assert.That(result.PointId, Is.Null);
            Assert.That(result.ExtraMeters, Is.Null);
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = Select(Feature.None, "sosna", 0, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Incompatible));
            Assert.That(result.PointId, Is.Null);
            Assert.That(result.ExtraMeters, Is.Null);
        }

        [Test]
        public void NearestEligible()
        {
            var result = Select(Feature.Pallets, "sosna", 4, new[] { Short, Closed, Other, Far, Exact });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.PointId, Is.EqualTo("B"));
            Assert.That(result.ExtraMeters, Is.EqualTo(320));
        }

        [Test]
        public void NoEligible()
        {
            var result = Select(Feature.Pallets, "sosna", 4, new[] { Short, Closed, Other });
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.PointId, Is.Null);
            Assert.That(result.ExtraMeters, Is.Null);
        }

        [Test]
        public void OrdinalTie()
        {
            var result = Select(Feature.Pallets, "sosna", 4, new[] { new Offer("a", "sosna", 4, 59, 60, 320), Exact });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.PointId, Is.EqualTo("B"));
            Assert.That(result.ExtraMeters, Is.EqualTo(320));
        }

        [Test]
        public void InvalidCount()
        {
            var result = Select(Feature.Pallets, "sosna", 0, new[] { Exact });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.PointId, Is.Null);
            Assert.That(result.ExtraMeters, Is.Null);
        }

        [Test]
        public void InvalidAfterWinner()
        {
            var result = Select(Feature.Pallets, "sosna", 4, new[] { Exact, new Offer("X", "sosna", 4, 59, 60, -1) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.PointId, Is.Null);
            Assert.That(result.ExtraMeters, Is.Null);
        }

        [Test]
        public void EmptyOffers()
        {
            var result = Select(Feature.Pallets, "sosna", 4, new Offer[0]);
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.PointId, Is.Null);
            Assert.That(result.ExtraMeters, Is.Null);
        }

        [Test]
        public void MaximumValues()
        {
            var result = Select(Feature.Pallets, "sosna", long.MaxValue, new[] { new Offer("M", "sosna", long.MaxValue, long.MaxValue - 1, long.MaxValue, long.MaxValue) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.PointId, Is.EqualTo("M"));
            Assert.That(result.ExtraMeters, Is.EqualTo(long.MaxValue));
        }
    }
}
