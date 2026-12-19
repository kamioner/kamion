using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Transfer = Game.Gameplay.DairyHaulTransfer;
using Request = Game.Gameplay.DairyHaulTransfer.TransferRequest;
using Candidate = Game.Gameplay.DairyHaulTransfer.Candidate;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie refrigerated dairy transfer scenario data (WORKING_VALUE).
    public sealed class B8712Tests
    {
        private const CargoFit.Feature Required =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        private static Request MakeRequest(
            double startMinute = 480.0,
            double maxStopEndMinute = 540.0,
            long requiredPayloadGrams = 12000000L,
            string incidentId = "INC-101",
            string breakdownVehicleId = "CH-01")
        {
            return new Request(
                incidentId,
                breakdownVehicleId,
                startMinute,
                maxStopEndMinute,
                requiredPayloadGrams);
        }

        [Test]
        public void TypicalScenarioSelectsEarliestEligibleRefrigeratedVehicle()
        {
            var request = MakeRequest();
            var candidates = new[]
            {
                new Candidate("CH-02", false, true,  18000000L,  5.0,  10.0),
                new Candidate("PL-03", true,  false, 20000000L,  6.0,  10.0),
                new Candidate("CH-04", true,  true,  10000000L,  4.0,  12.0),
                new Candidate("CH-05", true,  true,  15000000L, 35.0,  30.0),
                new Candidate("CH-06", true,  true,  16000000L, 22.5,  25.0),
                new Candidate("CH-07", true,  true,  14000000L, 18.25, 24.75)
            };

            var result = Transfer.Select(Required, request, candidates);

            Assert.AreEqual(Transfer.Outcome.Assigned, result.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitVerdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.IsTrue(result.Selected.HasValue);

            var selected = result.Selected.Value;
            Assert.AreEqual("CH-07", selected.VehicleId);
            Assert.AreEqual(498.25, selected.ArrivalMinute);
            Assert.AreEqual(523.0, selected.FinishMinute);
            Assert.AreEqual(2000000L, selected.PayloadMarginGrams);
            Assert.IsTrue(selected.Eligible);
            Assert.AreEqual(Transfer.RejectionReason.None, selected.Reason);

            Assert.AreEqual(6, result.Evaluations.Count);
            Assert.AreEqual("CH-02", result.Evaluations[0].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.Unavailable, result.Evaluations[0].Reason);
            Assert.IsFalse(result.Evaluations[0].Eligible);
            Assert.AreEqual(495.0, result.Evaluations[0].FinishMinute);
            Assert.AreEqual(6000000L, result.Evaluations[0].PayloadMarginGrams);

            Assert.AreEqual("PL-03", result.Evaluations[1].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.NotRefrigerated, result.Evaluations[1].Reason);
            Assert.IsFalse(result.Evaluations[1].Eligible);

            Assert.AreEqual("CH-04", result.Evaluations[2].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.InsufficientPayload, result.Evaluations[2].Reason);
            Assert.AreEqual(-2000000L, result.Evaluations[2].PayloadMarginGrams);
            Assert.IsFalse(result.Evaluations[2].Eligible);

            Assert.AreEqual("CH-05", result.Evaluations[3].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.MissesDeadline, result.Evaluations[3].Reason);
            Assert.AreEqual(545.0, result.Evaluations[3].FinishMinute);
            Assert.IsFalse(result.Evaluations[3].Eligible);

            Assert.AreEqual("CH-06", result.Evaluations[4].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.NotSelected, result.Evaluations[4].Reason);
            Assert.AreEqual(527.5, result.Evaluations[4].FinishMinute);
            Assert.IsTrue(result.Evaluations[4].Eligible);

            Assert.AreEqual("CH-07", result.Evaluations[5].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.None, result.Evaluations[5].Reason);
            Assert.IsTrue(result.Evaluations[5].Eligible);
        }

        [Test]
        public void BoundaryFasterVehicleWithShortPayloadIsRejected()
        {
            var request = MakeRequest(startMinute: 480.0, maxStopEndMinute: 540.0, requiredPayloadGrams: 12000000L);
            var candidates = new[]
            {
                new Candidate("CH-FAST", true, true, 11999999L,  5.0, 10.0),
                new Candidate("CH-OK",   true, true, 12000000L, 15.0, 15.0)
            };

            var result = Transfer.Select(Required, request, candidates);

            Assert.AreEqual(Transfer.Outcome.Assigned, result.Status);
            Assert.IsTrue(result.Selected.HasValue);
            Assert.AreEqual("CH-OK", result.Selected.Value.VehicleId);
            Assert.AreEqual(510.0, result.Selected.Value.FinishMinute);
            Assert.AreEqual(0L, result.Selected.Value.PayloadMarginGrams);

            Assert.AreEqual("CH-FAST", result.Evaluations[0].VehicleId);
            Assert.IsFalse(result.Evaluations[0].Eligible);
            Assert.AreEqual(Transfer.RejectionReason.InsufficientPayload, result.Evaluations[0].Reason);
            Assert.AreEqual(-1L, result.Evaluations[0].PayloadMarginGrams);
            Assert.AreEqual(495.0, result.Evaluations[0].FinishMinute);
        }

        [Test]
        public void FinishExactlyAtStopDeadlineIsAllowedAndPastDeadlineFails()
        {
            var request = MakeRequest(startMinute: 100.0, maxStopEndMinute: 140.5, requiredPayloadGrams: 5000000L);
            var onTime = new[] { new Candidate("CH-EDGE", true, true, 5000000L, 20.25, 20.25) };

            var allowed = Transfer.Select(Required, request, onTime);
            Assert.AreEqual(Transfer.Outcome.Assigned, allowed.Status);
            Assert.AreEqual("CH-EDGE", allowed.Selected.Value.VehicleId);
            Assert.AreEqual(140.5, allowed.Selected.Value.FinishMinute);

            var tooLate = new[] { new Candidate("CH-LATE", true, true, 5000000L, 20.25, 20.5) };
            var missed = Transfer.Select(Required, request, tooLate);
            Assert.AreEqual(Transfer.Outcome.Infeasible, missed.Status);
            Assert.IsFalse(missed.Selected.HasValue);
            Assert.AreEqual(Transfer.RejectionReason.MissesDeadline, missed.Evaluations[0].Reason);
            Assert.AreEqual(140.75, missed.Evaluations[0].FinishMinute);

            var zeroWindow = MakeRequest(startMinute: 100.0, maxStopEndMinute: 100.0, requiredPayloadGrams: 1000L);
            var instant = Transfer.Select(Required, zeroWindow, new[] { new Candidate("CH-ZERO", true, true, 1000L, 0.0, 0.0) });
            Assert.AreEqual(Transfer.Outcome.Assigned, instant.Status);
            Assert.AreEqual(100.0, instant.Selected.Value.FinishMinute);
        }

        [Test]
        public void TieOnFinishMinuteBreaksByOrdinalVehicleId()
        {
            var request = MakeRequest(startMinute: 500.0, maxStopEndMinute: 560.0, requiredPayloadGrams: 8000000L);
            var candidates = new[]
            {
                new Candidate("ch-02", true, true, 9000000L, 5.0, 10.0),
                new Candidate("CH-10", true, true, 9000000L, 7.0,  8.0),
                new Candidate("CH-02", true, true, 9000000L, 6.0,  9.0)
            };

            var result = Transfer.Select(Required, request, candidates);

            Assert.AreEqual(Transfer.Outcome.Assigned, result.Status);
            Assert.AreEqual("CH-02", result.Selected.Value.VehicleId);
            Assert.AreEqual(515.0, result.Selected.Value.FinishMinute);

            Assert.AreEqual("ch-02", result.Evaluations[0].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.NotSelected, result.Evaluations[0].Reason);
            Assert.AreEqual("CH-10", result.Evaluations[1].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.NotSelected, result.Evaluations[1].Reason);
            Assert.AreEqual("CH-02", result.Evaluations[2].VehicleId);
            Assert.AreEqual(Transfer.RejectionReason.None, result.Evaluations[2].Reason);
        }

        [Test]
        public void InfeasibleWhenEmptyOrAllCandidatesRejected()
        {
            var request = MakeRequest();
            var emptyResult = Transfer.Select(Required, request, Array.Empty<Candidate>());
            Assert.AreEqual(Transfer.Outcome.Infeasible, emptyResult.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, emptyResult.FitVerdict);
            Assert.IsFalse(emptyResult.Selected.HasValue);
            Assert.AreEqual(0, emptyResult.Evaluations.Count);

            var candidates = new[]
            {
                new Candidate("V1", false, true,  15000000L,  5.0,  5.0),
                new Candidate("V2", true,  false, 15000000L,  5.0,  5.0),
                new Candidate("V3", true,  true,  11999999L,  5.0,  5.0),
                new Candidate("V4", true,  true,  15000000L, 40.0, 25.0)
            };

            var rejected = Transfer.Select(Required, request, candidates);
            Assert.AreEqual(Transfer.Outcome.Infeasible, rejected.Status);
            Assert.IsFalse(rejected.Selected.HasValue);
            Assert.AreEqual(4, rejected.Evaluations.Count);
            Assert.AreEqual(Transfer.RejectionReason.Unavailable, rejected.Evaluations[0].Reason);
            Assert.AreEqual(Transfer.RejectionReason.NotRefrigerated, rejected.Evaluations[1].Reason);
            Assert.AreEqual(Transfer.RejectionReason.InsufficientPayload, rejected.Evaluations[2].Reason);
            Assert.AreEqual(Transfer.RejectionReason.MissesDeadline, rejected.Evaluations[3].Reason);
        }

        [Test]
        public void CargoFitVerdictsGateOperationBeforeValidation()
        {
            var badRequest = new Request("", "", -1.0, -2.0, 0L);

            var unknownNull = Transfer.Select(null, badRequest, null);
            Assert.AreEqual(Transfer.Outcome.Unknown, unknownNull.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitVerdict);
            Assert.IsFalse(unknownNull.Selected.HasValue);
            Assert.AreEqual(0, unknownNull.Evaluations.Count);

            var unknownBits = Transfer.Select((CargoFit.Feature)8, badRequest, null);
            Assert.AreEqual(Transfer.Outcome.Unknown, unknownBits.Status);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.FitVerdict);
            Assert.IsFalse(unknownBits.Selected.HasValue);

            var missingBoth = Transfer.Select(CargoFit.Feature.None, badRequest, null);
            Assert.AreEqual(Transfer.Outcome.Incompatible, missingBoth.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missingBoth.FitVerdict);
            Assert.IsFalse(missingBoth.Selected.HasValue);
            Assert.AreEqual(0, missingBoth.Evaluations.Count);
            Assert.AreEqual(2, missingBoth.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Pallets, missingBoth.MissingFeatures[0]);
            Assert.AreEqual(CargoFit.Feature.Refrigeration, missingBoth.MissingFeatures[1]);

            var missingRefrig = Transfer.Select(CargoFit.Feature.Pallets, badRequest, null);
            Assert.AreEqual(Transfer.Outcome.Incompatible, missingRefrig.Status);
            Assert.AreEqual(1, missingRefrig.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Refrigeration, missingRefrig.MissingFeatures[0]);

            var missingPallets = Transfer.Select(CargoFit.Feature.Refrigeration, badRequest, null);
            Assert.AreEqual(Transfer.Outcome.Incompatible, missingPallets.Status);
            Assert.AreEqual(1, missingPallets.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Pallets, missingPallets.MissingFeatures[0]);

            var superset = Transfer.Select(
                Required | CargoFit.Feature.LooseBulk,
                MakeRequest(),
                new[] { new Candidate("CH-02", true, true, 12000000L, 10.0, 10.0) });
            Assert.AreEqual(Transfer.Outcome.Assigned, superset.Status);
            Assert.AreEqual(CargoFit.Verdict.Compatible, superset.FitVerdict);
            Assert.IsTrue(superset.Selected.HasValue);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesAndRanges()
        {
            var validList = new[] { new Candidate("CH-02", true, true, 12000000L, 10.0, 10.0) };

            Assert.Throws<ArgumentException>(() => Transfer.Select(Required, MakeRequest(incidentId: " "), validList));
            Assert.Throws<ArgumentException>(() => Transfer.Select(Required, MakeRequest(breakdownVehicleId: ""), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(startMinute: -0.1), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(startMinute: double.NaN), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(startMinute: double.PositiveInfinity), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(startMinute: 200.0, maxStopEndMinute: 199.9), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(maxStopEndMinute: double.PositiveInfinity), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(requiredPayloadGrams: 0L), validList));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(requiredPayloadGrams: -5L), validList));
            Assert.Throws<ArgumentNullException>(() => Transfer.Select(Required, MakeRequest(), null));

            Assert.Throws<ArgumentException>(() => Transfer.Select(Required, MakeRequest(),
                new[] { new Candidate("  ", true, true, 12000000L, 1.0, 1.0) }));
            Assert.Throws<ArgumentException>(() => Transfer.Select(Required, MakeRequest(),
                new[]
                {
                    new Candidate("CH-02", true, true, 12000000L, 1.0, 1.0),
                    new Candidate("CH-02", true, true, 12000000L, 2.0, 2.0)
                }));
            Assert.Throws<ArgumentException>(() => Transfer.Select(Required, MakeRequest(breakdownVehicleId: "CH-01"),
                new[] { new Candidate("CH-01", true, true, 12000000L, 1.0, 1.0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(),
                new[] { new Candidate("CH-02", true, true, -1L, 1.0, 1.0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(),
                new[] { new Candidate("CH-02", true, true, 12000000L, -1.0, 1.0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(),
                new[] { new Candidate("CH-02", true, true, 12000000L, double.NaN, 1.0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(),
                new[] { new Candidate("CH-02", true, true, 12000000L, 1.0, -0.5) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Transfer.Select(Required, MakeRequest(),
                new[] { new Candidate("CH-02", true, true, 12000000L, 1.0, double.PositiveInfinity) }));
        }

        [Test]
        public void RejectsTimeOverflowEvenWhenUnavailable()
        {
            var maxStart = MakeRequest(startMinute: double.MaxValue, maxStopEndMinute: double.MaxValue);
            Assert.Throws<OverflowException>(() => Transfer.Select(Required, maxStart,
                new[] { new Candidate("CH-02", true, true, 12000000L, double.MaxValue, 0.0) }));

            var zeroStart = MakeRequest(startMinute: 0.0, maxStopEndMinute: double.MaxValue);
            Assert.Throws<OverflowException>(() => Transfer.Select(Required, zeroStart,
                new[] { new Candidate("CH-03", false, true, 12000000L, double.MaxValue, double.MaxValue) }));
        }

        [Test]
        public void RepeatCallsAreDeterministicAndDoNotMutateInputs()
        {
            var request = MakeRequest();
            var candidates = new[]
            {
                new Candidate("CH-09", true, true, 15000000L, 20.0, 15.0),
                new Candidate("CH-04", true, true, 11000000L,  5.0,  5.0),
                new Candidate("CH-03", true, true, 14000000L, 15.0, 20.0)
            };
            var snapshot = (Candidate[])candidates.Clone();

            var first = Transfer.Select(Required, request, candidates);
            var second = Transfer.Select(Required, request, candidates);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Selected.Value.VehicleId, second.Selected.Value.VehicleId);
            Assert.AreEqual(first.Selected.Value.FinishMinute, second.Selected.Value.FinishMinute);
            Assert.AreEqual(first.Evaluations.Count, second.Evaluations.Count);
            for (int i = 0; i < first.Evaluations.Count; i++)
            {
                Assert.AreEqual(first.Evaluations[i].VehicleId, second.Evaluations[i].VehicleId);
                Assert.AreEqual(first.Evaluations[i].FinishMinute, second.Evaluations[i].FinishMinute);
                Assert.AreEqual(first.Evaluations[i].Reason, second.Evaluations[i].Reason);
                Assert.AreEqual(first.Evaluations[i].PayloadMarginGrams, second.Evaluations[i].PayloadMarginGrams);
                Assert.AreEqual(snapshot[i].Id, candidates[i].Id);
                Assert.AreEqual(snapshot[i].PayloadCapacityGrams, candidates[i].PayloadCapacityGrams);
                Assert.AreEqual(snapshot[i].TravelMinutes, candidates[i].TravelMinutes);
                Assert.AreEqual(snapshot[i].ServiceMinutes, candidates[i].ServiceMinutes);
            }

            Assert.Throws<NotSupportedException>(() => ((IList<Transfer.Evaluation>)first.Evaluations).Clear());
        }
    }
}
