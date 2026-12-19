using System;
using Game.Gameplay;
using NUnit.Framework;
using Run = Game.Gameplay.ShuttleReserveRun;
using M = Game.Gameplay.ShuttleReserveRun.Move;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public sealed class B9613Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalRunReportsFirstShortageAndMinimalExtraStock()
        {
            var consumption = new[] { new M("c1", 30, 5), new M("c2", 90, 10), new M("c3", 150, 6), new M("c4", 240, 15) };
            var deliveries = new[] { new M("d1", 60, 8), new M("d2", 180, 20) };
            var result = Run.Calculate(Pallets, 12, consumption, deliveries);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Result.HasValue);
            // m30: 7, m60: 15, m90: 5, m150: -1 (shortage), m180: 19, m240: 4; minimum -1.
            Assert.AreEqual(150L, result.Result.Value.FirstShortageMinute);
            Assert.AreEqual(1L, result.Result.Value.ShortageTubes);
            Assert.AreEqual(1L, result.Result.Value.MinimalExtraInitialStock);
        }

        [Test]
        public void LaterDeliveryDoesNotRemoveEarlierGap()
        {
            var consumption = new[] { new M("c", 10, 5) };
            var deliveries = new[] { new M("d", 20, 10) };
            var result = Run.Calculate(Pallets, 0, consumption, deliveries);
            Assert.AreEqual(10L, result.Result.Value.FirstShortageMinute);
            Assert.AreEqual(5L, result.Result.Value.ShortageTubes);
            Assert.AreEqual(5L, result.Result.Value.MinimalExtraInitialStock);
        }

        [Test]
        public void DeliveryIsBookedBeforeConsumptionAtTheSameMinute()
        {
            var balanced = Run.Calculate(Pallets, 0,
                new[] { new M("c", 10, 5) }, new[] { new M("d", 10, 5) });
            Assert.AreEqual(-1L, balanced.Result.Value.FirstShortageMinute);
            Assert.AreEqual(0L, balanced.Result.Value.ShortageTubes);
            Assert.AreEqual(0L, balanced.Result.Value.MinimalExtraInitialStock);

            var shortByOne = Run.Calculate(Pallets, 0,
                new[] { new M("b", 10, 6), new M("a", 10, 1) }, new[] { new M("d", 10, 6) });
            Assert.AreEqual(10L, shortByOne.Result.Value.FirstShortageMinute);
            Assert.AreEqual(1L, shortByOne.Result.Value.ShortageTubes);
            Assert.AreEqual(1L, shortByOne.Result.Value.MinimalExtraInitialStock);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Run.Calculate(null, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Result.HasValue);
            var unknownBit = Run.Calculate((CargoFit.Feature)8, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Status);
            Assert.IsFalse(unknownBit.Result.HasValue);
            var rejected = Run.Calculate(CargoFit.Feature.None, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsFalse(rejected.Result.HasValue);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<M>();
            Assert.Throws<ArgumentNullException>(() => Run.Calculate(Pallets, 0, null, empty));
            Assert.Throws<ArgumentNullException>(() => Run.Calculate(Pallets, 0, empty, null));
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, -1, empty, empty));
            var c = new M("c", 0, 1);
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, 0, new[] { c, c }, empty));
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, 0, new[] { new M(" ", 0, 1) }, empty));
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, 0, new[] { new M("c", -1, 1) }, empty));
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, 0, new[] { new M("c", 0, 0) }, empty));
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, 0, new[] { new M("c", 0, -3) }, empty));
            var d = new M("d", 0, 1);
            Assert.Throws<ArgumentException>(() => Run.Calculate(Pallets, 0, empty, new[] { d, d }));
        }

        [Test]
        public void RejectsOverflowOfTheBalance()
        {
            Assert.Throws<OverflowException>(() => Run.Calculate(Pallets, long.MaxValue,
                Array.Empty<M>(), new[] { new M("d", 0, 1) }));
            Assert.Throws<OverflowException>(() => Run.Calculate(Pallets, 0,
                new[] { new M("a", 0, long.MaxValue), new M("b", 1, long.MaxValue) }, Array.Empty<M>()));
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var consumption = new[] { new M("c2", 90, 20), new M("c1", 30, 5) };
            var deliveries = new[] { new M("d1", 60, 8) };
            var originalConsumption = consumption.Clone();
            var originalDeliveries = deliveries.Clone();
            var first = Run.Calculate(Pallets, 12, consumption, deliveries);
            var second = Run.Calculate(Pallets, 12, consumption, deliveries);
            // m30: 7, m60: 15, m90: -5.
            Assert.AreEqual(90L, first.Result.Value.FirstShortageMinute);
            Assert.AreEqual(5L, first.Result.Value.ShortageTubes);
            Assert.AreEqual(5L, first.Result.Value.MinimalExtraInitialStock);
            Assert.AreEqual(first.Result, second.Result);
            Assert.AreEqual(originalConsumption, consumption);
            Assert.AreEqual(originalDeliveries, deliveries);
        }
    }
}
