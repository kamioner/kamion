using Game.Gameplay;
using static Game.Gameplay.NurseryRelease;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B2804Tests
    {

        [Test]
        public void LatestPerBatch()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "a", "C", "B", "A", "D" },
                new[] { ("a", 9L, true), ("A", 10L, true), ("A", 2L, false), ("B", 8L, false), ("C", 11L, true), ("a", 9L, true), ("A", 11L, false) });
            Assert.That(result.State, Is.EqualTo(Status.Released));
            Assert.That(result.Released, Is.EqualTo(new[] { "A", "a" }));
            Assert.That(result.Blocked, Is.EqualTo(new[] { "B" }));
            Assert.That(result.Uninspected, Is.EqualTo(new[] { "C", "D" }));
        }

        [Test]
        public void RevokedAtDeparture()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "A" },
                new[] { ("A", 10L, false), ("A", 9L, true) });
            Assert.That(result.State, Is.EqualTo(Status.NoSolution));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void ConflictBeforeLatest()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "A" },
                new[] { ("A", 10L, true), ("A", 1L, false), ("A", 1L, true) });
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void ConflictAtDeparture()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "A" },
                new[] { ("A", 10L, false), ("A", 10L, true) });
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void UnknownBatch()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "A" },
                new[] { ("B", 1L, true) });
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void DuplicateId()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "A", "A" },
                System.Array.Empty<(string, long, bool)>());
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void NegativeMinute()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 10, new[] { "A" },
                new[] { ("A", -1L, true) });
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void NoChecks()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, 0, new[] { "A" },
                System.Array.Empty<(string, long, bool)>());
            Assert.That(result.State, Is.EqualTo(Status.NoSolution));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void MaxMinute()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, long.MaxValue, new[] { "A" },
                new[] { ("A", long.MaxValue, true) });
            Assert.That(result.State, Is.EqualTo(Status.Released));
            Assert.That(result.Released, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void Unavailable()
        {
            var result = Evaluate(null, -1, null,
                null);
            Assert.That(result.State, Is.EqualTo(Status.Unknown));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = Evaluate(CargoFit.Feature.None, -1, null,
                null);
            Assert.That(result.State, Is.EqualTo(Status.Incompatible));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }

        [Test]
        public void InvalidCompatible()
        {
            var result = Evaluate(CargoFit.Feature.Pallets, -1, null,
                null);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.Released, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Blocked, Is.EqualTo(System.Array.Empty<string>()));
            Assert.That(result.Uninspected, Is.EqualTo(System.Array.Empty<string>()));
        }
    }
}
