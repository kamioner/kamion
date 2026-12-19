using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Pure offline model for emergency refrigerated pallet transfer (B-8712).
    // Time is in continuous simulation minutes with half-open stop window [start, maxStopEnd);
    // finishing the transfer exactly at maxStopEnd is allowed. Mass is in grams.
    public static class DairyHaulTransfer
    {
        public const CargoFit.Feature RequiredFeatures =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        public enum Outcome
        {
            Unknown,
            Incompatible,
            Infeasible,
            Assigned
        }

        public enum RejectionReason
        {
            None,
            Unavailable,
            NotRefrigerated,
            InsufficientPayload,
            MissesDeadline,
            NotSelected
        }

        public readonly struct TransferRequest
        {
            public readonly string IncidentId;
            public readonly string BreakdownVehicleId;
            public readonly double StartMinute;
            public readonly double MaxStopEndMinute;
            public readonly long RequiredPayloadGrams;

            public TransferRequest(
                string incidentId,
                string breakdownVehicleId,
                double startMinute,
                double maxStopEndMinute,
                long requiredPayloadGrams)
            {
                IncidentId = incidentId;
                BreakdownVehicleId = breakdownVehicleId;
                StartMinute = startMinute;
                MaxStopEndMinute = maxStopEndMinute;
                RequiredPayloadGrams = requiredPayloadGrams;
            }
        }

        public readonly struct Candidate
        {
            public readonly string Id;
            public readonly bool IsAvailable;
            public readonly bool IsRefrigerated;
            public readonly long PayloadCapacityGrams;
            public readonly double TravelMinutes;
            public readonly double ServiceMinutes;

            public Candidate(
                string id,
                bool isAvailable,
                bool isRefrigerated,
                long payloadCapacityGrams,
                double travelMinutes,
                double serviceMinutes)
            {
                Id = id;
                IsAvailable = isAvailable;
                IsRefrigerated = isRefrigerated;
                PayloadCapacityGrams = payloadCapacityGrams;
                TravelMinutes = travelMinutes;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Evaluation
        {
            public readonly string VehicleId;
            public readonly bool IsAvailable;
            public readonly bool IsRefrigerated;
            public readonly long PayloadCapacityGrams;
            public readonly long PayloadMarginGrams;
            public readonly double TravelMinutes;
            public readonly double ServiceMinutes;
            public readonly double ArrivalMinute;
            public readonly double FinishMinute;
            public readonly bool Eligible;
            public readonly RejectionReason Reason;

            internal Evaluation(
                string vehicleId,
                bool isAvailable,
                bool isRefrigerated,
                long payloadCapacityGrams,
                long payloadMarginGrams,
                double travelMinutes,
                double serviceMinutes,
                double arrivalMinute,
                double finishMinute,
                bool eligible,
                RejectionReason reason)
            {
                VehicleId = vehicleId;
                IsAvailable = isAvailable;
                IsRefrigerated = isRefrigerated;
                PayloadCapacityGrams = payloadCapacityGrams;
                PayloadMarginGrams = payloadMarginGrams;
                TravelMinutes = travelMinutes;
                ServiceMinutes = serviceMinutes;
                ArrivalMinute = arrivalMinute;
                FinishMinute = finishMinute;
                Eligible = eligible;
                Reason = reason;
            }

            internal Evaluation WithReason(RejectionReason reason)
            {
                return new Evaluation(
                    VehicleId,
                    IsAvailable,
                    IsRefrigerated,
                    PayloadCapacityGrams,
                    PayloadMarginGrams,
                    TravelMinutes,
                    ServiceMinutes,
                    ArrivalMinute,
                    FinishMinute,
                    Eligible,
                    reason);
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly CargoFit.Verdict FitVerdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Evaluation? Selected;
            public readonly IReadOnlyList<Evaluation> Evaluations;

            internal Result(
                Outcome status,
                CargoFit.Verdict fitVerdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Evaluation? selected,
                IReadOnlyList<Evaluation> evaluations)
            {
                Status = status;
                FitVerdict = fitVerdict;
                MissingFeatures = missingFeatures;
                Selected = selected;
                Evaluations = evaluations;
            }
        }

        public static Result Select(
            CargoFit.Feature? declared,
            TransferRequest request,
            IReadOnlyList<Candidate> candidates)
        {
            var fit = CargoFit.Check(RequiredFeatures, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Outcome.Unknown, fit.Status, CopyFeatures(fit.Missing), null, Array.Empty<Evaluation>());
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Outcome.Incompatible, fit.Status, CopyFeatures(fit.Missing), null, Array.Empty<Evaluation>());

            ValidateRequest(request);
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var evaluations = new Evaluation[candidates.Count];
            int bestIndex = -1;

            for (int i = 0; i < candidates.Count; i++)
            {
                Candidate candidate = candidates[i];
                ValidateCandidate(candidate, request.BreakdownVehicleId, seenIds, i);

                double arrival = request.StartMinute + candidate.TravelMinutes;
                if (!IsFinite(arrival))
                    throw new OverflowException($"Arrival minute overflow for vehicle '{candidate.Id}'.");

                double finish = arrival + candidate.ServiceMinutes;
                if (!IsFinite(finish))
                    throw new OverflowException($"Finish minute overflow for vehicle '{candidate.Id}'.");

                long margin = checked(candidate.PayloadCapacityGrams - request.RequiredPayloadGrams);
                RejectionReason reason;
                bool eligible = false;

                if (!candidate.IsAvailable)
                    reason = RejectionReason.Unavailable;
                else if (!candidate.IsRefrigerated)
                    reason = RejectionReason.NotRefrigerated;
                else if (candidate.PayloadCapacityGrams < request.RequiredPayloadGrams)
                    reason = RejectionReason.InsufficientPayload;
                else if (finish > request.MaxStopEndMinute)
                    reason = RejectionReason.MissesDeadline;
                else
                {
                    eligible = true;
                    reason = RejectionReason.NotSelected;
                }

                evaluations[i] = new Evaluation(
                    candidate.Id,
                    candidate.IsAvailable,
                    candidate.IsRefrigerated,
                    candidate.PayloadCapacityGrams,
                    margin,
                    candidate.TravelMinutes,
                    candidate.ServiceMinutes,
                    arrival,
                    finish,
                    eligible,
                    reason);

                if (eligible && IsBetter(evaluations[i], bestIndex, evaluations))
                    bestIndex = i;
            }

            if (bestIndex < 0)
            {
                return new Result(
                    Outcome.Infeasible,
                    fit.Status,
                    Array.Empty<CargoFit.Feature>(),
                    null,
                    Array.AsReadOnly(evaluations));
            }

            evaluations[bestIndex] = evaluations[bestIndex].WithReason(RejectionReason.None);
            return new Result(
                Outcome.Assigned,
                fit.Status,
                Array.Empty<CargoFit.Feature>(),
                evaluations[bestIndex],
                Array.AsReadOnly(evaluations));
        }

        private static bool IsBetter(Evaluation candidate, int bestIndex, Evaluation[] evaluations)
        {
            if (bestIndex < 0) return true;
            Evaluation currentBest = evaluations[bestIndex];
            if (candidate.FinishMinute < currentBest.FinishMinute) return true;
            if (candidate.FinishMinute > currentBest.FinishMinute) return false;
            return string.CompareOrdinal(candidate.VehicleId, currentBest.VehicleId) < 0;
        }

        private static void ValidateRequest(TransferRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.IncidentId))
                throw new ArgumentException("Missing incident ID.", nameof(request));
            if (string.IsNullOrWhiteSpace(request.BreakdownVehicleId))
                throw new ArgumentException("Missing breakdown vehicle ID.", nameof(request));
            if (!IsFinite(request.StartMinute) || request.StartMinute < 0.0)
                throw new ArgumentOutOfRangeException(nameof(request), "Start minute must be finite and non-negative.");
            if (!IsFinite(request.MaxStopEndMinute) || request.MaxStopEndMinute < request.StartMinute)
                throw new ArgumentOutOfRangeException(nameof(request), "Max stop end minute must be finite and not before start minute.");
            if (request.RequiredPayloadGrams <= 0L)
                throw new ArgumentOutOfRangeException(nameof(request), "Required payload must be positive.");
        }

        private static void ValidateCandidate(
            Candidate candidate,
            string breakdownVehicleId,
            HashSet<string> seenIds,
            int index)
        {
            if (string.IsNullOrWhiteSpace(candidate.Id))
                throw new ArgumentException($"Missing candidate vehicle ID at index {index}.", "candidates");
            if (!seenIds.Add(candidate.Id))
                throw new ArgumentException($"Duplicate candidate vehicle ID '{candidate.Id}'.", "candidates");
            if (string.Equals(candidate.Id, breakdownVehicleId, StringComparison.Ordinal))
                throw new ArgumentException($"Breakdown vehicle '{candidate.Id}' cannot be selected as its own replacement.", "candidates");
            if (candidate.PayloadCapacityGrams < 0L)
                throw new ArgumentOutOfRangeException("candidates", $"Negative payload capacity for vehicle '{candidate.Id}'.");
            if (!IsFinite(candidate.TravelMinutes) || candidate.TravelMinutes < 0.0)
                throw new ArgumentOutOfRangeException("candidates", $"Invalid travel minutes for vehicle '{candidate.Id}'.");
            if (!IsFinite(candidate.ServiceMinutes) || candidate.ServiceMinutes < 0.0)
                throw new ArgumentOutOfRangeException("candidates", $"Invalid service minutes for vehicle '{candidate.Id}'.");
        }

        private static IReadOnlyList<CargoFit.Feature> CopyFeatures(IReadOnlyList<CargoFit.Feature> features)
        {
            if (features == null || features.Count == 0)
                return Array.Empty<CargoFit.Feature>();
            var copy = new CargoFit.Feature[features.Count];
            for (int i = 0; i < features.Count; i++)
                copy[i] = features[i];
            return Array.AsReadOnly(copy);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
