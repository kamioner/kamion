using System;
using Game.Gameplay;
using NUnit.Framework;
using Show = Game.Gameplay.CinemaPickup.Screening;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example minutes are WORKING_VALUE.
    public class B6513Tests
    {
        private static Show[] ProgramFor(long delay) => new[]
        {
            new Show("z", 1320, 1380),
            new Show("A", 1380 + delay, 1440 + delay)
        };

        [TestCase(0, 1430, 1450, 20, 1465, true)]
        [TestCase(1, 1430, 1451, 21, 1466, false)]
        [TestCase(0, 1450, 1450, 0, 1465, true)]
        [TestCase(0, 1465, 1465, 0, 1480, false)]
        public void GateAndWait(int delay, int arrival, int start, int wait, int end, bool fits)
        {
            var result = CinemaPickup.Plan(ProgramFor(delay), 10, arrival, 15, 1465,
                Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var pickup = result.Operation.Value;
            Assert.AreEqual(start, pickup.StartMinute);
            Assert.AreEqual(wait, pickup.WaitMinutes);
            Assert.AreEqual(end, pickup.EndMinute);
            Assert.AreEqual(fits, pickup.FitsGate);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void NoOperationWithoutPallets(Feature? declared, Verdict expected)
        {
            var result = CinemaPickup.Plan(ProgramFor(0), 10, 1430, 15, 1465, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Operation);
        }

        [Test]
        public void RepeatableWithoutSortingInput()
        {
            var shows = ProgramFor(0);
            var first = Plan(shows);
            Assert.AreEqual(Plan(ProgramFor(0)), first);
            Assert.AreEqual(first, Plan(shows));
            CollectionAssert.AreEqual(ProgramFor(0), shows);
        }

        private static CinemaPickup.Pickup Plan(Show[] shows, long teardown = 0,
            long arrival = 0, long loading = 1, long close = long.MaxValue)
            => CinemaPickup.Plan(shows, teardown, arrival, loading, close, Feature.Pallets).Operation.Value;

        [Test]
        public void RejectsInvalidSchedule()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(null));
            Assert.Throws<ArgumentException>(() => Plan(Array.Empty<Show>()));
            Assert.Throws<ArgumentException>(() => Plan(new[] { new Show("a", -1, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(new[] { new Show("a", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(new[] { new Show("a", 2, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(new[] { new Show("a", 0, 2), new Show("b", 1, 3) }));
            Assert.Throws<ArgumentException>(() => Plan(new[] { new Show("a", 2, 3), new Show("b", 0, 2) }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" a")]
        [TestCase("a")]
        public void RejectsInvalidOrDuplicateId(string id)
        {
            Assert.Throws<ArgumentException>(() => Plan(new[] { new Show("a", 0, 1), new Show(id, 1, 2) }));
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            var shows = ProgramFor(0);
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(shows, teardown: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(shows, arrival: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(shows, loading: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(shows, loading: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(shows, close: -1));
        }

        [Test]
        public void OrdinalIdsAndCheckedMinutes()
        {
            var shows = new[] { new Show("a", 0, 1), new Show("A", 1, long.MaxValue - 1) };
            Assert.AreEqual(long.MaxValue, Plan(shows).EndMinute);
            Assert.IsTrue(Plan(shows).FitsGate);
            Assert.Throws<OverflowException>(() => Plan(shows, teardown: 2));
            Assert.Throws<OverflowException>(() => Plan(shows, loading: 2));
            Assert.Throws<OverflowException>(() => Plan(shows, arrival: long.MaxValue));
        }
    }
}
