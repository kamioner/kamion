using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairyLot;

namespace Game.Tests.EditMode
{
    public class B2601Tests
    {
        // WORKING_VALUE: wyjazd w minucie 100, odbiór w 120.
        const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        static readonly (string Id, int Pallets, long ExpiryMinute)[] Lots =
        {
            ("late", 2, 180), ("road", 9, 110), ("a", 4, 150),
            ("short", 8, 149), ("Z", 2, 150)
        };

        [Test]
        public void EquipmentGatesAllocation()
        {
            var unknown = Allocate(Lots, 5, 120, 30, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Picks.Count);
            Assert.AreEqual(null, unknown.Shortage);
            var dry = Allocate(Lots, 5, 120, 30, CargoFit.Feature.Pallets);
            Assert.AreEqual(Outcome.Incompatible, dry.Status);
            Assert.AreEqual(0, dry.Picks.Count);
            Assert.AreEqual(null, dry.Shortage);
        }

        [Test]
        public void EarliestEligibleFirstThenOrdinalId()
        {
            var result = Allocate(Lots, 5, 120, 30, Full);
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(0, result.Shortage);
            Assert.AreEqual(2, result.Picks.Count);
            Assert.AreEqual(("Z", 2), result.Picks[0]);
            Assert.AreEqual(("a", 3), result.Picks[1]);
            Assert.AreEqual("late", Lots[0].Id);
        }

        [Test]
        public void ReportsPartialAndTotalShortage()
        {
            var result = Allocate(Lots, 10, 120, 30, Full);
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(2, result.Shortage);
            Assert.AreEqual(3, result.Picks.Count);
            Assert.AreEqual(("Z", 2), result.Picks[0]);
            Assert.AreEqual(("a", 4), result.Picks[1]);
            Assert.AreEqual(("late", 2), result.Picks[2]);
            var expired = Allocate(Lots, 5, 180, 0, Full);
            Assert.AreEqual(Outcome.Shortage, expired.Status);
            Assert.AreEqual(5, expired.Shortage);
            Assert.AreEqual(0, expired.Picks.Count);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterEnoughStock()
        {
            var duplicate = Allocate(new[] { ("A", 2, 200L), ("A", 1, 110L) }, 1, 120, 0, Full);
            Assert.AreEqual(Outcome.InvalidInput, duplicate.Status);
            Assert.AreEqual(null, duplicate.Shortage);
            Assert.AreEqual(0, duplicate.Picks.Count);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(null, 1, 0, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Lots, 0, 0, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Lots, 1, -1, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Lots, 1, 0, -1, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(new[] { (" ", 1, 1L) }, 1, 0, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(new[] { ("A", 0, 1L) }, 1, 0, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Allocate(new[] { ("A", 1, -1L) }, 1, 0, 0, Full).Status);
        }

        [Test]
        public void ChecksTimeOverflowAndAvoidsSummingStock()
        {
            Assert.AreEqual(Outcome.InvalidInput, Allocate(Lots, 1, long.MaxValue, 1, Full).Status);
            var result = Allocate(new[] { ("A", 1, long.MaxValue), ("B", int.MaxValue, long.MaxValue) },
                int.MaxValue, long.MaxValue - 1, 1, Full);
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(("B", int.MaxValue - 1), result.Picks[1]);
            Assert.AreEqual(0, result.Shortage);
        }
    }
}
