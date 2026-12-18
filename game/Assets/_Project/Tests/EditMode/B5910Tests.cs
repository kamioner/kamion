using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeBreakageTrace;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic carton IDs and declarations.
    public class B5910Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();
        private static readonly string[] A = { "A" };

        [Test]
        public void FirstDetectionWinsAcrossThreeProtocols()
        {
            var trip = Evaluate(Pallets | CargoFit.Feature.Refrigeration,
                new[] { "A", "B", "C", "D" }, A, new[] { "B", "A" }, new[] { "C", "A", "B" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, trip.Status);
            var events = trip.Result.FirstDetections;
            Assert.AreEqual(3, events.Count);
            Assert.AreEqual(("A", Stage.Dispatch), (events[0].CartonId, events[0].Stage));
            Assert.AreEqual(("B", Stage.AfterTransport), (events[1].CartonId, events[1].Stage));
            Assert.AreEqual(("C", Stage.AfterCarryIn), (events[2].CartonId, events[2].Stage));
            Assert.AreEqual(0, trip.Result.Disappearances.Count);
        }

        [Test]
        public void ReappearanceDoesNotResetOriginOrEraseGap()
        {
            var report = Evaluate(Pallets, A, A, Empty, A).Result;
            Assert.AreEqual(1, report.FirstDetections.Count);
            Assert.AreEqual(Stage.Dispatch, report.FirstDetections[0].Stage);
            Assert.AreEqual(1, report.Disappearances.Count);
            Assert.AreEqual(Stage.AfterTransport, report.Disappearances[0].Stage);
        }

        [Test]
        public void PersistentAbsenceIsReportedOncePerTransition()
        {
            var gaps = Evaluate(Pallets, new[] { "A", "B" }, A, new[] { "B" }, Empty).Result.Disappearances;
            Assert.AreEqual(2, gaps.Count);
            Assert.AreEqual(("A", Stage.AfterTransport), (gaps[0].CartonId, gaps[0].Stage));
            Assert.AreEqual(("B", Stage.AfterCarryIn), (gaps[1].CartonId, gaps[1].Stage));
        }

        [Test]
        public void CleanDeliveryHasEmptyReport()
        {
            var report = Evaluate(Pallets, A, Empty, Empty, Empty).Result;
            Assert.AreEqual(0, report.FirstDetections.Count);
            Assert.AreEqual(0, report.Disappearances.Count);
        }

        [Test]
        public void OrdinalTiesAreRepeatableWithoutSortingInputs()
        {
            var ids = new[] { "a", "Z" };
            for (int run = 0; run < 2; run++)
            {
                var report = Evaluate(Pallets, ids, Empty, ids, Empty).Result;
                Assert.AreEqual("Z", report.FirstDetections[0].CartonId);
                Assert.AreEqual("a", report.FirstDetections[1].CartonId);
                Assert.AreEqual("Z", report.Disappearances[0].CartonId);
                Assert.AreEqual("a", report.Disappearances[1].CartonId);
                Assert.AreEqual("a", ids[0]);
                Assert.AreEqual("Z", ids[1]);
            }
        }

        [Test]
        public void UnknownDeclarationSkipsValidation()
        {
            var trip = Evaluate(null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, trip.Status);
            Assert.IsNull(trip.Result);
            var bits = Evaluate((CargoFit.Feature)(-1), A, Empty, Empty, Empty);
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Status);
            Assert.IsNull(bits.Result);
        }

        [Test]
        public void ExplicitLackOfPalletsBlocksOperation()
        {
            var trip = Evaluate(CargoFit.Feature.None, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, trip.Status);
            Assert.IsNull(trip.Result);
        }

        [Test]
        public void ForeignIdAtAnyStageIsInvalid()
        {
            var foreign = new[] { "a" };
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, A, foreign, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, A, A, foreign, Empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, A, A, A, foreign));
        }

        [Test]
        public void DuplicateDefinitionsAreInvalidWithinOneSet()
        {
            var twice = new[] { "A", "A" };
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, twice, Empty, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, A, A, twice, A));
        }

        [Test]
        public void RequireManifestAndAllProtocols()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, Empty, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Empty, Empty, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, A, null, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, A, Empty, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, A, Empty, Empty, null));
        }

        [Test]
        public void RejectMissingIds()
        {
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new string[] { null }, Empty, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, A, new[] { "" }, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, A, Empty, Empty, new[] { " " }));
        }
    }
}
