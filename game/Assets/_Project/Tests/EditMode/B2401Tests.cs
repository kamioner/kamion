using System;
using Game.Gameplay;
using static Game.Gameplay.RailPair;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2401Tests
    {
        // WORKING_VALUE: fictional distances in meters.
        const CargoFit.Feature p = CargoFit.Feature.Pallets;
        static readonly Terminal[] nodes = {
            new Terminal("A", 1, 200), new Terminal("B", 20, 200),
            new Terminal("C", 200, 1), new Terminal("D", 200, 30)
        };
        static readonly Connection[] links = {
            new Connection("C", "A"), new Connection("B", "D"), new Connection("A", "B")
        };
        static readonly Terminal[] zeros = {
            new Terminal("A", 0, 0), new Terminal("B", 0, 0),
            new Terminal("C", 0, 0), new Terminal("D", 0, 0)
        };
        static readonly Terminal[] wide = {
            new Terminal("A", int.MaxValue, 0), new Terminal("B", 0, int.MaxValue)
        };

        [Test]
        public void Direction()
        {
            var result = Choose(p, nodes, links);
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.Pair.HasValue, Is.True);
            Assert.That(result.Pair.Value.From, Is.EqualTo("B"));
            Assert.That(result.Pair.Value.To, Is.EqualTo("D"));
            Assert.That(result.RoadMeters, Is.EqualTo(50));
        }

        [Test]
        public void Missing()
        {
            var result = Choose(null, nodes, links);
            Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void Empty()
        {
            var result = Choose(CargoFit.Feature.None, nodes, links);
            Assert.That(result.Outcome, Is.EqualTo(Status.Incompatible));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void UnknownFlag()
        {
            var result = Choose((CargoFit.Feature)8, nodes, links);
            Assert.That(result.Outcome, Is.EqualTo(Status.Unknown));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void NoDirect()
        {
            var result = Choose(p, nodes, Array.Empty<Connection>());
            Assert.That(result.Outcome, Is.EqualTo(Status.NoConnection));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void BadEndpoint()
        {
            var result = Choose(p, nodes, new[] { new Connection("B","D"), new Connection("A","X") });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void Self()
        {
            var result = Choose(p, nodes, new[] { new Connection("A","A") });
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void Negative()
        {
            var result = Choose(p, new[] { new Terminal("A",-1,0) }, links);
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void Duplicate()
        {
            var result = Choose(p, new[] { nodes[0], nodes[0] }, links);
            Assert.That(result.Outcome, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Pair.HasValue, Is.False);
            Assert.That(result.RoadMeters, Is.Null);
        }

        [Test]
        public void Tie()
        {
            var result = Choose(p, zeros, new[] { new Connection("B","D"), new Connection("A","D"), new Connection("A","C") });
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.Pair.HasValue, Is.True);
            Assert.That(result.Pair.Value.From, Is.EqualTo("A"));
            Assert.That(result.Pair.Value.To, Is.EqualTo("C"));
            Assert.That(result.RoadMeters, Is.EqualTo(0));
        }

        [Test]
        public void Wide()
        {
            var result = Choose(p, wide, new[] { new Connection("A","B") });
            Assert.That(result.Outcome, Is.EqualTo(Status.Found));
            Assert.That(result.Pair.HasValue, Is.True);
            Assert.That(result.Pair.Value.From, Is.EqualTo("A"));
            Assert.That(result.Pair.Value.To, Is.EqualTo("B"));
            Assert.That(result.RoadMeters, Is.EqualTo(4294967294L));
        }
    }
}
