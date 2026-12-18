using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoReserve;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example energies, rates and times.
    public sealed class B6210Tests
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void ChargeCapsThenDrainEndsExactlyAtReserve()
        {
            var route = new[] { new Segment("A", 1438, 1441, 15), new Segment("a", 1441, 1445, -20) };
            var copy = (Segment[])route.Clone();
            var result = Evaluate(Both, 100, 80, 20, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(20, result.RemainingWh);
            Assert.IsNull(result.FirstBelowMinute);
            Assert.AreEqual(result, Evaluate(Both, 100, 80, 20, route));
            Assert.AreEqual(copy, route);
        }

        [Test]
        public void StopsAfterFirstUnsafeMinuteEvenWithRechargeAhead()
        {
            var result = Evaluate(Both, 100, 60, 20, new[] {
                new Segment("run", 1439, 1448, -10), new Segment("plug", 1448, 1450, 100) });
            Assert.AreEqual(Outcome.BelowReserve, result.Status);
            Assert.AreEqual(1444, result.FirstBelowMinute);
            Assert.AreEqual("run", result.FailedSegmentId);
            Assert.AreEqual(10, result.RemainingWh);
        }

        [Test]
        public void CrossingOnLastMinuteBelongsToDrainingSegment()
        {
            var result = Evaluate(Both, 50, 37, 20, new[] {
                new Segment("z", 10, 12, -9), new Segment("a", 12, 13, 30) });
            Assert.AreEqual(12, result.FirstBelowMinute);
            Assert.AreEqual("z", result.FailedSegmentId);
            Assert.AreEqual(19, result.RemainingWh);
        }

        [Test]
        public void LowAtDepartureHasNoElapsedMinute()
        {
            var result = Evaluate(Both, 50, 19, 20, new[] { new Segment("plug", 1, 2, 20) });
            Assert.AreEqual(Outcome.BelowReserve, result.Status);
            Assert.IsNull(result.FirstBelowMinute);
            Assert.AreEqual(19, result.RemainingWh);
        }

        [Test]
        public void ExtremeRatesAndMinutesDoNotWrap()
        {
            const int max = int.MaxValue;
            var result = Evaluate(Both, max, 1, 1, new[] {
                new Segment("charge", 0, max - 1, max), new Segment("drain", max - 1, max, int.MinValue) });
            Assert.AreEqual(max, result.FirstBelowMinute);
            Assert.AreEqual(0, result.RemainingWh);
            var exact = Evaluate(Both, max, max, 0, new[] { new Segment("run", 0, max, -1) });
            Assert.AreEqual(Outcome.Completed, exact.Status);
            Assert.AreEqual(0, exact.RemainingWh);
        }

        [Test]
        public void RejectsInvalidEnergyBounds()
        {
            var route = new[] { new Segment("a", 0, 1, 0) };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, 0, 0, 0, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, 10, -1, 0, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, 10, 11, 0, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, 10, 1, -1, route).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Both, 10, 1, 11, route).Status);
        }

        [Test]
        public void RejectsBadIdsAndIntervalsBeforeSimulation()
        {
            void Invalid(params Segment[] route)
            {
                var result = Evaluate(Both, 10, 5, 5, route);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.RemainingWh);
            }

            var first = new Segment("a", 0, 2, -1);
            Invalid(null);
            Invalid();
            Invalid(new Segment(null, 0, 1, 1));
            Invalid(new Segment(" ", 0, 1, 1));
            Invalid(new Segment("a", -1, 1, 1));
            Invalid(new Segment("a", 1, 1, 1));
            Invalid(new Segment("a", 2, 1, 1));
            Invalid(first, new Segment("a", 2, 3, 1));
            Invalid(first, new Segment("b", 1, 3, 1));
            Invalid(first, new Segment("b", 3, 4, 1));
        }

        static void Skipped(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Evaluate(declared, 0, -1, -1, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Skipped, result.Status);
            Assert.IsNull(result.RemainingWh);
            Assert.IsNull(result.FirstBelowMinute);
        }

        [Test] public void MissingDeclaration() => Skipped(null, CargoFit.Verdict.Unknown);
        [Test] public void PalletsOnly() => Skipped(CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible);
        [Test] public void CoolingOnly() => Skipped(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
    }
}
