using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MillPickup;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample schedules and pallet counts.
    public class B6405Tests
    {
        private static readonly (string, long, long)[] Lots = { ("P", 1438, 2), ("Q", 1442, 1) };
        private static readonly (string, long, long)[] Slots = { ("R", 1430, 1450) };

        [Test]
        public void LatestBatchAndExactClosingAcrossMidnight()
        {
            var result = Find(Feature.Pallets | Feature.Refrigeration, 1439, 2, 2, Lots, Slots);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            var booking = result.Pickup.Value;
            Assert.AreEqual("R", booking.RampId);
            Assert.AreEqual(1442L, booking.StartMinute);
            Assert.AreEqual(1450L, booking.EndMinute);
            Assert.AreEqual(11L, booking.StopMinutes);
        }

        [Test]
        public void ArrivalAndOpeningConstrainStart()
        {
            var slots = new[] { ("A", 1460L, 1480L), ("B", 1445L, 1470L) };
            var early = Find(Feature.Pallets, 1443, 0, 1, Lots, slots).Pickup.Value;
            Assert.AreEqual("B", early.RampId);
            Assert.AreEqual(1445L, early.StartMinute);
            var late = Find(Feature.Pallets, 1450, 0, 1, Lots, slots).Pickup.Value;
            Assert.AreEqual(1450L, late.StartMinute);
            Assert.AreEqual(3L, late.StopMinutes);
        }

        [Test]
        public void NeverSplicesWindows()
        {
            var slots = new[] { ("A", 1442L, 1449L), ("B", 1449L, 1450L) };
            var result = Find(Feature.Pallets, 1442, 2, 2, Lots, slots);
            Assert.AreEqual(Outcome.NoWindow, result.Status);
            Assert.IsNull(result.Pickup);
            Assert.AreEqual(Outcome.NoWindow,
                Find(Feature.Pallets, 0, 0, 1, Lots, System.Array.Empty<(string,long,long)>()).Status);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndInputsStayOrdered()
        {
            var slots = new[] { ("a", 1440L, 1460L), ("Z", 1400L, 1441L), ("Z", 1442L, 1450L) };
            var lots = new[] { Lots[1], Lots[0] };
            var first = Find(Feature.Pallets, 0, 2, 2, lots, slots);
            Assert.AreEqual("Z", first.Pickup.Value.RampId);
            Assert.AreEqual(first, Find(Feature.Pallets, 0, 2, 2, lots, slots));
            Assert.AreEqual(("a", 1440L, 1460L), slots[0]);
            Assert.AreEqual(Lots[1], lots[0]);
            System.Array.Reverse(slots);
            Assert.AreEqual(first, Find(Feature.Pallets, 0, 2, 2, lots, slots));
        }

        [Test]
        public void CargoFitGatesScheduling()
        {
            void Blocked(Feature? declared, Verdict expected)
            {
                var result = Find(declared, 1439, 2, 2, Lots, Slots);
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(Outcome.NotEvaluated, result.Status);
                Assert.IsNull(result.Pickup);
            }
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidCandidate()
        {
            void Invalid((string, long, long)[] lots, (string, long, long)[] slots,
                long arrival = 0, long setup = 0, long rate = 1)
            {
                var result = Find(Feature.Pallets, arrival, setup, rate, lots, slots);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Pickup);
            }
            Invalid(null, Slots);
            Invalid(Lots, null);
            Invalid(System.Array.Empty<(string,long,long)>(), Slots);
            Invalid(Lots, Slots, arrival: -1);
            Invalid(Lots, Slots, setup: -1);
            Invalid(Lots, Slots, rate: 0);
            Invalid(new[] { (" ", 0L, 1L) }, Slots);
            Invalid(new[] { ("P", -1L, 1L) }, Slots);
            Invalid(new[] { ("P", 0L, 0L) }, Slots);
            Invalid(new[] { Lots[0], ("P", 1L, 1L) }, Slots);
            Invalid(Lots, new[] { Slots[0], Slots[0] });
            Invalid(Lots, new[] { Slots[0], (" R", 0L, 1L) });
            Invalid(Lots, new[] { ("R", -1L, 1L) });
            Invalid(Lots, new[] { ("R", 1L, 1L) });
            Invalid(Lots, new[] { ("R", 2L, 1L) });
            Invalid(Lots, Slots, rate: long.MaxValue);
            Invalid(Lots, Slots, setup: long.MaxValue - 2);
        }

        [Test]
        public void LastRepresentableMinuteDoesNotWrap()
        {
            const long end = long.MaxValue;
            var slots = new[] { ("R", end - 3, end) };
            Assert.AreEqual(end, Find(Feature.Pallets, 0, 0, 1, Lots, slots).Pickup.Value.EndMinute);
            Assert.AreEqual(Outcome.NoWindow, Find(Feature.Pallets, end - 2, 0, 1, Lots, slots).Status);
        }
    }
}
