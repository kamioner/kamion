using System;
using Game.Gameplay;
using NUnit.Framework;
using Section = Game.Gameplay.DetourPanels.Section;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic lengths in mm.
    public class B7001Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1, 1)]
        [TestCase(1000, 1)]
        [TestCase(1001, 2)]
        [TestCase(2800, 3)]
        [TestCase(2801, 4)]
        public void Coverage(int length, int expected)
        {
            var trip = DetourPanels.Calculate(Pallets, 1000, 100, new[] { new Section("A", length) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, trip.Status);
            Assert.AreEqual(expected, trip.Result.Total);
        }

        [Test]
        public void IndependentEndsAndRepeatableOrder()
        {
            var input = new[] { new Section("a", 1001), new Section("Z", 50) };
            for (int i = 0; i < 2; i++)
            {
                var plan = DetourPanels.Calculate(Pallets | CargoFit.Feature.Refrigeration,
                    1000, 100, input).Result;
                Assert.AreEqual(3L, plan.Total);
                Assert.AreEqual(("Z", 1L), plan.BySection[0]);
                Assert.AreEqual(("a", 2L), plan.BySection[1]);
                Assert.AreEqual("a", input[0].Id);
            }
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(4, CargoFit.Verdict.Incompatible)]
        public void Blocked(int? flags, CargoFit.Verdict expected)
        {
            var trip = DetourPanels.Calculate((CargoFit.Feature?)flags, 10, 0,
                new[] { new Section("A", 10) });
            Assert.AreEqual(expected, trip.Status);
            Assert.IsNull(trip.Result);
        }

        [TestCase(0, 0)]
        [TestCase(-1, 0)]
        [TestCase(10, -1)]
        [TestCase(10, 10)]
        [TestCase(10, 11)]
        public void InvalidDimensions(int panel, int overlap)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                DetourPanels.Calculate(Pallets, panel, overlap, new[] { new Section("A", 1) }));
        }

        [Test]
        public void InvalidSections()
        {
            void Run(params Section[] input) => DetourPanels.Calculate(Pallets, 10, 0, input);
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentException>(() => Run());
            Assert.Throws<ArgumentException>(() => Run(new Section(null, 1)));
            Assert.Throws<ArgumentException>(() => Run(new Section(" ", 1)));
            Assert.Throws<ArgumentException>(() => Run(new Section(" A", 1)));
            Assert.Throws<ArgumentException>(() => Run(new Section("A", 1), new Section("A", 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Section("A", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Section("A", -1)));
        }

        [Test]
        public void Int64Limits()
        {
            var max = new Section("A", long.MaxValue);
            Assert.AreEqual(long.MaxValue, DetourPanels.Calculate(Pallets, 1, 0, new[] { max }).Result.Total);
            Assert.AreEqual(2L, DetourPanels.Calculate(Pallets, long.MaxValue - 1, 0, new[] { max }).Result.Total);
            Assert.Throws<OverflowException>(() =>
                DetourPanels.Calculate(Pallets, 1, 0, new[] { max, new Section("B", 1) }));
        }
    }
}
