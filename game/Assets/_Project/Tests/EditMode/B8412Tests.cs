using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmRescan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional reel IDs and frame numbers.
    public class B8412Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ClipsEachReelAndOrdersByOrdinalId()
        {
            var reels = new[] { new Reel("a", 9, 15), new Reel("Z", 4, 10), new Reel("X", 7, 8) };
            var reports = new[] { new Frames(9, 11), new Frames(1, 6), new Frames(15, 20) };
            var result = Plan(Pallets | CargoFit.Feature.LooseBulk, reels, reports);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Pickups.Count);
            Assert.AreEqual(("Z", 5L), result.Pickups[0]);
            Assert.AreEqual(("a", 4L), result.Pickups[1]);
        }

        [Test]
        public void CountsSharedEndOnceEvenWithRepeatedAndNestedReports()
        {
            var reports = new[] { new Frames(5, 8), new Frames(2, 5), new Frames(5, 8), new Frames(3, 4) };
            var result = Plan(Pallets, new[] { new Reel("R", 1, 10), new Reel("S", 8, 8) }, reports);
            Assert.AreEqual(("R", 7L), result.Pickups[0]);
            Assert.AreEqual(("S", 1L), result.Pickups[1]);
        }

        [Test]
        public void CountsFullDomainWithoutOverflow()
        {
            var result = Plan(Pallets, new[] { new Reel("R", 0, int.MaxValue) },
                new[] { new Frames(0, int.MaxValue), new Frames(int.MaxValue, int.MaxValue) });
            Assert.AreEqual(2147483648L, result.Pickups[0].Count);
        }

        [Test]
        public void NoIntersectionReturnsEmptyList()
        {
            var reels = new[] { new Reel("R", 2, 3) };
            Assert.IsEmpty(Plan(Pallets, reels, new[] { new Frames(4, 5) }).Pickups);
            Assert.IsEmpty(Plan(Pallets, reels, Array.Empty<Frames>()).Pickups);
        }

        [Test]
        public void ChecksFitBeforeReadingInputs()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Pickups);
            var blocked = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Pickups);
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var reels = new[] { new Reel("R", 1, 2) };
            var reports = new[] { new Frames(1, 2) };
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null, reports));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, reels, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { reels[0], reels[0] }, reports));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Reel(" ", 1, 2) }, reports));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Reel("R", 2, 1) }, reports));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, reels, new[] { new Frames(-1, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, reels, new[] { new Frames(2, 1) }));
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var reels = new[] { new Reel("B", 2, 5), new Reel("A", 1, 3) };
            var reports = new[] { new Frames(4, 6), new Frames(1, 2) };
            var originalReels = (Reel[])reels.Clone();
            var originalReports = (Frames[])reports.Clone();
            var first = Plan(Pallets, reels, reports);
            CollectionAssert.AreEqual(first.Pickups, Plan(Pallets, reels, reports).Pickups);
            CollectionAssert.AreEqual(originalReels, reels);
            CollectionAssert.AreEqual(originalReports, reports);
        }
    }
}
