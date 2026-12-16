using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1211Tests
    {
        // WORKING_VALUE
        static GateWaypoint Point(string region, string company, string gate)
        {
            var directory = new CompanyDirectory(CompanyDirectory.Schema,
                new[] { new CompanyDirectory.Gate(region, company, gate, company, 0, 0, 0) });
            Assert.IsTrue(GateWaypoint.TryCreate(directory, region, company, gate, out var point));
            return point;
        }

        [Test]
        public void ReturnAfterAnotherCompanyDoesNotContinueVisit()
        {
            var a = Point("R", "X", "a");
            var b = Point("R", "X", "b");
            CollectionAssert.AreEqual(new[] { 1 }, YardGateChange.Indices(
                new[] { a, b, Point("R", "Y", "c"), a }));
            Assert.IsEmpty(YardGateChange.Indices(new[] { a, Point("R", "Y", "a"), b }));
            Assert.IsEmpty(YardGateChange.Indices(new[] { a, null, b }));
        }

        [Test]
        public void RegionBoundaryBreaksPairAndKeysAreCaseSensitive()
        {
            var a = Point("R", "X", "a");
            Assert.IsEmpty(YardGateChange.Indices(new[] { a, Point("S", "X", "b") }));
            CollectionAssert.AreEqual(new[] { 1, 4 }, YardGateChange.Indices(new[]
            {
                a, Point("R", "X", "A"), Point("R", "x", "b"),
                Point("S", "x", "c"), Point("S", "x", "d")
            }));
        }

        [Test]
        public void ReportsBothConsecutiveChangesAndSkipsRepeats()
        {
            var a = Point("R", "X", "a");
            Assert.IsEmpty(YardGateChange.Indices(System.Array.Empty<GateWaypoint>()));
            Assert.IsEmpty(YardGateChange.Indices(new[] { a }));
            CollectionAssert.AreEqual(new[] { 2, 3 }, YardGateChange.Indices(
                new[] { a, Point("R", "X", "a"), Point("R", "X", "b"), a }));
        }
    }
}
