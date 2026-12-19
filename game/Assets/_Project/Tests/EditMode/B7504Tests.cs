using System;
using Game.Gameplay;
using NUnit.Framework;
using Dial = Game.Gameplay.ClockDialSlots.Dial;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic dimensions in mm.
    public sealed class B7504Tests
    {
        [Test]
        public void StopsAtFirstRefusalWithoutChargingForIt()
        {
            var dials = new[] { new Dial("Z", 20), new Dial("A", 30), new Dial("B", 16), new Dial("C", 1) };
            var original = (Dial[])dials.Clone();
            var result = ClockDialSlots.Fit(Feature.Pallets | Feature.LooseBulk, 80, 5, 3, dials);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual((2, 17), result.Load);
            Assert.AreEqual(result, ClockDialSlots.Fit(Feature.Pallets | Feature.LooseBulk, 80, 5, 3, dials));
            Assert.AreEqual(original, dials);
        }

        [Test]
        public void EmptyRackReservesBothGuards()
        {
            Assert.AreEqual((0, 40), ClockDialSlots.Fit(Feature.Pallets, 50, 5, 3, Array.Empty<Dial>()).Load);
            Assert.AreEqual((0, 0), ClockDialSlots.Fit(Feature.Pallets, 10, 5, 3, Array.Empty<Dial>()).Load);
        }

        [Test]
        public void FirstDialCanBeRefusedOrFitExactly()
        {
            var dials = new[] { new Dial("A", 20), new Dial("B", 1) };
            Assert.AreEqual((0, 19), ClockDialSlots.Fit(Feature.Pallets, 29, 5, 7, dials).Load);
            Assert.AreEqual((1, 0), ClockDialSlots.Fit(Feature.Pallets, 30, 5, 7, dials).Load);
        }

        [Test]
        public void ThreeDialsNeedExactlyTwoSpacers()
        {
            var dials = new[] { new Dial("a", 10), new Dial("A", 20), new Dial("b", 30) };
            Assert.AreEqual((3, 0), ClockDialSlots.Fit(Feature.Pallets, 76, 5, 3, dials).Load);
            Assert.AreEqual((2, 32), ClockDialSlots.Fit(Feature.Pallets, 75, 5, 3, dials).Load);
            Assert.AreEqual((3, 0), ClockDialSlots.Fit(Feature.Pallets, 60, 0, 0, dials).Load);
        }

        [Test]
        public void LargeGuardsOrSpacersCannotWrap()
        {
            var dials = new[] { new Dial("X", 1), new Dial("Y", int.MaxValue) };
            var result = ClockDialSlots.Fit(Feature.Pallets, int.MaxValue, int.MaxValue, 0, dials);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsNull(result.Load);
            Assert.AreEqual((1, int.MaxValue - 1),
                ClockDialSlots.Fit(Feature.Pallets, int.MaxValue, 0, int.MaxValue, dials).Load);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            CheckGate(null, Verdict.Unknown);
            CheckGate((Feature)8 | Feature.Pallets, Verdict.Unknown);
            CheckGate(Feature.None, Verdict.Incompatible);
            CheckGate(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckGate(Feature? declared, Verdict expected)
        {
            var result = ClockDialSlots.Fit(declared, -1, -1, -1, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Load);
        }

        [Test]
        public void RejectsInvalidRackOrMissingList()
        {
            var empty = Array.Empty<Dial>();
            Assert.Throws<ArgumentNullException>(() => ClockDialSlots.Fit(Feature.Pallets, 1, 0, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockDialSlots.Fit(Feature.Pallets, 0, 0, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockDialSlots.Fit(Feature.Pallets, 1, -1, 0, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockDialSlots.Fit(Feature.Pallets, 1, 0, -1, empty));
        }

        [Test]
        public void ValidatesEvenAfterRefusal()
        {
            void Fit(Dial next) => ClockDialSlots.Fit(Feature.Pallets, 10, 0, 1,
                new[] { new Dial("A", 11), next });
            Assert.Throws<ArgumentException>(() => Fit(new Dial(null, 1)));
            Assert.Throws<ArgumentException>(() => Fit(new Dial(" ", 1)));
            Assert.Throws<ArgumentException>(() => Fit(new Dial("A", 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fit(new Dial("B", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fit(new Dial("B", -1)));
        }
    }
}
