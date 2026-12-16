using Game.Core.Navigation;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1019Tests
    {
        // WORKING_VALUE: synthetic directed edges and manoeuvre indices.
        static RoutePath Plan(params int[] edges)
        {
            var plan = new RoutePath(edges.Length, edges.Length);
            foreach (int edge in edges)
                plan.AddManeuver(plan.ManCount, Maneuver.Right, 0, 0, 0, edge);
            return plan;
        }

        [Test]
        public void PlanAHasPriorityAndLastOccurrenceInBWins()
        {
            var match = SharedExit.FindLast(
                Plan(2, 6, 2, 8), new[] { (3, 10), (0, 4), (2, 4), (1, 12) },
                Plan(8, 2, 8, 6), new[] { (2, 10), (3, 12), (0, 10) });
            Assert.That(match, Is.EqualTo((8, 10, 3, 2)));
        }

        [TestCase(2, 6)]
        [TestCase(6, 8)]
        [TestCase(5, 3)]
        [TestCase(3, 4)]
        [TestCase(2, 5)]
        public void BothDirectedEdgesMustMatch(int incoming, int outgoing)
        {
            Assert.That(SharedExit.FindLast(Plan(2), new[] { (0, 4) },
                Plan(incoming), new[] { (0, outgoing) }), Is.Null);
        }

        [Test]
        public void MissingIncomingEdgesDoNotHideValidZero()
        {
            var exits = new[] { (1, 6), (0, 4) };
            Assert.That(SharedExit.FindLast(Plan(0, -2), exits, Plan(0, -2), exits),
                Is.EqualTo((0, 4, 0, 0)));
        }

        [Test]
        public void UnusedCapacityAndNegativeIndicesAreIgnored()
        {
            Assert.That(SharedExit.FindLast(Plan(2), new[] { (1, 4), (-1, 4) },
                Plan(0), new[] { (0, 4) }), Is.Null);
        }

        [Test]
        public void NoSelectedExitMeansNoMatch()
        {
            Assert.That(SharedExit.FindLast(Plan(2), default, Plan(2), new[] { (0, 4) }), Is.Null);
        }

        [Test]
        public void RepeatedExitInAUsesLastManoeuvre()
        {
            Assert.That(SharedExit.FindLast(Plan(2, 2), new[] { (1, 4), (0, 4) },
                Plan(2), new[] { (0, 4) }), Is.EqualTo((2, 4, 1, 0)));
        }
    }
}
