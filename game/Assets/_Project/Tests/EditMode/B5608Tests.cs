using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandGateChoice;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stadium approaches, mm / g / m.
    public class B5608Tests
    {
        static readonly Dimensions Rig = new Dimensions(2500, 4000, 16000);
        static readonly Dimensions Margin = new Dimensions(200, 100, 500);
        static readonly Dimensions Exact = new Dimensions(2700, 4100, 16500);
        const long Gross = 36000000;
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Result Run(params Gate[] gates) => Choose(Pallets, Rig, Margin, Gross, gates).Choice;

        [Test]
        public void ShortestFeasibleWithOrderedReasonsAndRepeatability()
        {
            var gates = new[]
            {
                new Gate("Z", new Dimensions(2699, 4099, 16499), Gross - 1, 1),
                new Gate("A", Exact, Gross, 80),
                new Gate("B", Exact, Gross, 40),
                new Gate("C", Exact, Gross - 1, 2)
            };
            var original = (Gate[])gates.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Choose(Pallets | CargoFit.Feature.Refrigeration, Rig, Margin, Gross, gates);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual("B", result.Choice.Selected.Value.Id);
                Assert.AreEqual(40L, result.Choice.Selected.Value.ApproachM);
                Assert.AreEqual(2, result.Choice.Rejected.Count);
                Assert.AreEqual(("Z", Reason.Width | Reason.Height | Reason.Length | Reason.GrossMass),
                    result.Choice.Rejected[0]);
                Assert.AreEqual(("C", Reason.GrossMass), result.Choice.Rejected[1]);
                for (int j = 0; j < gates.Length; j++) Assert.AreEqual(original[j], gates[j]);
            }
        }

        [Test]
        public void OrdinalTieAtZeroDistance()
        {
            var a = new Gate("a", Exact, Gross, 0);
            var z = new Gate("Z", Exact, Gross, 0);
            Assert.AreEqual("Z", Run(a, z).Selected.Value.Id);
            Assert.AreEqual("Z", Run(z, a).Selected.Value.Id);
            Assert.AreEqual(0, Run(a, z).Rejected.Count);
        }

        [Test]
        public void NoFeasibleGateAndEmptyList()
        {
            var result = Run(new Gate("W", new Dimensions(2699, 4100, 16500), Gross, 0),
                new Gate("H", new Dimensions(2700, 4099, 16500), Gross, 0),
                new Gate("L", new Dimensions(2700, 4100, 16499), Gross, 0));
            Assert.IsNull(result.Selected);
            Assert.AreEqual(("W", Reason.Width), result.Rejected[0]);
            Assert.AreEqual(("H", Reason.Height), result.Rejected[1]);
            Assert.AreEqual(("L", Reason.Length), result.Rejected[2]);
            Assert.IsNull(Run().Selected);
            Assert.AreEqual(0, Run().Rejected.Count);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Choose(null, default, default, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Choice);
            var invalid = Choose((CargoFit.Feature)128 | Pallets, default, default, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Choice);
            var missing = Choose(CargoFit.Feature.None, default, default, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Choice);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterZeroDistanceWinner()
        {
            var first = new Gate("A", Exact, Gross, 0);
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentException>(() => Run(default(Gate)));
            Assert.Throws<ArgumentException>(() => Run(new Gate(" ", Exact, Gross, 1)));
            Assert.Throws<ArgumentException>(() => Run(first, new Gate("A", Rig, Gross, 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Gate("A", default, Gross, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Gate("A", Exact, 0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Gate("A", Exact, Gross, -1)));
        }

        [Test]
        public void InvalidVehicleAndOverflow()
        {
            var gates = Array.Empty<Gate>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Pallets, default, Margin, Gross, gates));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Pallets, Rig, Margin, 0, gates));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Choose(Pallets, Rig, new Dimensions(0, -1, 0), Gross, gates));
            Assert.Throws<OverflowException>(() =>
                Choose(Pallets, Rig, new Dimensions(0, 0, long.MaxValue), Gross, gates));
            var max = new Gate("M", Rig, long.MaxValue, long.MaxValue);
            var result = Choose(Pallets, Rig, default, long.MaxValue, new[] { max });
            Assert.AreEqual("M", result.Choice.Selected.Value.Id);
        }
    }
}
