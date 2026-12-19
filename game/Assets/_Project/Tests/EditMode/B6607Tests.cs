using System;
using Game.Gameplay;
using NUnit.Framework;
using Ban = Game.Gameplay.DomeBell.Ban;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic school timetable in simulation minutes.
    public class B6607Tests
    {
        [TestCase(0, 10, 10)]
        [TestCase(15, 5, 15)]
        [TestCase(20, 10, 45)]
        [TestCase(25, 10, 45)]
        [TestCase(45, 10, 45)]
        [TestCase(16, 11, 60)]
        [TestCase(60, 20, 60)]
        [TestCase(60, 21, null)]
        [TestCase(80, 1, null)]
        [TestCase(81, 1, null)]
        public void EarliestContinuousGap(int arrival, int duration, int? start)
        {
            var bans = new[] {
                new Ban("z", 35, 45), new Ban("a", 20, 30),
                new Ban("b", 25, 35), new Ban("c", 55, 60),
                new Ban("A", 20, 22), new Ban("early", 0, 10),
                new Ban("late", 80, 90)
            };
            var original = (Ban[])bans.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = DomeBell.Find(Feature.Pallets | Feature.LooseBulk, arrival, duration, 10, 80, bans);
                Assert.AreEqual(Verdict.Compatible, result.Status);
                Assert.AreEqual((long?)start, result.Unloading?.Start);
                Assert.AreEqual((long?)start - arrival, result.Unloading?.WaitMinutes);
                CollectionAssert.AreEqual(original, bans);
            }
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void CargoGate(Feature? declared, Verdict expected)
        {
            var result = DomeBell.Find(declared, 0, 1, 0, 2, Array.Empty<Ban>());
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Unloading);
        }

        [Test]
        public void MaximumMinute()
        {
            const long end = long.MaxValue;
            var exact = DomeBell.Find(Feature.Pallets, 0, 2, end - 2, end, Array.Empty<Ban>());
            Assert.AreEqual(end - 2, exact.Unloading?.WaitMinutes);
            Assert.IsNull(DomeBell.Find(Feature.Pallets, end - 2, 3, 0, end, Array.Empty<Ban>()).Unloading);
        }

        [TestCase(-1, 1, 0, 2)]
        [TestCase(0, 0, 0, 2)]
        [TestCase(0, -1, 0, 2)]
        [TestCase(0, 1, -1, 2)]
        [TestCase(0, 1, 2, 2)]
        [TestCase(0, 1, 3, 2)]
        public void InvalidRequest(int arrival, int duration, int opens, int closes)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DomeBell.Find(Feature.Pallets, arrival, duration, opens, closes, Array.Empty<Ban>()));
        }

        [Test]
        public void ValidateEvenAfterAnAvailableGap()
        {
            void Find(params Ban[] bans) => DomeBell.Find(Feature.Pallets, 0, 1, 0, 20, bans);
            Assert.Throws<ArgumentNullException>(() => Find(null));
            Assert.Throws<ArgumentException>(() => Find(default(Ban)));
            Assert.Throws<ArgumentException>(() => Find(new Ban(" ", 1, 2)));
            Assert.Throws<ArgumentException>(() => Find(new Ban("a", 2, 3), new Ban("a", 4, 5)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(new Ban("a", -1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(new Ban("a", 2, 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(new Ban("a", 3, 2)));
        }
    }
}
