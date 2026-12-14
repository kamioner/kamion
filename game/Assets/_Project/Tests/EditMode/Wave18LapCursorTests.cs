using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave18LapCursorTests
    {
        static readonly string[] Route = { "Białystok", "S8", "Jeżewo", "DW671", "Tykocin", "Białystok", "S8" };

        [Test]
        public void RepeatedEdgeHasDistinctVisitsOnTheSameTiles()
        {
            var graph = new TileGraph(new TileGraphData
            {
                tiles = System.Array.ConvertAll(new[] { "Białystok", "S8", "Jeżewo", "DW671", "Tykocin" }, id => new TileData { id = id })
            });
            var cursor = new LapCursor(Route);
            int[] firstMatches = { 0, 1, 2, 3, 4, 0, 1 };
            for (int i = 0; i < Route.Length; i++)
            {
                Assert.AreEqual(firstMatches[i], graph.IndexOf(Route[i]));
                Assert.AreEqual(Route[i], cursor.NextTileId);
                Assert.IsTrue(cursor.TryEnter(Route[i]));
                Assert.AreEqual(i, cursor.VisitIndex);
            }
            Assert.IsNull(cursor.NextTileId);
        }

        [Test]
        public void DuplicateAtClosurePreservesSecondS8Exit()
        {
            var cursor = new LapCursor(Route);
            for (int i = 0; i <= 5; i++) Assert.IsTrue(cursor.TryEnter(Route[i]));
            Assert.IsFalse(cursor.TryEnter("Białystok"));
            Assert.AreEqual(5, cursor.VisitIndex);
            Assert.AreEqual("S8", cursor.NextTileId);
            Assert.IsTrue(cursor.TryEnter("S8"));
            Assert.IsFalse(cursor.TryEnter("S8"));
            Assert.IsFalse(cursor.TryEnter(null));
            Assert.AreEqual(6, cursor.VisitIndex);
            Assert.IsNull(cursor.NextTileId);
        }

        [Test]
        public void UnexpectedEntryCannotSkipVisits()
        {
            var cursor = new LapCursor(Route);
            Assert.IsFalse(cursor.TryEnter("S8"));
            Assert.AreEqual(-1, cursor.VisitIndex);
            Assert.IsTrue(cursor.TryEnter("Białystok"));
            Assert.IsFalse(cursor.TryEnter("Tykocin"));
            Assert.AreEqual(0, cursor.VisitIndex);
            Assert.AreEqual("S8", cursor.NextTileId);
        }

        [Test]
        public void AdjacentIdenticalIdsCannotBeDistinguishedFromReplays()
        {
            Assert.Throws<System.ArgumentException>(() => new LapCursor(new[] { "S8", "S8" }));
        }
    }
}
