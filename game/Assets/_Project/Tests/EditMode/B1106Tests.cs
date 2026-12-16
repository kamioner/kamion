using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1106Tests
    {
        // WORKING_VALUE: separate catalogs allow the same gate to move between visits.
        static (string Region, string Company, GateWaypoint Point) Stop(string r, string c, string id, int x)
        {
            var directory = new CompanyDirectory(CompanyDirectory.Schema,
                new[] { new CompanyDirectory.Gate(r, c, id, c, x, 0, 0) });
            Assert.IsTrue(GateWaypoint.TryCreate(directory, r, c, id, out var point));
            return (r, c, point);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CountsOnlyTheSelectedGate(bool mixed)
        {
            var first = Stop("r", "c", "A", 0);
            var last = Stop("r", "c", "A", 1);
            var route = mixed
                ? new[] { first, Stop("r", "d", "A", 0), Stop("s", "c", "A", 0), last }
                : new[] { first, Stop("r", "c", "B", 0), last };

            Assert.IsNull(GateVisitOrder.At(route, -1));
            Assert.AreEqual((1, 2), GateVisitOrder.At(route, 0));
            Assert.AreEqual((1, 1), GateVisitOrder.At(route, 1));
            if (mixed) Assert.AreEqual((1, 1), GateVisitOrder.At(route, 2));
            Assert.AreEqual((2, 2), GateVisitOrder.At(route, route.Length - 1));
            Assert.IsNull(GateVisitOrder.At(route, route.Length));
        }

        [Test]
        public void MissingContextGivesNoResult()
        {
            var a = Stop("r", "c", "A", 0);
            Assert.IsNull(GateVisitOrder.At(null, 0));
            Assert.IsNull(GateVisitOrder.At(new[] { a, default }, 0));
            Assert.IsNull(GateVisitOrder.At(new[] { ("r", "", a.Point) }, 0));
        }
    }
}
