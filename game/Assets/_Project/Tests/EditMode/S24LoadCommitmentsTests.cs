using System;
using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class S24LoadCommitmentsTests
    {
        // WORKING_VALUE: all IDs, variants, costs and budgets are local synthetic data.
        [Test]
        public void FailedVillageReadReleasesSpaceForRoadOnce()
        {
            var book = new LoadCommitments(100);
            string State() => $"{book.ActiveBytes}/{book.ReservedBytes}/{book.TotalBytes}";
            void Step(string name, Func<bool> change, bool expected, long active, long reserved)
            {
                string before = State();
                bool result = change();
                TestContext.WriteLine($"B-503 {name} {before} -> {State()} result={result}");
                Assert.AreEqual(expected, result);
                Assert.AreEqual(active, book.ActiveBytes);
                Assert.AreEqual(reserved, book.ReservedBytes);
                Assert.AreEqual(active + reserved, book.TotalBytes);
            }

            LoadCommitments.Read road = null, village = null;
            Assert.IsTrue(book.TryReserve("start", "low", 30, out var start));
            Assert.IsTrue(book.MarkReady(start));
            Step("reserve-village", () => book.TryReserve("village", "low", 40, out village), true, 30, 40);
            Step("wait-road", () => book.TryReserve("road", "low", 70, out road), false, 30, 40);
            Step("cancel-failed", () => book.Cancel(village), true, 30, 0);
            Step("cancel-again", () => book.Cancel(village), false, 30, 0);
            Step("retry-road", () => book.TryReserve("road", "low", 70, out road), true, 30, 70);
            Step("ready", () => book.MarkReady(road), true, 100, 0);
            Step("ready-again", () => book.MarkReady(road), false, 100, 0);
            Step("late-cancel", () => book.Cancel(road), false, 100, 0);
            Step("unloaded", () => book.Unloaded(road), true, 30, 0);
        }

        [Test]
        public void VariantsAreIndependentAndOldCallbacksCannotChangeRetry()
        {
            var book = new LoadCommitments(100);
            Assert.IsTrue(book.TryReserve("road", "low", 20, out var low));
            Assert.IsTrue(book.TryReserve("road", "high", 30, out var old));
            Assert.IsFalse(book.TryReserve("road", "low", 10, out _));
            Assert.AreEqual(50, book.ReservedBytes);
            Assert.IsTrue(book.Cancel(old));
            Assert.IsTrue(book.TryReserve("road", "high", 40, out var retry));
            Assert.IsFalse(book.Cancel(old));
            Assert.IsFalse(book.MarkReady(old));
            Assert.IsFalse(book.Unloaded(retry));
            Assert.IsTrue(book.MarkReady(low));
            Assert.IsFalse(book.TryReserve("road", "low", 10, out _));
            Assert.AreEqual(20, book.ActiveBytes);
            Assert.AreEqual(40, book.ReservedBytes);
        }

        [Test]
        public void RejectsOverflowWithoutChangingTotals()
        {
            var book = new LoadCommitments(long.MaxValue);
            Assert.Throws<ArgumentOutOfRangeException>(() => book.TryReserve("a", "low", -1, out _));
            Assert.IsTrue(book.TryReserve("a", "low", 1, out var first));
            Assert.IsTrue(book.MarkReady(first));
            Assert.IsTrue(book.TryReserve("b", "low", long.MaxValue - 1, out _));
            Assert.IsFalse(book.TryReserve("c", "low", 1, out _));
            Assert.AreEqual(long.MaxValue, book.TotalBytes);
        }
    }
}
