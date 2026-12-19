using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapSeams;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic profiles and tolerances in mm.
    public class B8803Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Tile Flat(string id, int height = 0)
        {
            var edge = new[] { height };
            return new Tile(id, edge, edge, edge, edge);
        }

        [Test]
        public void ReversesBothAxesWithoutChangingInput()
        {
            var a = new[] { 1, 4, 9 };
            var b = new[] { 9, 4, 1 };
            var grid = new[,] {
                { new Tile("A", a, a, a, a), new Tile("B", a, a, a, b) },
                { new Tile("C", b, a, a, a), new Tile("D", b, a, a, b) }
            };
            var result = Check(Pallets, grid, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.Fits, result.Status);
            Assert.AreEqual(0, result.Pairs.Count);
            Assert.AreEqual(new[] { 1, 4, 9 }, a);
            Assert.AreEqual(new[] { 9, 4, 1 }, b);
        }

        [Test]
        public void IncludesToleranceBoundary()
        {
            var grid = new[,] { { Flat("a"), Flat("A", 3) } };
            Assert.AreEqual(Outcome.Fits, Check(Pallets, grid, 3).Status);
            Assert.AreEqual(Outcome.Infeasible, Check(Pallets, grid, 2).Status);
            Assert.AreEqual(Outcome.Fits, Check(Pallets, new[,] { { Flat("A") } }, 0).Status);
        }

        [Test]
        public void ReportsEveryPairOnceInOrdinalOrder()
        {
            var edge = new[] { 1, 9 };
            var grid = new[,] {
                { new Tile("z", edge, edge, edge, edge), Flat("B") },
                { Flat("a"), Flat("D", 1) }
            };
            for (int run = 0; run < 2; run++)
            {
                var result = Check(Pallets, grid, 0);
                Assert.AreEqual(Outcome.Infeasible, result.Status);
                Assert.AreEqual(4, result.Pairs.Count);
                var pairs = result.Pairs;
                Assert.AreEqual(("B", "D", Reason.Height), Describe(pairs[0]));
                Assert.AreEqual(("a", "D", Reason.Height), Describe(pairs[1]));
                Assert.AreEqual(("z", "B", Reason.SampleCount), Describe(pairs[2]));
                Assert.AreEqual(("z", "a", Reason.SampleCount), Describe(pairs[3]));
            }
        }

        private static (string, string, Reason) Describe(Mismatch pair) =>
            (pair.FirstId, pair.SecondId, pair.Cause);

        [Test]
        public void IdenticalAsymmetricProfilesFailOnlyOnce()
        {
            var a = new[] { 1, 4, 9 };
            var grid = new[,] { { new Tile("A", a, a, a, a), new Tile("B", a, a, a, a) } };
            var result = Check(Pallets, grid, 0);
            Assert.AreEqual(1, result.Pairs.Count);
            Assert.AreEqual(Reason.Height, result.Pairs[0].Cause);
        }

        [Test]
        public void WidensBeforeSubtracting()
        {
            var grid = new[,] { { Flat("A", int.MinValue), Flat("B", int.MaxValue) } };
            Assert.AreEqual(Outcome.Infeasible, Check(Pallets, grid, int.MaxValue).Status);
        }

        [Test]
        public void CargoTakesPrecedenceOverInvalidGrid()
        {
            var unknown = Check(null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Cargo);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            Assert.AreEqual(0, unknown.Pairs.Count);
            var incompatible = Check(CargoFit.Feature.None, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Cargo);
            Assert.AreEqual(Outcome.Skipped, incompatible.Status);
            Assert.AreEqual(0, incompatible.Pairs.Count);
        }

        [Test]
        public void RejectsInvalidDataBeforeReportingPairs()
        {
            var a = Flat("A");
            var edge = new[] { 0 };
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new Tile[0, 1], 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[,] { { a } }, -1).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[,] { { a, Flat("A") } }, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[,] { { Flat(" ") } }, 0).Status);
            var missing = new Tile("B", null, edge, edge, edge);
            var empty = new Tile("B", edge, edge, edge, new int[0]);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[,] { { missing } }, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[,] { { empty } }, 0).Status);
            var hole = Check(Pallets, new[,] { { a, Flat("B", 2), null } }, 0);
            Assert.AreEqual(Outcome.InvalidData, hole.Status);
            Assert.AreEqual(0, hole.Pairs.Count);
        }
    }
}
