using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using I = Game.Gameplay.ReceiptCartonRange.Interval;

namespace Game.Tests.EditMode
{
    public class B2003Tests
    {
        private static readonly I Plan = new I(10, 20);

        [Test]
        public void OverlapAndAdjacencyLeaveOnlyLastCartonMissing()
        {
            var input = new[] { new I(15, 19), new I(8, 12), new I(12, 14), new I(22, 23) };
            var original = (I[])input.Clone();
            var result = ReceiptCartonRange.Check(Feature.Pallets, Plan, input);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { new I(20, 20) }, result.Missing);
            CollectionAssert.AreEqual(new[] { new I(8, 9), new I(22, 23) }, result.OutsidePlan);
            CollectionAssert.AreEqual(original, input);
            CheckBlocked(null, Verdict.Unknown, input);
            CheckBlocked(Feature.None, Verdict.Incompatible, input);
        }

        private static void CheckBlocked(Feature? declared, Verdict expected, I[] input)
        {
            var result = ReceiptCartonRange.Check(declared, Plan, input);
            Assert.AreEqual(expected, result.Status);
            Assert.IsEmpty(result.Missing);
            Assert.IsEmpty(result.OutsidePlan);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            CheckBlocked(null, Verdict.Unknown, null);
            CheckBlocked(Feature.None, Verdict.Incompatible, null);
        }

        [Test]
        public void EmptyAndPartialReceiptsReturnOrderedGaps()
        {
            var empty = ReceiptCartonRange.Check(Feature.Pallets, Plan, Array.Empty<I>());
            CollectionAssert.AreEqual(new[] { Plan }, empty.Missing);
            Assert.IsEmpty(empty.OutsidePlan);
            var partial = ReceiptCartonRange.Check(Feature.Pallets, Plan,
                new[] { new I(13, 15), new I(17, 17) });
            CollectionAssert.AreEqual(new[] { new I(10, 12), new I(16, 16), new I(18, 20) }, partial.Missing);
            Assert.IsEmpty(partial.OutsidePlan);
        }

        [Test]
        public void MaximumEndpointAndSpanningReceiptDoNotOverflow()
        {
            const long max = long.MaxValue;
            var full = ReceiptCartonRange.Check(Feature.Pallets, Plan,
                new[] { new I(0, max), new I(max, max) });
            Assert.IsEmpty(full.Missing);
            CollectionAssert.AreEqual(new[] { new I(0, 9), new I(21, max) }, full.OutsidePlan);
            var last = ReceiptCartonRange.Check(Feature.Pallets, new I(0, max), new[] { new I(0, max - 1) });
            CollectionAssert.AreEqual(new[] { new I(max, max) }, last.Missing);
            Assert.IsEmpty(last.OutsidePlan);
        }

        [Test]
        public void InvalidRangesAndAbsentReceiptAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => ReceiptCartonRange.Check(Feature.Pallets, Plan, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ReceiptCartonRange.Check(Feature.Pallets, new I(1, 0), Array.Empty<I>()));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ReceiptCartonRange.Check(Feature.Pallets, Plan, new[] { new I(-1, 1) }));
        }
    }
}
