using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GrainPit;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B2712Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void ExactGapWinsByOrdinalIdAfterOverlappingReservations()
        {
            var stations = new[] {
                new Station("A", "side"),
                new Station("B", "rear", (95, 116)),
                new Station("a", "rear", (90, 115)),
                new Station("Z", "rear", (135, 160), (105, 115), (90, 110))
            };
            var result = Find(Bulk, "rear", 100, 160, 20, stations);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual("Z", result.StationId);
            Assert.AreEqual(115L, result.Start);
            Assert.AreEqual(135L, result.End);
            Assert.AreEqual(15L, result.WaitMinutes);
            Assert.AreEqual(135L, stations[3].Reservations[0].Start);
        }

        [Test]
        public void CargoVerdictPrecedesScheduleValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Find(null, null, -1, 0, 0, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Find(CargoFit.Feature.None, null, -1, 0, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Bulk, null, -1, 0, 0, null).Status);
        }

        [Test]
        public void InvalidDataDiffersFromFragmentedTime()
        {
            var free = new Station("A", "rear");
            Assert.AreEqual(Outcome.InvalidInput, Find(Bulk, "rear", 0, 30, 0, new[] { free }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Bulk, "rear", 0, 30, 10, new[] { free, free }).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Bulk, "rear", 0, 30, 10,
                new[] { new Station("A", "rear", (5, 5)) }).Status);
            var result = Find(Bulk, "rear", 0, 30, 15, new[] { new Station("A", "rear", (10, 20)) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.WaitMinutes);
        }

        [Test]
        public void ClosingIsInclusiveForCompletionWithoutOverflow()
        {
            const long end = long.MaxValue;
            var stations = new[] { new Station("A", "rear") };
            var exact = Find(Bulk, "rear", end - 10, end, 10, stations);
            Assert.AreEqual(end, exact.End);
            Assert.AreEqual(0L, exact.WaitMinutes);
            Assert.AreEqual(Outcome.NoSlot, Find(Bulk, "rear", end - 10, end, 11, stations).Status);
        }
    }
}
