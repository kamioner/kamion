using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuzzleDepotStack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions and masses.
    public class B7607Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void ExactLimitsIncludePalletAndExcludeOwnMass()
        {
            var boxes = new[] { new Box("z", 10, 90, 50), new Box("a", 20, 30, 20), new Box("A", 30, 20, 0) };
            var result = Check(P, 100, 160, boxes);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var s = result.Stack.Value;
            Assert.AreEqual(3, s.Count);
            Assert.AreEqual(160, s.HeightMm);
            Assert.AreEqual(140L, s.BoxesMassG);
            Assert.AreEqual(Obstacle.None, s.Stop);
            Assert.IsNull(s.RejectedId);
            Assert.IsNull(s.OverloadedId);
            Assert.AreEqual("z", boxes[0].Id);
        }

        [Test]
        public void MiddleOverloadedByOneGramStopsBeforeLighterBox()
        {
            var s = Check(P, 100, 200, new[] {
                new Box("Z", 10, 90, 100), new Box("M", 20, 30, 19),
                new Box("T", 30, 20, 0), new Box("A", 1, 1, 0) }).Stack.Value;
            Assert.AreEqual(2, s.Count);
            Assert.AreEqual(130, s.HeightMm);
            Assert.AreEqual(120L, s.BoxesMassG);
            Assert.AreEqual(Obstacle.Overload, s.Stop);
            Assert.AreEqual("T", s.RejectedId);
            Assert.AreEqual("M", s.OverloadedId);
        }

        [Test]
        public void CumulativeLoadBreaksBottom()
        {
            var s = Check(P, 1, 10, new[] {
                new Box("B", 1, 1, 5), new Box("M", 1, 3, 5), new Box("T", 1, 3, 0) }).Stack.Value;
            Assert.AreEqual("B", s.OverloadedId);
            Assert.AreEqual(2, s.Count);
        }

        [Test]
        public void OrdinalTieIncludesBoxesWithDifferentSpareCapacity()
        {
            var s = Check(P, 1, 10, new[] {
                new Box("Z", 1, 1, 3), new Box("a", 1, 1, 0), new Box("T", 1, 3, 0) }).Stack.Value;
            Assert.AreEqual("Z", s.OverloadedId);
        }

        [Test]
        public void HeightWinsSimultaneousFailureWithoutOverflow()
        {
            var s = Check(P, 1, int.MaxValue, new[] {
                new Box("B", 1, 1, 0), new Box("T", int.MaxValue, 1, 0) }).Stack.Value;
            Assert.AreEqual(Obstacle.Height, s.Stop);
            Assert.AreEqual("T", s.RejectedId);
            Assert.AreEqual(2, s.HeightMm);
            Assert.IsNull(s.OverloadedId);
        }

        [Test]
        public void WideMassAndPalletOnly()
        {
            var s = Check(P, 1, 3, new[] {
                new Box("B", 1, int.MaxValue, int.MaxValue), new Box("T", 1, int.MaxValue, 0) }).Stack.Value;
            Assert.AreEqual(2L * int.MaxValue, s.BoxesMassG);
            Assert.AreEqual(Obstacle.PalletHeight, Check(P, 2, 1, Array.Empty<Box>()).Stack.Value.Stop);
            Assert.AreEqual(Obstacle.None, Check(P, 1, 1, Array.Empty<Box>()).Stack.Value.Stop);
            Assert.AreEqual(0, Check(P, 1, 1, new[] { new Box("B", 1, 1, 0) }).Stack.Value.Count);
        }

        [Test]
        public void RejectsBadDefinitionsEvenAfterStop()
        {
            var b = new Box("B", 1, 1, 0);
            Assert.Throws<ArgumentException>(() => Check(P, 1, 1, new[] { b, b }));
            Assert.Throws<ArgumentException>(() => Check(P, 1, 1, new[] { default(Box) }));
            Assert.Throws<ArgumentException>(() => Check(P, 1, 1, new[] { new Box(" ", 1, 1, 0) }));
            Assert.Throws<ArgumentNullException>(() => Check(P, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(P, 0, 1, new[] { b }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(P, 1, -1, new[] { b }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(P, 1, 1, new[] { new Box("B", 0, 1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(P, 1, 1, new[] { new Box("B", 1, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(P, 1, 1, new[] { new Box("B", 1, 1, -1) }));
        }

        [Test]
        public void MissingDeclaration()
        {
            var r = Check(null, 1, 2, Array.Empty<Box>());
            Assert.AreEqual(CargoFit.Verdict.Unknown, r.Status);
            Assert.IsNull(r.Stack);
        }

        [Test]
        public void NoPalletSupport()
        {
            var r = Check(CargoFit.Feature.Refrigeration, 1, 2, Array.Empty<Box>());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, r.Status);
            Assert.IsNull(r.Stack);
        }
    }
}
