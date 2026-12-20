using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DartsRingLightSpan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament equipment, dimensions in mm.
    public sealed class B11105Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersBoardsAndReportsShortagesAroundMatches()
        {
            var boards = new[] { new Board("D", 500), new Board("B", 400),
                new Board("C", 450), new Board("A", 350) };
            var rings = new[] { new Ring("late", 450, 480), new Ring("old", 360, 390),
                new Ring("exact", 400, 400) };
            var outcome = Assign(Pallets, boards, rings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Verdict);
            CollectionAssert.AreEqual(new[] { ("B", "exact"), ("C", "late") }, outcome.Result.Pairs);
            CollectionAssert.AreEqual(new[] { "A", "D" }, outcome.Result.MissingBoardIds);
        }

        [Test]
        public void SavesOnlyUniversalRingForLargeBoard()
        {
            var result = Assign(Pallets, new[] { new Board("L", 500), new Board("S", 400) },
                new[] { new Ring("A", 350, 500), new Ring("Z", 400, 420) }).Result;
            CollectionAssert.AreEqual(new[] { ("S", "Z"), ("L", "A") }, result.Pairs);
            Assert.IsEmpty(result.MissingBoardIds);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInputs()
        {
            var boards = new[] { new Board("a", 450), new Board("Z", 450), new Board("b", 450) };
            var rings = new[] { new Ring("r", 420, 460), new Ring("R", 400, 460) };
            var beforeBoards = (Board[])boards.Clone();
            var beforeRings = (Ring[])rings.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Assign(Pallets, boards, rings).Result;
                CollectionAssert.AreEqual(new[] { ("Z", "R"), ("a", "r") }, result.Pairs);
                CollectionAssert.AreEqual(new[] { "b" }, result.MissingBoardIds);
            }
            CollectionAssert.AreEqual(beforeBoards, boards);
            CollectionAssert.AreEqual(beforeRings, rings);
        }

        [Test]
        public void ChecksTransportBeforeReadingInputs()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var incompatible = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsMalformedDataEvenWithNoPossiblePairs()
        {
            var boards = Array.Empty<Board>();
            var rings = Array.Empty<Ring>();
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, rings));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, boards, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Board(" ", 400) }, rings));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Board("B", 0) }, rings));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Board("B", 400), new Board("B", 450) }, rings));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, boards, new[] { new Ring(null, 400, 500) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, boards, new[] { new Ring("R", 0, 400) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, boards, new[] { new Ring("R", 500, 400) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, boards, new[] { new Ring("R", 400, 500), new Ring("R", 410, 450) }));
        }

        [Test]
        public void IncludesMaximumIntegerWithoutIncrementingUpperLimit()
        {
            var result = Assign(Pallets, new[] { new Board("B", int.MaxValue) },
                new[] { new Ring("R", int.MaxValue, int.MaxValue) }).Result;
            CollectionAssert.AreEqual(new[] { ("B", "R") }, result.Pairs);
            Assert.IsEmpty(result.MissingBoardIds);
        }
    }
}
