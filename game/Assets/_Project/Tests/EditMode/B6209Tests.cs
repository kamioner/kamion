using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoExposure;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trips, temperatures and budgets.
    public sealed class B6209Tests
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void ClipsPerBatchAcrossMidnightAndRepeatsWithoutMutation()
        {
            var loads = new[] { new Batch("a", 1438, 1446, -180, 5),
                new Batch("Z", 1438, 1446, -180, 4), new Batch("B", 1440, 1445, -170, 0) };
            var samples = new[] { new Reading(1443, 1450, -170), new Reading(1430, 1440, -179),
                new Reading(1440, 1443, -180) };
            for (int pass = 0; pass < 2; pass++)
            {
                var report = Evaluate(Both, loads, samples);
                Assert.AreEqual(CargoFit.Verdict.Compatible, report.Fit);
                Assert.AreEqual(Status.Evaluated, report.State);
                Assert.AreEqual(3, report.Results.Count);
                Check(report.Results[0], "B", 0, 0, false);
                Check(report.Results[1], "Z", 5, 0, true);
                Check(report.Results[2], "a", 5, 0, false);
                Assert.AreEqual(pass == 0 ? "a" : "B", loads[0].Id);
                Assert.AreEqual(pass == 0 ? 1443L : 1440L, samples[0].From);
                Array.Reverse(loads);
                Array.Reverse(samples);
            }
        }

        static void Check(Exposure result, string id, long known, long missing, bool inspect)
        {
            Assert.AreEqual(id, result.Id);
            Assert.AreEqual(known, result.KnownMinutes);
            Assert.AreEqual(missing, result.MissingMinutes);
            Assert.AreEqual(missing > 0, result.MissingData);
            Assert.AreEqual(inspect, result.RequiresInspection);
        }

        [Test]
        public void GapsAtBothEndsAndInsidePreserveLowerBound()
        {
            var loads = new[] { new Batch("A", 10, 20, -180, 3), new Batch("B", 10, 20, -180, 2),
                new Batch("C", 11, 14, -180, 3) };
            var report = Evaluate(Both, loads, new[] { new Reading(0, 10, 1), new Reading(11, 14, -179),
                new Reading(15, 19, -181), new Reading(20, 21, 1) });
            Check(report.Results[0], "A", 3, 3, false);
            Check(report.Results[1], "B", 3, 3, true);
            Check(report.Results[2], "C", 3, 0, false);
            Check(Evaluate(Both, loads, Array.Empty<Reading>()).Results[0], "A", 0, 10, false);
        }

        [Test]
        public void FullAxisDoesNotWrap()
        {
            var loads = new[] { new Batch("A", 0, long.MaxValue, -1, long.MaxValue) };
            var samples = new[] { new Reading(0, 1, 0), new Reading(1, long.MaxValue, 0) };
            Check(Evaluate(Both, loads, samples).Results[0], "A", long.MaxValue, 0, false);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.Pallets, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var report = Evaluate(declared, null, null);
            Assert.AreEqual(expected, report.Fit);
            Assert.AreEqual(Status.Blocked, report.State);
            Assert.AreEqual(0, report.Results.Count);
        }

        [Test]
        public void RejectsInvalidBatchesAtomically()
        {
            var samples = Array.Empty<Reading>();
            Invalid(null, samples);
            Invalid(Array.Empty<Batch>(), samples);
            foreach (var bad in new[] { default(Batch), new Batch(" ", 0, 2, 0, 0),
                new Batch("A", 0, 2, 0, 0), new Batch("B", -1, long.MaxValue, 0, 0),
                new Batch("B", 2, 2, 0, 0), new Batch("B", 3, 2, 0, 0),
                new Batch("B", 0, 2, -2732, 0), new Batch("B", 0, 2, 0, -1) })
                Invalid(new[] { new Batch("A", 0, 1, 0, 0), bad }, samples);
        }

        [Test]
        public void RejectsInvalidOrOverlappingReadingsEvenOutsideTrip()
        {
            var loads = new[] { new Batch("A", 0, 2, 0, 0) };
            Invalid(loads, null);
            Invalid(loads, new[] { new Reading(5, 7, 0), new Reading(4, 6, 0) });
            Invalid(loads, new[] { new Reading(-1, long.MaxValue, 0) });
            Invalid(loads, new[] { new Reading(1, 1, 0) });
            Invalid(loads, new[] { new Reading(2, 1, 0) });
            Invalid(loads, new[] { new Reading(0, 1, int.MinValue) });
        }

        static void Invalid(Batch[] batches, Reading[] readings)
        {
            var report = Evaluate(Both, batches, readings);
            Assert.AreEqual(Status.InvalidInput, report.State);
            Assert.AreEqual(0, report.Results.Count);
        }
    }
}
