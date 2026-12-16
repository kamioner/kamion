using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Status = Game.Gameplay.BackhaulClosingWindow.Status;

namespace Game.Tests.EditMode
{
    public class B1413Tests
    {
        // WORKING_VALUE, continuous simulation seconds.
        [TestCase(20, Status.Fits, 120)]
        [TestCase(21, Status.TooLate, 121)]
        public void ChecksClosingTimeInFindOrderWithoutChangingInputs(int duration, Status decision, int end)
        {
            var index = new BackhaulIndex(new[]
            {
                ("Z", "D", "B", true), ("X", "D", "B", false),
                ("A", "D", "B", true), ("z", "D", "B", true)
            });
            var windows = new[] { ("A", 100L, 120L), ("X", 100L, 120L), ("Z", 100L, 120L) };
            var before = windows.ToArray();
            var rows = BackhaulClosingWindow.Evaluate(index, "D", "B", 90, duration, windows);

            var expected = new[] { "Z", "A", "z" };
            CollectionAssert.AreEqual(expected, rows.Select(row => row.OfferId));
            foreach (var row in rows.Take(2))
            {
                Assert.AreEqual(decision, row.Decision);
                Assert.AreEqual(10, row.WaitSeconds);
                Assert.AreEqual(100, row.Start);
                Assert.AreEqual(end, row.End);
            }
            Assert.AreEqual(Status.MissingWindow, rows[2].Decision);
            Assert.IsNull(rows[2].Start);
            Assert.IsNull(rows[2].End);
            Assert.IsNull(rows[2].WaitSeconds);
            Assert.IsEmpty(BackhaulClosingWindow.Evaluate(index, "B", "D", 90, duration, windows));
            CollectionAssert.AreEqual(before, windows);
            CollectionAssert.AreEqual(expected, index.Find("D", "B"));
        }

        [Test]
        public void LoadingContinuesAcrossMidnight()
        {
            var index = new BackhaulIndex(new[] { ("Z", "D", "B", true) });
            var row = BackhaulClosingWindow.Evaluate(index, "D", "B", 86395, 10,
                new[] { ("Z", 86390L, 86405L) })[0];

            Assert.AreEqual(Status.Fits, row.Decision);
            Assert.AreEqual(0, row.WaitSeconds);
            Assert.AreEqual(86395, row.Start);
            Assert.AreEqual(86405, row.End);
        }
    }
}
