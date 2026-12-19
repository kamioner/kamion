using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmDeskSlot;

namespace Game.Tests
{
    // WORKING_VALUE: fictional calendars and service times in simulation minutes.
    public sealed class B8406Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Window[] Open => new[] { new Window("A", 0, 60) };

        [Test]
        public void SkipsShortOverlapAndChoosesEarliestAcrossMidnight()
        {
            var driver = new[] { new Window("B", 1460, 1500), new Window("A", 1420, 1450) };
            var desk = new[] { new Window("a", 1438, 1500), new Window("A", 1420, 1425) };
            var result = Find(Pallets, 1421, 3, 2, 2, driver, desk);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual((1438L, 1446L), result.Slot);
        }

        [Test]
        public void TouchingOnBothSidesAllowsExactClosingAfterArrival()
        {
            var driver = new[] { new Window("D", 10, 14), new Window("E", 14, 20) };
            var desk = new[] { new Window("Z", 17, 20), new Window("A", 11, 17) };
            Assert.AreEqual((12L, 20L), Find(Pallets, 12, 3, 2, 2, driver, desk).Slot);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 13, 3, 2, 2, driver, desk).Status);
        }

        [Test]
        public void CannotBridgeGapOrStartAtClosing()
        {
            var gap = new[] { new Window("A", 0, 4), new Window("B", 5, 9) };
            var result = Find(Pallets, 0, 1, 0, 5, Open, gap);
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Slot);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 60, 1, 1, 0, Open, Open).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, 1, 0, new Window[0], Open).Status);
        }

        [Test]
        public void RepeatedCallsPreserveUnsortedAndNestedWindows()
        {
            var driver = new[] { new Window("Z", 6, 12), new Window("a", 1, 7), new Window("A", 1, 3) };
            var desk = Open;
            var before = (Window[])driver.Clone();
            var first = Find(Pallets, 0, 1, 11, 0, driver, desk);
            Assert.AreEqual((1L, 12L), first.Slot);
            Assert.AreEqual(first, Find(Pallets, 0, 1, 11, 0, driver, desk));
            CollectionAssert.AreEqual(before, driver);
            CollectionAssert.AreEqual(Open, desk);
        }

        [Test]
        public void RejectsInvalidCalendarsEvenAfterUsableWindow()
        {
            foreach (var bad in new[] { new Window("A", 70, 80), new Window(" ", 1, 2),
                new Window("B", -1, 1), new Window("B", 2, 2), new Window("B", 3, 2) })
            {
                var result = Find(Pallets, 0, 1, 1, 0, Open, new[] { Open[0], bad });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.IsNull(result.Slot);
            }
            Assert.AreEqual(Outcome.InvalidInput, Find(Pallets, 0, 1, 1, 0, null, Open).Status);
        }

        [Test]
        public void RejectsInvalidParametersAndDurationOverflow()
        {
            foreach (var input in new (long arrival, int count, long basis, long rate)[]
            {
                (-1, 1, 1, 1), (0, 0, 1, 1), (0, -1, 1, 1), (0, 1, -1, 2),
                (0, 1, 2, -1), (0, 1, 0, 0), (0, 2, 0, long.MaxValue), (0, 1, long.MaxValue, 1)
            })
                Assert.AreEqual(Outcome.InvalidInput,
                    Find(Pallets, input.arrival, input.count, input.basis, input.rate, Open, Open).Status);
        }

        [Test]
        public void EndNeverWrapsPastMaximumMinute()
        {
            const long end = long.MaxValue;
            var last = new[] { new Window("A", end - 2, end) };
            Assert.AreEqual((end - 2, end), Find(Pallets, 0, 1, 1, 1, last, last).Slot);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, end - 1, 1, 1, 1, last, last).Status);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            foreach (var declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Find(declared, -1, 0, 0, 0, null, null);
                Assert.AreEqual(declared == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Slot);
            }
        }
    }
}
