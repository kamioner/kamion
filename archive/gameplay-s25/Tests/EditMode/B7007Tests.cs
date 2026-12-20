using System;
using Game.Gameplay;
using NUnit.Framework;
using I = Game.Gameplay.DetourPickup.Interval;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All sample times and IDs are WORKING_VALUE.
    public sealed class B7007Tests
    {
        private static readonly I[] Empty = Array.Empty<I>();

        [Test]
        public void OverlapsAndNestedBlocksAreRepeatableWithoutReordering()
        {
            var windows = new[] { new I("later", 100, 150), new I("early", 20, 90) };
            var busy = new[] { new I("b", 35, 60), new I("a", 28, 45),
                new I("c", 40, 42), new I("d", 60, 65) };
            var originalWindows = (I[])windows.Clone();
            var originalBusy = (I[])busy.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = DetourPickup.Find(F.Pallets | F.LooseBulk, 10, 25, windows, busy);
                Assert.AreEqual(V.Compatible, result.Verdict);
                var slot = result.Loading.Value;
                Assert.AreEqual("early", slot.WindowId);
                Assert.AreEqual(65, slot.Start);
                Assert.AreEqual(90, slot.End);
                Assert.AreEqual(55, slot.WaitMinutes);
            }
            Assert.AreEqual(originalWindows, windows);
            Assert.AreEqual(originalBusy, busy);
        }

        [Test]
        public void FitsExactlyBetweenBlocksAtArrival()
        {
            var slot = DetourPickup.Find(F.Pallets, 1440, 10, new[] { new I("w", 1420, 1460) },
                new[] { new I("a", 1430, 1440), new I("b", 1450, 1460) }).Loading.Value;
            Assert.AreEqual(0, slot.WaitMinutes);
            Assert.AreEqual(1450, slot.End);
        }

        [Test]
        public void TouchingWindowsRemainSeparate()
        {
            var windows = new[] { new I("a", 0, 10), new I("b", 10, 20) };
            Assert.IsNull(DetourPickup.Find(F.Pallets, 0, 11, windows, Empty).Loading);
            var slot = DetourPickup.Find(F.Pallets, 1, 10, windows, Empty).Loading.Value;
            Assert.AreEqual("b", slot.WindowId);
            Assert.AreEqual(9, slot.WaitMinutes);
            Assert.AreEqual(20, slot.End);
        }

        [Test]
        public void EarliestStartThenOrdinalId()
        {
            var slot = DetourPickup.Find(F.Pallets, 5, 5,
                new[] { new I("a", 0, 30), new I("Z", 10, 25), new I("A", 21, 30) },
                new[] { new I("block", 3, 20) }).Loading.Value;
            Assert.AreEqual("Z", slot.WindowId);
            Assert.AreEqual(20, slot.Start);
        }

        [Test]
        public void NoSpaceIsFeasibleInput()
        {
            var windows = new[] { new I("w", 0, 20) };
            var result = DetourPickup.Find(F.Pallets, 0, 10, windows, new[] { new I("b", 9, 11) });
            Assert.AreEqual(V.Compatible, result.Verdict);
            Assert.IsNull(result.Loading);
            Assert.IsNull(DetourPickup.Find(F.Pallets, 20, 1, windows, Empty).Loading);
            Assert.IsNull(DetourPickup.Find(F.Pallets, 0, 1, Empty, Empty).Loading);
        }

        [Test]
        public void TimeDoesNotWrap()
        {
            const long max = long.MaxValue;
            var windows = new[] { new I("w", max - 1, max) };
            Assert.AreEqual(max, DetourPickup.Find(F.Pallets, 0, 1, windows, Empty).Loading.Value.End);
            Assert.IsNull(DetourPickup.Find(F.Pallets, max - 1, max, windows, Empty).Loading);
        }

        [Test]
        public void CargoGateSuppressesAvailableSlot()
        {
            foreach (F? feature in new F?[] { null, (F)8, F.None, F.Refrigeration })
            {
                var result = DetourPickup.Find(feature, 0, 1, new[] { new I("w", 0, 1) }, Empty);
                Assert.AreEqual(feature == null || feature == (F)8 ? V.Unknown : V.Incompatible, result.Verdict);
                Assert.IsNull(result.Loading);
            }
        }

        [Test]
        public void InvalidInputsAreRejectedEvenAfterAnAvailableSlot()
        {
            Assert.Throws<ArgumentNullException>(() => DetourPickup.Find(F.Pallets, 0, 1, null, Empty));
            Assert.Throws<ArgumentNullException>(() => DetourPickup.Find(F.Pallets, 0, 1, Empty, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourPickup.Find(F.Pallets, -1, 1, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourPickup.Find(F.Pallets, 0, 0, Empty, Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => DetourPickup.Find(F.Pallets, 0, -1, Empty, Empty));
            var valid = new I("id", 0, 10);
            foreach (var bad in new[] { new I(null, 1, 2), new I(" ", 1, 2), new I(" x", 1, 2),
                new I("id", 11, 12), new I("x", -1, 1), new I("x", 2, 2), new I("x", 2, 1) })
            {
                var list = new[] { valid, bad };
                Assert.Throws<ArgumentException>(() => DetourPickup.Find(F.Pallets, 0, 1, list, Empty));
                Assert.Throws<ArgumentException>(() => DetourPickup.Find(F.Pallets, 0, 1, new[] { valid }, list));
            }
        }
    }
}
