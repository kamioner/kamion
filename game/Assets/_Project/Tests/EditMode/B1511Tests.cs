using Game.Gameplay;
using NUnit.Framework;
using Result = Game.Gameplay.GateArrivalCheck.Result;

namespace Game.Tests.EditMode
{
    public sealed class B1511Tests
    {
        // WORKING_VALUE: synthetic keys and coordinates.
        static GateWaypoint Point(string region, string company, string gate, int east = 0)
        {
            var directory = new CompanyDirectory(CompanyDirectory.Schema, new[]
            {
                new CompanyDirectory.Gate(region, company, gate, null, east, 0, 0)
            });
            Assert.IsTrue(GateWaypoint.TryCreate(directory, region, company, gate, out var point));
            return point;
        }

        [TestCase("R", "C", "G", 0, Result.Match)]
        [TestCase("R", "C", "G", 9, Result.Match)]
        [TestCase("r", "c", "g", 0, Result.WrongRegion)]
        [TestCase("R", "c", "G", 0, Result.WrongCompany)]
        [TestCase("R", "c", "g", 0, Result.WrongCompany)]
        [TestCase("R", "C", "g", 0, Result.WrongGate)]
        public void FirstDifferentKeyWinsRegardlessOfPosition(
            string region, string company, string gate, int east, Result expected)
        {
            var planned = Point("R", "C", "G");
            var reported = Point(region, company, gate, east);
            Assert.AreEqual(expected, GateArrivalCheck.Compare(planned, reported));
        }

        [Test]
        public void MissingOrUnresolvedWaypointIsUnknown()
        {
            var point = Point("R", "C", "G");
            Assert.AreEqual(Result.Unknown, GateArrivalCheck.Compare(point, null));
            Assert.AreEqual(Result.Unknown, GateArrivalCheck.Compare(null, point));
            Assert.AreEqual(Result.Unknown, GateArrivalCheck.Compare(null, null));

            var directory = new CompanyDirectory(CompanyDirectory.Schema, new[]
            {
                new CompanyDirectory.Gate("R", "C", "G", null, 0, 0, 0)
            });
            Assert.IsFalse(GateWaypoint.TryCreate(directory, "R", "C", " G", out var unresolved));
            Assert.AreEqual(Result.Unknown, GateArrivalCheck.Compare(point, unresolved));
        }
    }
}
