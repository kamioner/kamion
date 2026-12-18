using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandBufferPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic storage plans and capacities.
    public class B5609Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FirstExcessPrecedesRepeatedPeakAcrossMidnight()
        {
            var input = new[] {
                new Storage("b", 1440, 1445, 2), new Storage("a", 1438, 1450, 3),
                new Storage("A", 1442, 1443, 1), new Storage("c", 1444, 1445, 1)
            };
            var original = (Storage[])input.Clone();
            var first = Calculate(Pallets | CargoFit.Feature.Refrigeration, 4, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(6L, first.Measurement.Value.PeakPlaces);
            Assert.AreEqual(1442L, first.Measurement.Value.FirstPeakMinute);
            Assert.AreEqual(1440L, first.Measurement.Value.FirstExcessMinute);
            Assert.AreEqual(first, Calculate(Pallets | CargoFit.Feature.Refrigeration, 4, input));
            Assert.AreEqual(original, input);
        }

        [Test]
        public void FullExchangeAtCapacity()
        {
            var result = Calculate(Pallets, long.MaxValue, new[] {
                new Storage("a", 1, long.MaxValue, long.MaxValue),
                new Storage("z", 0, 1, long.MaxValue)
            }).Measurement.Value;
            Assert.AreEqual(long.MaxValue, result.PeakPlaces);
            Assert.AreEqual(0L, result.FirstPeakMinute);
            Assert.IsNull(result.FirstExcessMinute);
        }

        [Test]
        public void EmptyYard()
        {
            var result = Calculate(Pallets, 0, Array.Empty<Storage>()).Measurement.Value;
            Assert.AreEqual(0L, result.PeakPlaces);
            Assert.IsNull(result.FirstPeakMinute);
            Assert.IsNull(result.FirstExcessMinute);
        }

        [Test]
        public void ZeroCapacityReportsExcess()
        {
            var result = Calculate(Pallets, 0, new[] { new Storage("x", 0, 1, 1) });
            Assert.AreEqual(0L, result.Measurement.Value.FirstExcessMinute);
        }

        [Test]
        public void FitBeforeValidation()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckBlocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Calculate(declared, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Measurement);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var x = new Storage("x", 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, new[] { x }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, new[] { x, new Storage("x", 1, 2, 1) }));
            foreach (string id in new[] { null, "", " " })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, new[] { new Storage(id, 0, 1, 1) }));
            foreach (var bad in new[] {
                new Storage("x", -1, 1, 1), new Storage("x", 1, 1, 1),
                new Storage("x", 2, 1, 1), new Storage("x", 0, 1, 0), new Storage("x", 0, 1, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, new[] { bad }));
        }

        [Test]
        public void OverlappingPlacesOverflow()
        {
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, new[] {
                new Storage("a", 0, 2, long.MaxValue), new Storage("b", 1, 2, 1)
            }));
        }
    }
}
