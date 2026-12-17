using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.RailPocket;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2402Tests
    {
        // WORKING_VALUE
        readonly Trailer trailer = new Trailer("K", 13600, 30000);
        readonly Pocket exact = new Pocket("A", "K", 13600, 30000, true);

        [Test]
        public void Exact()
        {
            var result = RailPocket.Select(trailer, Feature.Pallets, new[] { exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.Matched, "A", 0L)));
        }

        [Test]
        public void Overweight()
        {
            var result = RailPocket.Select(new Trailer("K", 13600, 30001), Feature.Pallets, new[] { exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.NoMatch, null, null)));
        }

        [Test]
        public void Missing()
        {
            var result = RailPocket.Select(trailer, null, new[] { exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.Unknown, null, null)));
        }

        [Test]
        public void Empty()
        {
            var result = RailPocket.Select(trailer, Feature.None, new[] { exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.Incompatible, null, null)));
        }

        [Test]
        public void UnknownFlag()
        {
            var result = RailPocket.Select(trailer, (Feature)9, new[] { exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.Unknown, null, null)));
        }

        [Test]
        public void ZeroMass()
        {
            var result = RailPocket.Select(new Trailer("K", 13600, 0), Feature.Pallets, new[] { exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void Duplicate()
        {
            var result = RailPocket.Select(trailer, Feature.Pallets, new[] { exact, exact });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void EmptyList()
        {
            var result = RailPocket.Select(trailer, Feature.Pallets, System.Array.Empty<Pocket>());
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.NoMatch, null, null)));
        }

        [Test]
        public void MissingList()
        {
            var result = RailPocket.Select(trailer, Feature.Pallets, null);
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void BadPocket()
        {
            var result = RailPocket.Select(trailer, Feature.Pallets, new[] { exact, default(Pocket) });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.InvalidInput, null, null)));
        }

        [Test]
        public void Ordinal()
        {
            var result = RailPocket.Select(trailer, Feature.Pallets | Feature.Refrigeration, new[] {
                new Pocket("0", "K", 13600, 30000, false),
                new Pocket("1", "k", 13600, 30000, true),
                new Pocket("2", "K", 13599, 30000, true),
                new Pocket("3", "K", 14000, 30000, true),
                new Pocket("a", "K", 13700, 30000, true),
                new Pocket("Z", "K", 13700, 30000, true) });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.Matched, "Z", 100L)));
        }

        [Test]
        public void MaxLength()
        {
            var result = RailPocket.Select(new Trailer("K", 1, long.MaxValue), Feature.Pallets, new[] { new Pocket("M", "K", long.MaxValue, long.MaxValue, true) });
            Assert.That(result, Is.EqualTo(((Outcome, string, long?))(Outcome.Matched, "M", long.MaxValue - 1)));
        }
    }
}
