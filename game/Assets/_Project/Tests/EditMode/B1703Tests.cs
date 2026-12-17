using NUnit.Framework;
using static Game.Gameplay.ChillCompartmentMatch;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public sealed class B1703Tests
    {
        private const Feature Cold = Feature.Refrigeration;
        private static readonly Compartment A = new Compartment(20, 5);
        private static readonly Compartment B = new Compartment(60, 5);
        private static readonly Lot Flexible = new Lot(5, 20, 60);
        private static readonly Lot OnlyA = new Lot(5, 20, 20);

        private static void Check(Result result, Status expected, long nodes, params Chamber[] assignment)
        {
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.NodesVisited, Is.EqualTo(nodes));
            Assert.That(result.Assignment, Is.EqualTo(assignment));
        }

        [Test]
        public void DeclarationGatesSearch()
        {
            var lots = new[] { Flexible, OnlyA };
            Check(Match(null, A, B, lots, 4), Status.Unknown, 0);
            Check(Match(Feature.None, A, B, lots, 4), Status.Incompatible, 0);
            Check(Match((Feature)8, A, B, null, -1), Status.Unknown, 0);
        }

        [Test]
        public void BacktracksAtExactBudgetWithoutReordering()
        {
            var lots = new[] { Flexible, OnlyA };
            Check(Match(Cold, A, B, lots, 0), Status.LimitReached, 0);
            Check(Match(Cold, A, B, lots, 3), Status.LimitReached, 3);
            Check(Match(Cold, A, B, lots, 4), Status.Matched, 4, Chamber.B, Chamber.A);
            Assert.That(lots, Is.EqualTo(new[] { Flexible, OnlyA }));
        }

        [Test]
        public void ExhaustionAtBudgetProvesFailure()
        {
            Check(Match(Cold, A, B, new[] { OnlyA, OnlyA }, 2), Status.NoSolution, 2);
            Check(Match(Cold, A, B, new[] { new Lot(6, 20, 60) }, 4), Status.NoSolution, 1);
        }

        [Test]
        public void RejectsInvalidInputBeforeSearch()
        {
            Check(Match(Cold, A, B, null, 4), Status.InvalidInput, 0);
            Check(Match(Cold, A, B, new[] { Flexible }, -1), Status.InvalidInput, 0);
            Check(Match(Cold, new Compartment(20, -1), B, new[] { Flexible }, 4), Status.InvalidInput, 0);
            Check(Match(Cold, A, B, new[] { new Lot(0, 20, 20) }, 4), Status.InvalidInput, 0);
            Check(Match(Cold, A, B, new[] { new Lot(1, 21, 20) }, 4), Status.InvalidInput, 0);
        }

        [Test]
        public void PrefersAAndNeverAddsCapacitiesInInt()
        {
            var huge = new Compartment(0, int.MaxValue);
            var max = new Lot(int.MaxValue, int.MinValue, int.MaxValue);
            Check(Match(Cold, huge, huge, new[] { max, max }, long.MaxValue),
                Status.Matched, 3, Chamber.A, Chamber.B);
            Check(Match(Cold, huge, huge, new[] { max, max, max }, 5), Status.NoSolution, 5);
        }
    }
}
