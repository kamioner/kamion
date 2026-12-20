using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VolleyballScoreFlip;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data, digit heights in mm.
    public class B9806Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PicksSmallestFreeBoardThenOrdinalId()
        {
            var halls = new[] { new Hall("H2", 150), new Hall("H1", 100) };
            var boards = new[] { new Board("A", 200, true), new Board("a", 110, true),
                new Board("Z", 110, true), new Board("B", 100, false), new Board("C", 99, true) };
            var r = Assign(Pallets, halls, boards);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Verdict);
            Assert.AreEqual(Outcome.Assigned, r.Status);
            CollectionAssert.AreEqual(new[] { ("H1", "Z"), ("H2", "A") }, r.Result.Assignments);
            Assert.AreEqual(0, r.Result.Unassigned.Count);
        }

        [Test]
        public void OneExactBoardForTwoHalls()
        {
            var r = Assign(Pallets, new[] { new Hall("a", 120), new Hall("Z", 120) },
                new[] { new Board("T", 120, true) });
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            CollectionAssert.AreEqual(new[] { ("Z", "T") }, r.Result.Assignments);
            CollectionAssert.AreEqual(new[] { "a" }, r.Result.Unassigned);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.AreEqual(Outcome.Blocked, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidDataEvenForBusyBoards()
        {
            void Invalid(Hall[] halls, Board[] boards)
            {
                var r = Assign(Pallets, halls, boards);
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.IsNull(r.Result);
            }

            var h = new[] { new Hall("H", 1) };
            var b = new[] { new Board("T", 1, true) };
            Invalid(null, b);
            Invalid(h, null);
            Invalid(new[] { h[0], h[0] }, b);
            Invalid(h, new[] { b[0], new Board("T", 2, false) });
            Invalid(new[] { new Hall(" ", 1) }, b);
            Invalid(h, new[] { new Board(null, 1, true) });
            Invalid(new[] { new Hall("H", 0) }, b);
            Invalid(h, new[] { new Board("T", long.MinValue, false) });
        }

        [Test]
        public void HandlesMaximumHeightAndEmptyInventory()
        {
            var halls = new[] { new Hall("H", long.MaxValue) };
            var r = Assign(Pallets, halls, new[] { new Board("T", long.MaxValue, true) });
            CollectionAssert.AreEqual(new[] { ("H", "T") }, r.Result.Assignments);
            var empty = Assign(Pallets, halls, Array.Empty<Board>());
            Assert.AreEqual(Outcome.Infeasible, empty.Status);
            CollectionAssert.AreEqual(new[] { "H" }, empty.Result.Unassigned);
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var halls = new[] { new Hall("C", 3), new Hall("B", 2), new Hall("A", 1) };
            var boards = new[] { new Board("Y", 2, false), new Board("X", 1, true) };
            var originalHalls = halls.ToArray();
            var originalBoards = boards.ToArray();
            var first = Assign(Pallets, halls, boards).Result;
            var second = Assign(Pallets, halls, boards).Result;
            CollectionAssert.AreEqual(new[] { "B", "C" }, first.Unassigned);
            CollectionAssert.AreEqual(first.Assignments, second.Assignments);
            CollectionAssert.AreEqual(first.Unassigned, second.Unassigned);
            CollectionAssert.AreEqual(originalHalls, halls);
            CollectionAssert.AreEqual(originalBoards, boards);
        }
    }
}
