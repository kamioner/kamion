using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave28B803Tests
    {
        // WORKING_VALUE: synthetic tile IDs, tier and byte counts. A leaves room for one read.
        [TestCase(false)]
        [TestCase(true)]
        public void TurnFromABToACWaitsForBAndIgnoresOldHandles(bool bFailed)
        {
            var book = new LoadCommitments(100);
            void Step(string name, bool result, bool expected, long active, long reserved)
            {
                TestContext.WriteLine($"B-803 {name} result={result} ActiveBytes={book.ActiveBytes} " +
                    $"ReservedBytes={book.ReservedBytes} TotalBytes={book.TotalBytes}");
                Assert.AreEqual(expected, result, name);
                Assert.AreEqual(active, book.ActiveBytes, name);
                Assert.AreEqual(reserved, book.ReservedBytes, name);
                Assert.AreEqual(active + reserved, book.TotalBytes, name);
                Assert.LessOrEqual(book.TotalBytes, book.BudgetBytes, name);
            }

            Step("A", book.TryReserve("A", "High", 30, out var a), true, 0, 30);
            Step("readyA", book.MarkReady(a), true, 30, 0);
            Step("B", book.TryReserve("B", "High", 70, out var b), true, 30, 70);
            Step("turnC", book.TryReserve("C", "High", 70, out var c), false, 30, 70);
            Assert.IsNull(c);

            if (bFailed)
                Step("failB", book.Cancel(b), true, 30, 0);
            else
            {
                Step("readyB", book.MarkReady(b), true, 100, 0);
                Step("waitC", book.TryReserve("C", "High", 70, out c), false, 100, 0);
                Step("unloadB", book.Unloaded(b), true, 30, 0);
            }

            Step("C", book.TryReserve("C", "High", 70, out c), true, 30, 70);
            Assert.AreNotSame(b, c);
            Step("lateB", book.MarkReady(b), false, 30, 70);
            Step("againB", bFailed ? book.Cancel(b) : book.Unloaded(b), false, 30, 70);

            Step("failC", book.Cancel(c), true, 30, 0);
            Step("retryC", book.TryReserve("C", "High", 70, out var retry), true, 30, 70);
            Assert.AreNotSame(c, retry);
            Step("againC", book.Cancel(c), false, 30, 70);
            Step("lateC", book.MarkReady(c), false, 30, 70);
            Step("readyC", book.MarkReady(retry), true, 100, 0);
            Step("unloadC", book.Unloaded(retry), true, 30, 0);
        }
    }
}
