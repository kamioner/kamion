using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandleLayers;

namespace Game.Tests.EditMode
{
    public class B4804Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // WORKING_VALUE: sample trip, dimensions in mm and masses in g.
        static Trip Sample() => new Trip
        {
            PalletHeightMm = 100, TareG = 500,
            SeparatorHeightMm = 5, SeparatorMassG = 20,
            MaxHeightMm = 255, MaxMassG = 820,
            Layers = new[] { new Layer("A", 100, 200), new Layer("z", 50, 100), new Layer("a", 1, 1) },
            BottomUp = new[] { "z", "A", "a" }
        };

        [TestCase(255, 820, Stop.Height | Stop.Mass)]
        [TestCase(255, 841, Stop.Height)]
        [TestCase(261, 820, Stop.Mass)]
        [TestCase(261, 841, Stop.None)]
        public void ChecksBothLimitsAndCountsOnlyInternalSeparators(int mm, int grams, Stop expected)
        {
            var trip = Sample();
            trip.MaxHeightMm = mm;
            trip.MaxMassG = grams;
            var answer = Calculate(Pallets | CargoFit.Feature.Refrigeration, trip);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Verdict);
            var load = answer.Result;
            Assert.IsTrue(load.PalletFits);
            Assert.AreEqual(expected, load.Reasons);
            bool all = expected == Stop.None;
            CollectionAssert.AreEqual(all ? new[] { "z", "A", "a" } : new[] { "z", "A" }, load.Prefix);
            Assert.AreEqual(all ? 261 : 255, load.HeightMm);
            Assert.AreEqual(all ? 841 : 820, load.MassG);
            CollectionAssert.AreEqual(new[] { "z", "A", "a" }, trip.BottomUp);
            Assert.AreEqual("A", trip.Layers[0].Id);
        }

        [Test]
        public void CannotSkipMiddleLayerEvenIfLastWouldFit()
        {
            var trip = Sample();
            trip.MaxMassG = 819;
            var load = Calculate(Pallets, trip).Result;
            CollectionAssert.AreEqual(new[] { "z" }, load.Prefix);
            Assert.AreEqual(150, load.HeightMm);
            Assert.AreEqual(600, load.MassG);
            Assert.AreEqual(Stop.Mass, load.Reasons);
        }

        [TestCase(99, 499, false, Stop.Height | Stop.Mass)]
        [TestCase(100, 500, true, Stop.Height | Stop.Mass)]
        public void EmptyPrefixReportsPalletFit(int mm, int grams, bool fits, Stop reasons)
        {
            var trip = Sample();
            trip.MaxHeightMm = mm;
            trip.MaxMassG = grams;
            var load = Calculate(Pallets, trip).Result;
            Assert.IsEmpty(load.Prefix);
            Assert.AreEqual(fits, load.PalletFits);
            Assert.AreEqual(reasons, load.Reasons);
            Assert.AreEqual(100, load.HeightMm);
            Assert.AreEqual(500, load.MassG);
        }

        [Test]
        public void EmptyOrderHasNoSeparator()
        {
            var trip = Sample();
            trip.BottomUp = Array.Empty<string>();
            var load = Calculate(Pallets, trip).Result;
            Assert.IsEmpty(load.Prefix);
            Assert.AreEqual(Stop.None, load.Reasons);
            Assert.AreEqual(100, load.HeightMm);
            Assert.AreEqual(500, load.MassG);
        }

        [Test]
        public void GatePrecedesCalculation()
        {
            var unknown = Calculate(null, null);
            var incompatible = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Result);
        }

        [TestCase(" ")]
        [TestCase("missing")]
        [TestCase("z")]
        public void ValidatesReferencesEvenAfterStop(string id)
        {
            var trip = Sample();
            trip.MaxMassG = 500;
            trip.BottomUp = new[] { "z", id };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, trip));
        }

        [Test]
        public void RejectsInvalidDefinitionsAndRanges()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null));
            var trip = Sample();
            foreach (var bad in new[] { new Layer("", 1, 1), new Layer("z", 1, 1),
                                       new Layer("x", 0, 1), new Layer("x", 1, -1) })
            {
                trip.Layers = new[] { new Layer("z", 1, 1), bad };
                trip.BottomUp = new[] { "z" };
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, trip));
            }
            trip = Sample();
            trip.SeparatorMassG = -1;
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, trip));
            trip = Sample();
            trip.MaxHeightMm = 0;
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, trip));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RejectsOverflowInSeparator(bool height)
        {
            var trip = Sample();
            if (height) trip.SeparatorHeightMm = long.MaxValue;
            else trip.SeparatorMassG = long.MaxValue;
            Assert.Throws<OverflowException>(() => Calculate(Pallets, trip));
        }
    }
}
