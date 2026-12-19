using System;
using Game.Gameplay;
using NUnit.Framework;
using Reel = Game.Gameplay.MicrofilmReelPick.Reel;

namespace Game.Tests.EditMode
{
    // Fictional examples (WORKING_VALUE).
    public class B8401Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FarthestEndWinsAndInputsStayUnchanged()
        {
            var frames = new[] { 9, 2, 6, 4 };
            var reels = new[] { new Reel("B", 5, 9), new Reel("A", 1, 4), new Reel("Z", 2, 6) };
            var original = (Reel[])reels.Clone();
            var pick = MicrofilmReelPick.Pick(Pallets, frames, reels);
            Assert.AreEqual(CargoFit.Verdict.Compatible, pick.Status);
            Assert.AreEqual(new[] { "Z", "B" }, pick.Result.ReelIds);
            Assert.AreEqual(Array.Empty<int>(), pick.Result.MissingFrames);
            Assert.AreEqual(new[] { 9, 2, 6, 4 }, frames);
            Assert.AreEqual(original, reels);
        }

        [Test]
        public void UnrequestedGapIsNotMissing()
        {
            var reels = new[] { new Reel("A", 0, 3), new Reel("B", int.MaxValue, int.MaxValue) };
            var result = MicrofilmReelPick.Pick(Pallets, new[] { 0, 3, int.MaxValue }, reels).Result;
            Assert.AreEqual(new[] { "A", "B" }, result.ReelIds);
            Assert.AreEqual(Array.Empty<int>(), result.MissingFrames);
        }

        [Test]
        public void ReportsDistinctMissingFramesAndContinues()
        {
            var result = MicrofilmReelPick.Pick(Pallets, new[] { 7, 4, 1, 4, 6, 2 },
                new[] { new Reel("A", 2, 3), new Reel("B", 6, 6) }).Result;
            Assert.AreEqual(new[] { "A", "B" }, result.ReelIds);
            Assert.AreEqual(new[] { 1, 4, 7 }, result.MissingFrames);
        }

        [Test]
        public void OrdinalTieIsRepeatableAcrossPermutations()
        {
            var a = new Reel("a", 0, 8);
            var z = new Reel("Z", 2, 8);
            var reels = new[] { a, z };
            foreach (var input in new[] { reels, reels, new[] { z, a } })
                Assert.AreEqual(new[] { "Z" }, MicrofilmReelPick.Pick(Pallets, new[] { 2 }, input).Result.ReelIds);
        }

        [Test]
        public void EmptyInputsAreValid()
        {
            var empty = MicrofilmReelPick.Pick(Pallets, Array.Empty<int>(), Array.Empty<Reel>()).Result;
            Assert.AreEqual(0, empty.ReelIds.Count);
            Assert.AreEqual(0, empty.MissingFrames.Count);
            Assert.AreEqual(new[] { 3 }, MicrofilmReelPick.Pick(Pallets, new[] { 3 }, Array.Empty<Reel>()).Result.MissingFrames);
        }

        [Test]
        public void CargoBlocksBeforeValidation()
        {
            var unknown = MicrofilmReelPick.Pick(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = MicrofilmReelPick.Pick(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidDataEvenForUnusedReels()
        {
            var frames = Array.Empty<int>();
            Assert.Throws<ArgumentNullException>(() => MicrofilmReelPick.Pick(Pallets, null, Array.Empty<Reel>()));
            Assert.Throws<ArgumentNullException>(() => MicrofilmReelPick.Pick(Pallets, frames, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => MicrofilmReelPick.Pick(Pallets, new[] { -1 }, Array.Empty<Reel>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => MicrofilmReelPick.Pick(Pallets, frames, new[] { new Reel("A", 5, 4) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => MicrofilmReelPick.Pick(Pallets, frames, new[] { new Reel("A", -1, 0) }));
            Assert.Throws<ArgumentException>(() => MicrofilmReelPick.Pick(Pallets, frames, new[] { new Reel(" ", 0, 0) }));
            Assert.Throws<ArgumentException>(() => MicrofilmReelPick.Pick(Pallets, frames,
                new[] { new Reel("A", 0, 1), new Reel("A", 2, 3) }));
        }
    }
}
