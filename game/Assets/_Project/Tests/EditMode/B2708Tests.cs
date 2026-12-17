using Game.Gameplay;
using static Game.Gameplay.GrainScale;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2708Tests
    {
        // WORKING_VALUE
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly Scale Short = new Scale("A", true, 16499, 40000, 200);
        static readonly Scale Exact = new Scale("B", true, 16500, 40000, 800);
        static readonly Scale Far = new Scale("C", true, 17000, 42000, 900);
        static readonly Scale Closed = new Scale("D", false, 16500, 40000, 100);
        static readonly Scale Weak = new Scale("E", true, 16500, 39999, 300);
        static readonly Scale Lower = new Scale("a", true, 16500, 40000, 800);
        static readonly Scale Max = new Scale("M", true, long.MaxValue, long.MaxValue, long.MaxValue);
        static readonly Scale Here = new Scale("H", true, 1, 1, 0);

        static void Verify((Outcome Status, Scale? Selected) result, Outcome expected,
            string id = null, long? distance = null)
        {
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Selected.HasValue, Is.EqualTo(expected == Outcome.Found));
            Assert.That(result.Selected?.Id, Is.EqualTo(id));
            Assert.That(result.Selected?.RoadDistanceM, Is.EqualTo(distance));
        }

        [Test]
        public void ExactLimits()
        {
            Verify(Choose(Bulk, 16500, 40000, new[] { Short, Exact, Far }),
                Outcome.Found, "B", 800);
        }

        [Test]
        public void ClosedAndOverloaded()
        {
            Verify(Choose(Bulk, 16500, 40000, new[] { Closed, Weak, Far, Exact }),
                Outcome.Found, "B", 800);
        }

        [Test]
        public void OrdinalTie()
        {
            Verify(Choose(Bulk, 16500, 40000, new[] { Lower, Exact }),
                Outcome.Found, "B", 800);
        }

        [Test]
        public void ReverseTie()
        {
            Verify(Choose(Bulk, 16500, 40000, new[] { Exact, Lower }),
                Outcome.Found, "B", 800);
        }

        [Test]
        public void NoEligible()
        {
            Verify(Choose(Bulk, 16500, 40000, new[] { Short, Closed, Weak }),
                Outcome.NoMatch);
        }

        [Test]
        public void Empty()
        {
            Verify(Choose(Bulk, 1, 1, new Scale[0]),
                Outcome.NoMatch);
        }

        [Test]
        public void MissingDeclaration()
        {
            Verify(Choose(null, 0, 0, null),
                Outcome.Unknown);
        }

        [Test]
        public void ExplicitNone()
        {
            Verify(Choose(CargoFit.Feature.None, 0, 0, null),
                Outcome.Incompatible);
        }

        [Test]
        public void UnknownFlag()
        {
            Verify(Choose((CargoFit.Feature)8, 1, 1, new[] { Exact }),
                Outcome.Unknown);
        }

        [Test]
        public void MissingList()
        {
            Verify(Choose(Bulk, 1, 1, null),
                Outcome.InvalidInput);
        }

        [Test]
        public void BadLength()
        {
            Verify(Choose(Bulk, 0, 1, new[] { Exact }),
                Outcome.InvalidInput);
        }

        [Test]
        public void BadMass()
        {
            Verify(Choose(Bulk, 1, -1, new[] { Exact }),
                Outcome.InvalidInput);
        }

        [Test]
        public void BadDistance()
        {
            Verify(Choose(Bulk, 1, 1, new[] { Exact, new Scale("X", true, 1, 1, -1) }),
                Outcome.InvalidInput);
        }

        [Test]
        public void BlankId()
        {
            Verify(Choose(Bulk, 1, 1, new[] { new Scale(" ", true, 1, 1, 0) }),
                Outcome.InvalidInput);
        }

        [Test]
        public void BadDeck()
        {
            Verify(Choose(Bulk, 1, 1, new[] { new Scale("X", true, 0, 1, 0) }),
                Outcome.InvalidInput);
        }

        [Test]
        public void BadCapacity()
        {
            Verify(Choose(Bulk, 1, 1, new[] { new Scale("X", true, 1, 0, 0) }),
                Outcome.InvalidInput);
        }

        [Test]
        public void Maximum()
        {
            Verify(Choose(Bulk, long.MaxValue, long.MaxValue, new[] { Max }),
                Outcome.Found, "M", long.MaxValue);
        }

        [Test]
        public void ZeroDistance()
        {
            Verify(Choose(Bulk | CargoFit.Feature.Pallets, 1, 1, new[] { Max, Here }),
                Outcome.Found, "H", 0);
        }
    }
}
