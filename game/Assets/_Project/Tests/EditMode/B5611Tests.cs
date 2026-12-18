using System;
using Game.Gameplay;
using NUnit.Framework;
using Pause = Game.Gameplay.StandRainDelay.RainBreak;
using static Game.Gameplay.StandRainDelay;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B5611Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(10, 5, 15, 0)] // Finish exactly when rain starts.
        [TestCase(17, 5, 25, 3)] // Start inside.
        [TestCase(15, 5, 25, 5)]
        [TestCase(20, 5, 25, 0)]
        [TestCase(10, 6, 21, 5)]
        [TestCase(10, 4, 14, 0)]
        public void HalfOpen(long start, long work, long end, long lost)
        {
            var result = Calculate(Pallets, start, work, new[] { new Pause("rain", 15, 20) });
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Operation.Value.EndMinute, Is.EqualTo(end));
            Assert.That(result.Operation.Value.LostMinutes, Is.EqualTo(lost));
        }

        [Test]
        public void UnionExtendsAcrossMidnightWithoutReorderingInput()
        {
            var pauses = new[]
            {
                new Pause("later", 1451, 1454), new Pause("b", 1438, 1445),
                new Pause("a", 1438, 1442), new Pause("nested", 1440, 1441),
                new Pause("overlap", 1443, 1447), new Pause("touch", 1447, 1449)
            };
            var original = (Pause[])pauses.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, 1435, 6, pauses);
                Assert.That(result.Operation.Value.EndMinute, Is.EqualTo(1455L));
                Assert.That(result.Operation.Value.LostMinutes, Is.EqualTo(14L));
                Assert.That(pauses, Is.EqualTo(original));
            }
        }

        [Test]
        public void NoRainAllowsLargestFinish()
        {
            var result = Calculate(Pallets, long.MaxValue - 1, 1, Array.Empty<Pause>());
            Assert.That(result.Operation.Value.EndMinute, Is.EqualTo(long.MaxValue));
            Assert.That(result.Operation.Value.LostMinutes, Is.Zero);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void CargoFirst(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Calculate(declared, -1, 0, null);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Operation, Is.Null);
        }

        [TestCase(null, 2, 3)]
        [TestCase(" ", 2, 3)]
        [TestCase("x", -1, 3)]
        [TestCase("x", 2, 2)]
        [TestCase("x", 3, 2)]
        [TestCase("duplicate", 2, 3)]
        public void ValidateEvenAfterFinish(string id, long from, long to)
        {
            var pauses = new[] { new Pause("duplicate", 4, 5), new Pause(id, from, to) };
            Assert.Catch<ArgumentException>(() => Calculate(Pallets, 0, 1, pauses));
        }

        [Test]
        public void InvalidRequests()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, 1, Array.Empty<Pause>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, 0, Array.Empty<Pause>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, -1, Array.Empty<Pause>()));
        }

        [Test]
        public void NeverWrapFinish()
        {
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, 1, Array.Empty<Pause>()));
            var pauses = new[] { new Pause("a", 0, long.MaxValue) };
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, 1, pauses));
        }
    }
}
