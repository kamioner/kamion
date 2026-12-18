using System;
using Game.Gameplay;
using NUnit.Framework;
using Edges = Game.Gameplay.GlassArtEdges;
using Pane = Game.Gameplay.GlassArtEdges.Pane;
using Side = Game.Gameplay.GlassArtEdges.Side;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic grids, pane identifiers and pattern codes.
    public class B5511Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Pane Solid(string id, int row, int column, string code = "x") =>
            new Pane(id, row, column, code, code, code, code);

        static void Expect(Edges.Edge edge, string id, Side side, string neighbor = null)
        {
            Assert.AreEqual(id, edge.PaneId);
            Assert.AreEqual(side, edge.Side);
            Assert.AreEqual(neighbor, edge.NeighborId);
        }

        [Test]
        public void MatchingInteriorIgnoresOuterFrame()
        {
            var panes = new[] {
                new Pane("A", 0, 0, "1", "ab", "ac", "2"),
                new Pane("B", 0, 1, "3", "4", "bd", "ab"),
                new Pane("C", 1, 0, "ac", "cd", "5", "6"),
                new Pane("D", 1, 1, "bd", "7", "8", "cd")
            };
            var check = Edges.Check(Pallets | CargoFit.Feature.Refrigeration, 2, 2, panes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual(0L, check.Result.EmptyCells);
            Assert.IsEmpty(check.Result.Mismatches);
            Assert.IsEmpty(check.Result.UncheckedEdges);
        }

        [Test]
        public void BothAxesOnceInOrdinalOrderWithoutMutatingInput()
        {
            var panes = new[] { Solid("a", 0, 0), Solid("Z", 0, 1, "X"),
                Solid("b", 1, 0, "X"), Solid("c", 1, 1) };
            var copy = (Pane[])panes.Clone();
            var first = Edges.Check(Pallets, 2, 2, panes).Result;
            CollectionAssert.AreEqual(copy, panes);
            Array.Reverse(copy);
            var second = Edges.Check(Pallets, 2, 2, copy).Result;
            CollectionAssert.AreEqual(first.Mismatches, second.Mismatches);
            Assert.AreEqual(4, first.Mismatches.Count);
            Expect(first.Mismatches[0], "Z", Side.Bottom, "c");
            Expect(first.Mismatches[1], "a", Side.Right, "Z");
            Expect(first.Mismatches[2], "a", Side.Bottom, "b");
            Expect(first.Mismatches[3], "b", Side.Right, "c");
            Assert.IsEmpty(first.UncheckedEdges);
        }

        [Test]
        public void DiagonalPanesDoNotMeet()
        {
            var result = Edges.Check(Pallets, 2, 2, new[] { Solid("A", 0, 0), Solid("B", 1, 1, "y") }).Result;
            Assert.IsEmpty(result.Mismatches);
            Assert.AreEqual(2L, result.EmptyCells);
            var gaps = result.UncheckedEdges;
            Assert.AreEqual(4, gaps.Count);
            Expect(gaps[0], "A", Side.Right);
            Expect(gaps[1], "A", Side.Bottom);
            Expect(gaps[2], "B", Side.Top);
            Expect(gaps[3], "B", Side.Left);
        }

        [Test]
        public void SparseGridSkipsEmptyPairsWithoutOverflow()
        {
            int n = int.MaxValue;
            var result = Edges.Check(Pallets, n, n, new[] { Solid("A", n - 1, n - 1) }).Result;
            Assert.AreEqual((long)n * n - 1, result.EmptyCells);
            Assert.IsEmpty(result.Mismatches);
            Assert.AreEqual(2, result.UncheckedEdges.Count);
            Expect(result.UncheckedEdges[0], "A", Side.Top);
            Expect(result.UncheckedEdges[1], "A", Side.Left);
        }

        [Test]
        public void EmptyGridHasNoEdges()
        {
            var result = Edges.Check(Pallets, 2, 3, Array.Empty<Pane>()).Result;
            Assert.AreEqual(6L, result.EmptyCells);
            Assert.IsEmpty(result.UncheckedEdges);
            Assert.IsEmpty(result.Mismatches);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Edges.Check(null, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var denied = Edges.Check(CargoFit.Feature.None, 1, 1, Array.Empty<Pane>());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Status);
            Assert.IsNull(denied.Result);
        }

        [Test]
        public void InvalidDataHasNoPartialReport()
        {
            void Invalid(int rows, int columns, params Pane[] panes)
            {
                var check = Edges.Check(Pallets, rows, columns, panes);
                Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
                Assert.IsNull(check.Result);
            }
            var a = Solid("A", 0, 0);
            Invalid(0, 1);
            Invalid(1, -1);
            Invalid(1, 1, null);
            Invalid(1, 1, Solid(" ", 0, 0));
            Invalid(1, 1, new Pane("A", 0, 0, "x", null, "x", "x"));
            Invalid(1, 2, a, Solid("A", 0, 1));
            Invalid(1, 2, a, Solid("B", 0, 0));
            Invalid(1, 2, a, Solid("B", 1, 0));
            Invalid(1, 2, a, Solid("B", 0, -1));
        }
    }
}
