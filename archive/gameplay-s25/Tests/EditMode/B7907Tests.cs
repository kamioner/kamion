using Game.Gameplay;
using NUnit.Framework;
using Gate = Game.Gameplay.PaneRescueGate.Gate;
using Status = Game.Gameplay.PaneRescueGate.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture dimensions in mm.
    public sealed class B7907Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static PaneRescueGate.Result Evaluate(params Gate[] gates)
        {
            var check = PaneRescueGate.Check(Pallets, 2600, 3900, 100, 50, gates);
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Fit);
            return check.Operation.Value;
        }

        static void Expect(PaneRescueGate.Result result, Status status, string id, int? dw, int? dh)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.GateId);
            Assert.AreEqual(dw, result.WidthShortfallMm);
            Assert.AreEqual(dh, result.HeightShortfallMm);
        }

        [Test]
        public void ClearIncludingExactBoundary()
        {
            Expect(Evaluate(new Gate("A", 3000, 4100), new Gate("a", 2800, 3950)),
                Status.Clear, null, 0, 0);
        }

        [Test]
        public void SecondGateNarrowerBeforeLargerDeficit()
        {
            var route = new[] { new Gate("M", 2800, 3950), new Gate("Z", 2799, 4000), new Gate("A", 1, 1) };
            var original = (Gate[])route.Clone();
            Expect(Evaluate(route), Status.Blocked, "Z", 1, 0);
            Expect(Evaluate(route), Status.Blocked, "Z", 1, 0);
            Assert.AreEqual(original, route);
        }

        [Test]
        public void BothDeficitsAndHeightOnly()
        {
            Expect(Evaluate(new Gate("X", 2700, 3920)), Status.Blocked, "X", 100, 30);
            Expect(Evaluate(new Gate("Y", 2900, 3949)), Status.Blocked, "Y", 0, 1);
        }

        [Test]
        public void MissingHeightStopsBeforeLaterGate()
        {
            Expect(Evaluate(new Gate("Z", 2800, null), new Gate("A", 1, 1)),
                Status.MissingMeasurement, "Z", 0, null);
            Expect(Evaluate(new Gate("B", null, 3950)), Status.MissingMeasurement, "B", null, 0);
            Expect(Evaluate(new Gate("C", null, null)), Status.MissingMeasurement, "C", null, null);
            Expect(Evaluate(new Gate("D", 2790, null)), Status.Blocked, "D", 10, null);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8 })
            {
                var check = PaneRescueGate.Check(feature, 0, 0, 0, 0, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, check.Fit);
                Assert.AreEqual(false, check.Operation.HasValue);
            }
            var empty = PaneRescueGate.Check(CargoFit.Feature.None, 0, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, empty.Fit);
            Assert.AreEqual(false, empty.Operation.HasValue);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterBlock()
        {
            foreach (var bad in new[] { default(Gate), new Gate(" ", 1, 1), new Gate(" X", 1, 1),
                new Gate("A", 2, 2), new Gate("B", 0, null), new Gate("C", null, -1) })
                Expect(Evaluate(new Gate("A", 1, 1), bad), Status.InvalidData, null, null, null);
            Expect(Evaluate(null), Status.InvalidData, null, null, null);
        }

        [Test]
        public void InvalidDimensionsAndOverflow()
        {
            var gates = new[] { new Gate("G", int.MaxValue, int.MaxValue) };
            void Invalid(int w, int h, int side, int top)
            {
                var check = PaneRescueGate.Check(Pallets, w, h, side, top, gates);
                Assert.AreEqual(Status.InvalidData, check.Operation.Value.Status);
            }
            Invalid(0, 1, 0, 0);
            Invalid(1, -1, 0, 0);
            Invalid(1, 1, -1, 0);
            Invalid(1, 1, 0, -1);
            Invalid(1, 1, int.MaxValue, 0);
            Invalid(int.MaxValue, 1, 1, 0);
            Invalid(1, int.MaxValue, 0, 1);
            var max = PaneRescueGate.Check(Pallets | CargoFit.Feature.Refrigeration,
                int.MaxValue, int.MaxValue, 0, 0, gates);
            Expect(max.Operation.Value, Status.Clear, null, 0, 0);
        }
    }
}
