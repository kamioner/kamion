using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SeedlingGateFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example dimensions and approach distances are in mm.
    public class B5808Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShortestConfirmedApproachIsRepeatable()
        {
            var gates = new[]
            {
                new Gate("closed", 3000, 4000, 0, false),
                new Gate("unknown", null, 4000, 1, true),
                new Gate("far", 3000, 4000, 9000, true),
                new Gate("a", 2700, 3850, 3000, true),
                new Gate("Z", 2700, 3850, 3000, true),
                new Gate("tight", 2699, 4000, 2, true)
            };
            var original = (Gate[])gates.Clone();
            for (int i = 0; i < 2; i++)
            {
                var fit = Check(Pallets | CargoFit.Feature.Refrigeration, 2500, 3800, 100, 50, gates);
                Assert.AreEqual(CargoFit.Verdict.Compatible, fit.Status);
                Assert.AreEqual(Outcome.Fits, fit.Result);
                Assert.AreEqual("Z", fit.Selected.Value.Id);
                Assert.AreEqual(3000L, fit.Selected.Value.ApproachMm);
                for (int j = 0; j < gates.Length; j++) Assert.AreEqual(original[j], gates[j]);
            }
        }

        [Test]
        public void ClearanceBoundaries()
        {
            Verify(Outcome.Fits, new Gate("A", 2700, 3850, 0, true));
            Verify(Outcome.TooTight, new Gate("A", 2699, 3850, 0, true));
            Verify(Outcome.TooTight, new Gate("A", 2700, 3849, 0, true));
            var exact = Check(Pallets, 1, 1, 0, 0, new[] { new Gate("A", 1, 1, long.MaxValue, true) });
            Assert.AreEqual(Outcome.Fits, exact.Result);
        }

        [Test]
        public void MissingMeasurementsAndClosedGates()
        {
            var narrow = new Gate("A", 2699, null, 0, true);
            Verify(Outcome.TooTight, narrow);
            Verify(Outcome.TooTight, new Gate("B", null, 3849, 0, true));
            Verify(Outcome.MissingMeasurement, narrow, new Gate("B", null, 3850, 0, true));
            Verify(Outcome.MissingMeasurement, new Gate("B", 2700, null, 0, true));
            Verify(Outcome.NoOpenGate, new Gate("C", null, null, 0, false));
            Verify(Outcome.NoOpenGate);
        }

        static void Verify(Outcome expected, params Gate[] gates)
        {
            var fit = Check(Pallets, 2500, 3800, 100, 50, gates);
            Assert.AreEqual(expected, fit.Result);
            Assert.AreEqual(expected == Outcome.Fits, fit.Selected.HasValue);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? features, CargoFit.Verdict expected)
        {
            var fit = Check(features, 0, 0, -1, -1, null);
            Assert.AreEqual(expected, fit.Status);
            Assert.IsNull(fit.Result);
            Assert.IsNull(fit.Selected);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterMatch()
        {
            var ok = new Gate("A", 1, 1, 0, true);
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 1, 1, 0, 0, null));
            foreach (string id in new[] { null, "", " ", "A" })
                Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 1, 0, 0,
                    new[] { ok, new Gate(id, 1, 1, 0, false) }));
            foreach (var bad in new[] { new Gate("B", 0, 1, 0, true),
                new Gate("B", 1, -1, 0, true), new Gate("B", 1, 1, -1, false) })
                Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, 0, 0, new[] { ok, bad }));
        }

        [Test]
        public void InvalidDimensionsAndOverflow()
        {
            var g = Array.Empty<Gate>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, 1, 0, 0, g));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, -1, 0, 0, g));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, -1, 0, g));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, 0, -1, g));
            Assert.Throws<OverflowException>(() => Check(Pallets, 1, 1, long.MaxValue, 0, g));
            Assert.Throws<OverflowException>(() => Check(Pallets, long.MaxValue, 1, 1, 0, g));
            Assert.Throws<OverflowException>(() => Check(Pallets, 1, long.MaxValue, 0, 1, g));
        }
    }
}
