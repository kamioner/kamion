using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessBroadcast;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture lengths in mm.
    public class B5206Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        private static Station S(string id, params long[] sections) =>
            new Station { Id = id, SectionsMm = sections };

        private static Cable C(string id, long length) =>
            new Cable { Id = id, LengthMm = length };

        [Test]
        public void BothEndsExactFitAndShortestRemainingAreRepeatable()
        {
            var route = S("B", 300, 500);
            route.StartSlackMm = 50;
            route.EndSlackMm = 150;
            var stations = new[] { S("A", 600), route };
            var cables = new[] { C("long", 1200), C("short", 601), C("exact", 1000) };
            for (int i = 0; i < 2; i++)
            {
                var result = Allocate(P | CargoFit.Feature.Refrigeration, stations, cables);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.IsTrue(result.Result.Feasible);
                var rows = result.Result.Assignments;
                Assert.AreEqual(2, rows.Count);
                Assert.AreEqual("B", rows[0].StationId);
                Assert.AreEqual(1000L, rows[0].RequiredMm);
                Assert.AreEqual("exact", rows[0].CableId);
                Assert.AreEqual("short", rows[1].CableId);
                Assert.AreEqual(601L, rows[1].LengthMm);
            }
            Assert.AreEqual("A", stations[0].Id);
            Assert.AreEqual("short", cables[1].Id);
            CollectionAssert.AreEqual(new long[] { 300, 500 }, route.SectionsMm);
        }

        [Test]
        public void TwoShortCablesCannotBeJoined()
        {
            var plan = Allocate(P, new[] { S("A", 1000), S("B", 600), S("C", 400) },
                new[] { C("x", 400), C("y", 600) }).Result;
            Assert.IsFalse(plan.Feasible);
            Assert.AreEqual(1, plan.MissingCount);
            Assert.IsTrue(plan.Assignments[0].Missing);
            Assert.IsNull(plan.Assignments[0].LengthMm);
            Assert.AreEqual("y", plan.Assignments[1].CableId);
            Assert.AreEqual("x", plan.Assignments[2].CableId);
        }

        [Test]
        public void LongestFirstAndOrdinalTiesWithoutReuse()
        {
            var rows = Allocate(P, new[] { S("a", 9), S("Z", 9), S("A", 8) },
                new[] { C("a", 10), C("Z", 10) }).Result.Assignments;
            Assert.AreEqual("Z", rows[0].StationId);
            Assert.AreEqual("Z", rows[0].CableId);
            Assert.AreEqual("a", rows[1].CableId);
            Assert.IsTrue(rows[2].Missing);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void CargoFirst(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Allocate(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var stations = new[] { S("A", 1) };
            var cables = new[] { C("x", 1) };
            Assert.Throws<ArgumentNullException>(() => Allocate(P, null, cables));
            Assert.Throws<ArgumentNullException>(() => Allocate(P, stations, null));
            Assert.Throws<ArgumentException>(() => Allocate(P, new[] { S(" ", 1) }, cables));
            Assert.Throws<ArgumentException>(() => Allocate(P, stations, new[] { C(null, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(P, new[] { S("A", 1), S("A", 2) }, cables));
            Assert.Throws<ArgumentException>(() => Allocate(P, stations, new[] { C("x", 1), C("x", 2) }));
            Assert.Throws<ArgumentException>(() => Allocate(P, new[] { S("A") }, cables));
            Assert.Throws<ArgumentException>(() => Allocate(P, stations, new[] { C("x", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(P, new[] { S("A", 0) }, cables));
            stations[0].EndSlackMm = -1;
            Assert.Throws<ArgumentException>(() => Allocate(P, stations, cables));
        }

        [Test]
        public void IntegerLimitsAndEmptyInventory()
        {
            var stations = new[] { S("A", long.MaxValue) };
            var empty = Array.Empty<Cable>();
            Assert.AreEqual(1, Allocate(P, stations, empty).Result.MissingCount);
            Assert.IsTrue(Allocate(P, stations, new[] { C("x", long.MaxValue) }).Result.Feasible);
            stations[0].StartSlackMm = 1;
            Assert.Throws<OverflowException>(() => Allocate(P, stations, empty));
            stations[0].EndSlackMm = long.MaxValue;
            Assert.Throws<OverflowException>(() => Allocate(P, stations, empty));
        }
    }
}
