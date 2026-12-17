using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.IceCreamHoldLots.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes, chambers and lot IDs.
    public class B3111Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual(Status.Unknown, IceCreamHoldLots.Evaluate(null, null, null).State);
            Assert.AreEqual(Status.Incompatible, IceCreamHoldLots.Evaluate(Feature.None, null, null).State);
            Assert.AreEqual(Status.Incompatible, IceCreamHoldLots.Evaluate(Feature.Pallets, null, null).State);
            Assert.AreEqual(Status.Incompatible, IceCreamHoldLots.Evaluate(Feature.Refrigeration, null, null).State);
            Assert.AreEqual(Status.InvalidInput, IceCreamHoldLots.Evaluate(Both, null, null).State);
        }

        [Test]
        public void FirstExposurePerLotSortedByMinuteThenOrdinalId()
        {
            var stays = new[] { ("a", "X", 10L, 20L), ("Z", "Y", 30L, 35L),
                ("B", "X", 14L, 20L), ("Z", "X", 4L, 13L), ("C", "x", 0L, 40L) };
            var alarms = new[] { ("Y", 25L, 36L), ("X", 16L, 18L), ("X", 10L, 15L) };
            var result = IceCreamHoldLots.Evaluate(Both, stays, alarms);
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(3, result.Holds.Count);
            Assert.AreEqual(("Z", 10L), result.Holds[0]);
            Assert.AreEqual(("a", 10L), result.Holds[1]);
            Assert.AreEqual(("B", 14L), result.Holds[2]);
            Assert.AreEqual(("a", "X", 10L, 20L), stays[0]);
            Assert.AreEqual(("Y", 25L, 36L), alarms[0]);
        }

        [Test]
        public void UnloadingAndEmptyIntervalsDoNotExpose()
        {
            var result = IceCreamHoldLots.Evaluate(Both, new[] { ("A", "X", 5L, 10L) },
                new[] { ("X", 10L, 11L), ("X", 0L, 5L), ("X", 8L, 8L) });
            Assert.AreEqual(Status.NoSolution, result.State);
            Assert.AreEqual(0, result.Holds.Count);
        }

        [Test]
        public void InvalidInputReturnsNoPartialResults()
        {
            var alarms = new[] { ("X", 0L, 10L) };
            var stays = new[] { ("A", "X", 0L, 1L), (" ", "X", 0L, 1L) };
            var result = IceCreamHoldLots.Evaluate(Both, stays, alarms);
            Assert.AreEqual(Status.InvalidInput, result.State);
            Assert.AreEqual(0, result.Holds.Count);
            stays[1] = ("B", "X", 2L, 1L);
            Assert.AreEqual(Status.InvalidInput, IceCreamHoldLots.Evaluate(Both, stays, alarms).State);
            stays[1] = ("B", "X", 1L, 2L);
            alarms[0] = ("X", -1L, 1L);
            Assert.AreEqual(Status.InvalidInput, IceCreamHoldLots.Evaluate(Both, stays, alarms).State);
            alarms[0] = ("", 0L, 1L);
            Assert.AreEqual(Status.InvalidInput, IceCreamHoldLots.Evaluate(Both, stays, alarms).State);
        }

        [Test]
        public void LastRepresentableInterval()
        {
            var result = IceCreamHoldLots.Evaluate(Both, new[] { ("A", "X", 0L, long.MaxValue) },
                new[] { ("X", long.MaxValue - 1, long.MaxValue) });
            Assert.AreEqual(Status.Success, result.State);
            Assert.AreEqual(("A", long.MaxValue - 1), result.Holds[0]);
        }
    }
}
