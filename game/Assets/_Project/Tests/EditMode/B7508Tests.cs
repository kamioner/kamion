using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialCrew;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic schedules in simulation minutes.
    public sealed class B7508Tests
    {
        const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        static Person Full(string id) => new Person(id, new[] { new Window(0, long.MaxValue) });

        [Test]
        public void EarliestMergedSlotIsRepeatableAndLeavesInputIntact()
        {
            var shifts = new[] { new Window(20, 40), new Window(5, 10), new Window(0, 6),
                new Window(1, 2), new Window(10, 15) };
            var original = (Window[])shifts.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Find(Load | CargoFit.Feature.Refrigeration, new Person("d", shifts),
                    new Person("D", new[] { new Window(3, 30) }), Full("h"), 12);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Scheduled, result.Status);
                Assert.AreEqual(new Window(3, 15), result.Slot);
                CollectionAssert.AreEqual(original, shifts);
            }
        }

        [Test]
        public void PairwiseMeetingsDoNotMakeATriple()
        {
            var result = Find(Load, new Person("d", new[] { new Window(0, 10) }),
                new Person("c", new[] { new Window(5, 15) }),
                new Person("h", new[] { new Window(0, 5), new Window(10, 15) }), 5);
            Assert.AreEqual(Outcome.Unavailable, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void SkipsShortWindowAndPreservesGap()
        {
            var host = new Person("h", new[] { new Window(0, 4), new Window(5, 20) });
            Assert.AreEqual(new Window(5, 10), Find(Load, Full("d"), Full("c"), host, 5).Slot);
        }

        [Test]
        public void EmptyCalendarIsUnavailable()
        {
            Assert.AreEqual(Outcome.Unavailable,
                Find(Load, Full("d"), Full("c"), new Person("h", new Window[0]), 1).Status);
        }

        [Test]
        public void ChecksRemainingTimeBeforeAddingDuration()
        {
            var last = new Window(long.MaxValue - 1, long.MaxValue);
            var host = new Person("h", new[] { last });
            Assert.AreEqual(last, Find(Load, Full("d"), Full("c"), host, 1).Slot);
            Assert.AreEqual(Outcome.Unavailable, Find(Load, Full("d"), Full("c"), host, 2).Status);
        }

        [Test]
        public void RejectsInvalidPeopleTimesAndDurations()
        {
            void Invalid(Person host, long minutes = 1)
            {
                var result = Find(Load, Full("d"), Full("c"), host, minutes);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Slot);
            }
            Invalid(Full(" "));
            Invalid(Full(null));
            Invalid(Full("d"));
            Invalid(new Person("h", null));
            Invalid(new Person("h", new[] { new Window(-1, 2) }));
            Invalid(new Person("h", new[] { new Window(0, 5), new Window(6, 6) }));
            Invalid(new Person("h", new[] { new Window(7, 6) }));
            Invalid(Full("h"), 0);
            Invalid(Full("h"), -1);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Find(declared, default, default, default, 0);
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Slot);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128 | Load, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }
    }
}
